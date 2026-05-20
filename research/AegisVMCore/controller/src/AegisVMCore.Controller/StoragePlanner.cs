using System.Security.Cryptography;
using System.Text;

namespace AegisVMCore.Controller;

public static class StoragePlanner
{
    private const uint DefaultLogicalBlockSize = 512;
    private const ulong DefaultSmokeDiskSize = 1024UL * 1024UL;

    public static AegisStoragePlan CreateDefaultPlan()
    {
        return new AegisStoragePlan(
            "AegisVMCore Phase 11 storage and persistence",
            "aegisvmcore.storage.v0",
            AegisDiskFormat.Raw,
            CreateFormatDecisionNotes(),
            CreateDiskDefinitions(),
            CreateStorageControllerPlan(),
            CreateReadWriteQueueRules(),
            CreateSnapshotDesign(),
            CreateSuspendResumeResearch(),
            CreateDiagnostics(),
            CreateKnownLimitations());
    }

    public static AegisStorageSmokeResult RunSmokeTests()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "AegisVMCoreStorageSmoke", Guid.NewGuid().ToString("n"));
        Directory.CreateDirectory(tempRoot);
        var diskPath = Path.Combine(tempRoot, "smoke.raw");
        var tests = new List<AegisStorageTestResult>();
        var operations = new List<AegisBlockResult>();
        var events = new List<AegisStorageEvent>();

        try
        {
            var disk = DiskImageManager.CreateRawImage(
                "disk.smoke",
                diskPath,
                DefaultSmokeDiskSize,
                DefaultLogicalBlockSize,
                AegisDiskCachePolicy.WriteThrough);
            events.Add(CreateEvent("storage.disk.created", "info", new Dictionary<string, object?>
            {
                ["diskId"] = disk.Id,
                ["path"] = disk.Path,
                ["virtualSizeBytes"] = disk.VirtualSizeBytes
            }));

            var payload = new byte[DefaultLogicalBlockSize];
            Encoding.ASCII.GetBytes("AEGIS-PHASE-11").CopyTo(payload, 0);
            var write = DiskImageManager.WriteBlocks(disk, 2, payload);
            operations.Add(write);
            events.Add(CreateEvent("storage.block.write", "debug", new Dictionary<string, object?>
            {
                ["lba"] = 2,
                ["bytes"] = payload.Length,
                ["status"] = write.Status.ToString()
            }));

            var flush = DiskImageManager.Flush(disk);
            operations.Add(flush);

            var read = DiskImageManager.ReadBlocks(disk, 2, 1, out var readBuffer);
            operations.Add(read);
            tests.Add(new AegisStorageTestResult(
                "raw-block-roundtrip",
                payload.SequenceEqual(readBuffer),
                payload.SequenceEqual(readBuffer) ? "Read data matched written sector." : "Read data differed from written sector."));

            var zeroRead = DiskImageManager.ReadBlocks(disk, 4, 1, out var zeroBuffer);
            operations.Add(zeroRead);
            tests.Add(new AegisStorageTestResult(
                "unwritten-sector-is-zero",
                zeroBuffer.All(value => value == 0),
                zeroBuffer.All(value => value == 0) ? "Unwritten sector read as zero." : "Unwritten sector contained non-zero bytes."));

            var barrier = DiskImageManager.Barrier(disk);
            operations.Add(barrier);

            var integrity = DiskImageManager.ValidateIntegrity(disk);
            tests.Add(new AegisStorageTestResult(
                "integrity-hash-created",
                integrity.Exists && integrity.Sha256.Length == 64,
                $"sha256={integrity.Sha256}"));

            var snapshot = SnapshotPlanner.CreateMetadata(
                "vm.storage-smoke",
                disk,
                "phase-11-smoke",
                "Temporary storage smoke snapshot metadata.",
                AegisSnapshotMode.MetadataOnly,
                parentSnapshotId: null,
                integrity);
            tests.Add(new AegisStorageTestResult(
                "snapshot-metadata-created",
                snapshot.DiskSha256 == integrity.Sha256 && snapshot.VirtualSizeBytes == disk.VirtualSizeBytes,
                $"snapshot={snapshot.SnapshotId}"));

            var restorePlan = SnapshotPlanner.CreateRestorePlan(snapshot);
            tests.Add(new AegisStorageTestResult(
                "restore-plan-has-safety-gates",
                restorePlan.Stages.Contains(AegisSnapshotRestoreStage.CreateSafetyBackup) &&
                restorePlan.Stages.Contains(AegisSnapshotRestoreStage.ValidateRestoredIntegrity),
                string.Join(", ", restorePlan.Stages)));

            events.Add(CreateEvent("storage.snapshot.metadata_created", "info", new Dictionary<string, object?>
            {
                ["snapshotId"] = snapshot.SnapshotId,
                ["diskId"] = snapshot.DiskId,
                ["mode"] = snapshot.Mode.ToString()
            }));

            return new AegisStorageSmokeResult(
                "AegisVMCore Phase 11 storage smoke",
                disk,
                integrity,
                snapshot,
                restorePlan,
                operations,
                tests,
                events);
        }
        finally
        {
            TryDeleteDirectory(tempRoot);
        }
    }

    public static AegisStorageEvent CreateSampleEvent()
    {
        return CreateEvent("storage.block.flush", "info", new Dictionary<string, object?>
        {
            ["diskId"] = "disk0",
            ["cachePolicy"] = AegisDiskCachePolicy.WriteThrough.ToString(),
            ["phase"] = "phase-11-harness"
        });
    }

    private static IReadOnlyList<string> CreateFormatDecisionNotes()
    {
        return
        [
            "Initial AegisVMCore disk implementation should use raw sparse files because the format is transparent and easy to validate.",
            "qcow2 remains an interoperability and snapshot research target, but a correct implementation requires cluster, L1/L2, refcount, backing-file, and metadata consistency work.",
            "AegisSparseV0 is a future custom option for explicit metadata, integrity records, and crash-safe copy-on-write experiments.",
            "Production QEMU-backed VMs can keep using QEMU-managed qcow2 through the existing backend; AegisVMCore research must not mutate those disks."
        ];
    }

    private static IReadOnlyList<AegisDiskDefinition> CreateDiskDefinitions()
    {
        return
        [
            new AegisDiskDefinition(
                "disk0",
                "experiments/storage/disk0.raw",
                AegisDiskFormat.Raw,
                8UL * 1024UL * 1024UL * 1024UL,
                DefaultLogicalBlockSize,
                AegisDiskAccessMode.ReadWrite,
                AegisDiskCachePolicy.WriteThrough,
                SupportsSnapshots: true,
                RequiresExclusiveWrite: true),
            new AegisDiskDefinition(
                "disk0-overlay",
                "experiments/storage/disk0-overlay.aegisdiff",
                AegisDiskFormat.AegisSparseV0,
                8UL * 1024UL * 1024UL * 1024UL,
                DefaultLogicalBlockSize,
                AegisDiskAccessMode.ReadWrite,
                AegisDiskCachePolicy.WriteThrough,
                SupportsSnapshots: true,
                RequiresExclusiveWrite: true)
        ];
    }

    private static AegisStorageControllerPlan CreateStorageControllerPlan()
    {
        return new AegisStorageControllerPlan(
            "storage.virtio-blk0",
            "virtio-blk research controller",
            "single-threaded ordered queue first",
            64,
            ["read", "write", "flush", "barrier", "identify", "bounds-check"],
            [
                "Reject writes when disk is read-only.",
                "Reject unaligned LBA or payload sizes.",
                "Reject operations beyond virtual disk size.",
                "Flush before snapshot metadata is committed.",
                "Surface every host I/O exception as a structured storage diagnostic."
            ]);
    }

    private static IReadOnlyList<string> CreateReadWriteQueueRules()
    {
        return
        [
            "Start with a single ordered queue for deterministic boot behavior.",
            "Every request gets a stable request ID, LBA, block count, byte count, and completion status.",
            "Write barriers must drain prior writes and force a metadata flush before completion.",
            "Do not complete guest flush requests until the host file handle has been flushed.",
            "Move to multi-queue only after single-queue correctness and snapshot safety are boring."
        ];
    }

    private static IReadOnlyList<string> CreateSnapshotDesign()
    {
        return
        [
            "Phase 11 snapshot metadata records disk identity, VM identity, parent snapshot ID, disk size, actual file size, hash, timestamp, and notes.",
            "First restore flow is offline-only: VM stopped, disk closed, metadata validated, safety backup created, disk restored, integrity checked, disk reattached.",
            "MetadataOnly snapshots are for planning and tests; FullCopy snapshots are the first safe restore implementation.",
            "FutureCopyOnWrite snapshots should use explicit overlay metadata, never ad hoc host-file mutation."
        ];
    }

    private static IReadOnlyList<string> CreateSuspendResumeResearch()
    {
        return
        [
            "Suspend/resume is research-only until vCPU state, device state, RAM state, and disk queues have a single consistent checkpoint format.",
            "A suspended VM must include disk queue drain status and cache flush status.",
            "Resume must validate CPU feature compatibility, disk hash/epoch, device model version, and snapshot lineage.",
            "Do not expose suspend/resume in the production app until storage rollback and device reset behavior are reliable."
        ];
    }

    private static IReadOnlyList<string> CreateDiagnostics()
    {
        return
        [
            "storage.disk.missing",
            "storage.disk.lock_failed",
            "storage.disk.integrity_failed",
            "storage.block.out_of_bounds",
            "storage.block.unaligned",
            "storage.block.read_failed",
            "storage.block.write_failed",
            "storage.flush.failed",
            "storage.snapshot.metadata_invalid",
            "storage.snapshot.restore_blocked",
            "storage.snapshot.rollback_failed",
            "storage.resume.state_mismatch"
        ];
    }

    private static IReadOnlyList<string> CreateKnownLimitations()
    {
        return
        [
            "Only raw disk operations are executable in the harness.",
            "qcow2 is documented as a research target but not parsed or mutated by AegisVMCore.",
            "The custom AegisSparseV0 format is a design target, not an on-disk implementation.",
            "Snapshots are metadata and restore-plan models; full-copy rollback is not wired to guest execution yet.",
            "No production VM disk is attached to AegisVMCore.",
            "Suspend/resume is research-only."
        ];
    }

    private static AegisStorageEvent CreateEvent(string eventName, string severity, IReadOnlyDictionary<string, object?> fields)
    {
        return new AegisStorageEvent(DateTimeOffset.UtcNow, "storage", eventName, severity, fields);
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
            // Best-effort cleanup for a temporary smoke-test folder.
        }
    }
}

