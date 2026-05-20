# Testing Checklist

## Safe Host Tests

```powershell
dotnet build .\research\AegisVMCore\AegisVMCore.Research.slnx
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- storage-plan
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- storage-schema-check
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- storage-schema-check --config .\research\AegisVMCore\experiments\storage.sample.json
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- storage-smoke
dotnet run --project .\research\AegisVMCore\harness\src\AegisVMCore.Harness\AegisVMCore.Harness.csproj -- storage-event-sample
```

## Smoke Expectations

- Temporary raw disk is created.
- Aligned write succeeds.
- Flush succeeds.
- Read returns written block.
- Unwritten block reads as zero.
- Barrier completes.
- Disk hash is produced.
- Snapshot metadata records the hash.
- Restore plan includes backup and integrity stages.

## Dedicated Test Host Tests

Only after guest block-device wiring exists:

- Linux can mount a disposable root disk read-only.
- Linux can write a small file to a scratch disk.
- Guest flush maps to host flush.
- Snapshot is blocked while the VM is running.
- Offline full-copy restore returns the disk to the previous hash.
- Driver unload succeeds after storage failure paths.