public static class DiskImageManager
{
    public static AegisDiskDefinition CreateRawImage(
        string diskId,
        string path,
        ulong virtualSizeBytes,
        uint logicalBlockSize,
        AegisDiskCachePolicy cachePolicy)
    {
        if (virtualSizeBytes == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(virtualSizeBytes), "Disk size must be greater than zero.");
        }

        if (logicalBlockSize == 0 || virtualSizeBytes % logicalBlockSize != 0)
        {
            throw new ArgumentException("Disk size must be aligned to the logical block size.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        stream.SetLength((long)virtualSizeBytes);
        stream.Flush(flushToDisk: true);

        return new AegisDiskDefinition(
            diskId,
            path,
            AegisDiskFormat.Raw,
            virtualSizeBytes,
            logicalBlockSize,
            AegisDiskAccessMode.ReadWrite,
            cachePolicy,
            SupportsSnapshots: true,
            RequiresExclusiveWrite: true);
    }

    public static AegisBlockResult WriteBlocks(AegisDiskDefinition disk, ulong lba, ReadOnlySpan<byte> payload)
    {
        var requestId = Guid.NewGuid().ToString("n");
        try
        {
            ValidateWritable(disk);
            ValidateAligned(disk, payload.Length);
            var offset = CheckedOffset(disk, lba, (uint)(payload.Length / disk.LogicalBlockSize));
            using var stream = OpenDisk(disk, FileAccess.ReadWrite);
            stream.Position = offset;
            stream.Write(payload);
            if (disk.CachePolicy == AegisDiskCachePolicy.WriteThrough)
            {
                stream.Flush(flushToDisk: true);
            }

            return new AegisBlockResult(requestId, AegisBlockOperationKind.Write, AegisBlockOperationStatus.Completed, payload.Length, "Write completed.");
        }
        catch (Exception ex)
        {
            return new AegisBlockResult(requestId, AegisBlockOperationKind.Write, AegisBlockOperationStatus.Failed, 0, ex.Message);
        }
    }

    public static AegisBlockResult ReadBlocks(AegisDiskDefinition disk, ulong lba, uint blockCount, out byte[] payload)
    {
        var requestId = Guid.NewGuid().ToString("n");
        payload = new byte[checked((int)(blockCount * disk.LogicalBlockSize))];
        try
        {
            var offset = CheckedOffset(disk, lba, blockCount);
            using var stream = OpenDisk(disk, FileAccess.Read);
            stream.Position = offset;
            var bytesRead = stream.Read(payload, 0, payload.Length);
            if (bytesRead < payload.Length)
            {
                Array.Clear(payload, bytesRead, payload.Length - bytesRead);
            }

            return new AegisBlockResult(requestId, AegisBlockOperationKind.Read, AegisBlockOperationStatus.Completed, payload.Length, "Read completed.");
        }
        catch (Exception ex)
        {
            payload = [];
            return new AegisBlockResult(requestId, AegisBlockOperationKind.Read, AegisBlockOperationStatus.Failed, 0, ex.Message);
        }
    }

    public static AegisBlockResult Flush(AegisDiskDefinition disk)
    {
        var requestId = Guid.NewGuid().ToString("n");
        try
        {
            using var stream = OpenDisk(disk, FileAccess.ReadWrite);
            stream.Flush(flushToDisk: true);
            return new AegisBlockResult(requestId, AegisBlockOperationKind.Flush, AegisBlockOperationStatus.Completed, 0, "Flush completed.");
        }
        catch (Exception ex)
        {
            return new AegisBlockResult(requestId, AegisBlockOperationKind.Flush, AegisBlockOperationStatus.Failed, 0, ex.Message);
        }
    }

    public static AegisBlockResult Barrier(AegisDiskDefinition disk)
    {
        var flush = Flush(disk);
        return flush with
        {
            Operation = AegisBlockOperationKind.Barrier,
            Message = flush.Status == AegisBlockOperationStatus.Completed ? "Barrier drained prior writes." : flush.Message
        };
    }

    public static AegisDiskIntegrity ValidateIntegrity(AegisDiskDefinition disk)
    {
        var warnings = new List<string>();
        if (!File.Exists(disk.Path))
        {
            return new AegisDiskIntegrity(disk.Id, false, 0, disk.VirtualSizeBytes, disk.LogicalBlockSize, "", ["Disk file does not exist."]);
        }

        var info = new FileInfo(disk.Path);
        if ((ulong)info.Length != disk.VirtualSizeBytes)
        {
            warnings.Add($"Actual size {info.Length} does not match virtual size {disk.VirtualSizeBytes}.");
        }

        if (info.Length % disk.LogicalBlockSize != 0)
        {
            warnings.Add("Disk size is not aligned to logical block size.");
        }

        var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(disk.Path))).ToLowerInvariant();
        return new AegisDiskIntegrity(disk.Id, true, info.Length, disk.VirtualSizeBytes, disk.LogicalBlockSize, hash, warnings);
    }

    private static FileStream OpenDisk(AegisDiskDefinition disk, FileAccess access)
    {
        var options = disk.CachePolicy == AegisDiskCachePolicy.WriteThrough
            ? FileOptions.WriteThrough | FileOptions.RandomAccess
            : FileOptions.RandomAccess;
        return new FileStream(disk.Path, FileMode.Open, access, FileShare.None, bufferSize: 4096, options);
    }

    private static void ValidateWritable(AegisDiskDefinition disk)
    {
        if (disk.AccessMode != AegisDiskAccessMode.ReadWrite)
        {
            throw new InvalidOperationException("Disk is not writable.");
        }
    }

    private static void ValidateAligned(AegisDiskDefinition disk, int payloadBytes)
    {
        if (payloadBytes == 0 || payloadBytes % disk.LogicalBlockSize != 0)
        {
            throw new InvalidOperationException("Payload size must be a non-zero multiple of the logical block size.");
        }
    }

    private static long CheckedOffset(AegisDiskDefinition disk, ulong lba, uint blockCount)
    {
        var offset = checked(lba * disk.LogicalBlockSize);
        var length = checked((ulong)blockCount * disk.LogicalBlockSize);
        if (offset + length > disk.VirtualSizeBytes)
        {
            throw new InvalidOperationException("Block request exceeds virtual disk size.");
        }

        return checked((long)offset);
    }
}

public static class SnapshotPlanner
{
    public static AegisSnapshotMetadata CreateMetadata(
        string vmId,
        AegisDiskDefinition disk,
        string name,
        string notes,
        AegisSnapshotMode mode,
        string? parentSnapshotId,
        AegisDiskIntegrity integrity)
    {
        return new AegisSnapshotMetadata(
            $"snap-{Guid.NewGuid():N}",
            vmId,
            disk.Id,
            name,
            notes,
            DateTimeOffset.UtcNow,
            mode,
            parentSnapshotId,
            disk.Path,
            disk.VirtualSizeBytes,
            integrity.ActualSizeBytes,
            integrity.Sha256,
            new Dictionary<string, string>
            {
                ["cachePolicy"] = disk.CachePolicy.ToString(),
                ["format"] = disk.Format.ToString(),
                ["phase"] = "11"
            });
    }

    public static AegisSnapshotRestorePlan CreateRestorePlan(AegisSnapshotMetadata snapshot)
    {
        return new AegisSnapshotRestorePlan(
            snapshot.SnapshotId,
            snapshot.VmId,
            snapshot.DiskId,
            [
                AegisSnapshotRestoreStage.ValidateVmStopped,
                AegisSnapshotRestoreStage.ValidateSnapshotMetadata,
                AegisSnapshotRestoreStage.FlushAndCloseDisk,
                AegisSnapshotRestoreStage.CreateSafetyBackup,
                AegisSnapshotRestoreStage.RestoreDiskState,
                AegisSnapshotRestoreStage.ValidateRestoredIntegrity,
                AegisSnapshotRestoreStage.ReattachDisk
            ],
            [
                "VM must be stopped or in a future quiesced suspend state.",
                "No storage queue may contain pending writes.",
                "Snapshot metadata hash must match stored disk state.",
                "A safety backup must be created before replacing current disk data.",
                "Restored disk must pass integrity validation before reattach."
            ],
            [
                "If restore validation fails, keep the current disk and mark snapshot restore blocked.",
                "If replacement fails after safety backup, restore the safety backup.",
                "If integrity validation fails after restore, leave VM stopped and require manual repair."
            ]);
    }
}

