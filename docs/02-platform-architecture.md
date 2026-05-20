# Platform Architecture

## Product Shape

Aegis VM should be built as a set of cooperating components:

- Desktop app: modern dashboard, VM console, settings, graphs, logs, snapshots, and plugin views.
- Host service: privileged broker for VM lifecycle, networking, update, storage registration, and future driver coordination.
- VM worker process: one process per running VM for fault isolation.
- Hypervisor backend: WHP first, mock backend for tests, future KVM/native backends.
- VMM core: CPU run loop, memory map, exit dispatch, IRQ routing, time, and device bus.
- Device modules: platform, storage, network, input, display, serial, firmware integration.
- Storage engine: image files, block cache, snapshots, compaction, integrity checks.
- Network engine: NAT, host-only networks, internal switches, packet policy, capture.
- Telemetry pipeline: traces, metrics, logs, crash bundles, profile events.
- Debug/introspection tools: inspect vCPU state, memory, devices, exits, snapshots, and guest events.
- Plugin system: constrained extension points for devices, UI panels, telemetry sinks, storage backends, and automation.

## High-Level Diagram

```mermaid
flowchart TB
    UI["Aegis Desktop UI"]
    Service["Aegis Host Service"]
    VMProc["VM Worker Process"]
    Core["VMM Core"]
    HV["Hypervisor Backend: WHP"]
    Memory["Guest Memory Manager"]
    Devices["Device Model"]
    Storage["Storage Engine"]
    Network["Network Engine"]
    Display["Display/Render Bridge"]
    Telemetry["Telemetry + Diagnostics"]
    Plugins["Plugin Runtime"]
    Kernel["Optional Kernel Components"]
    WindowsHV["Windows Hypervisor / Hyper-V"]

    UI --> Service
    Service --> VMProc
    VMProc --> Core
    Core --> HV
    HV --> WindowsHV
    Core --> Memory
    Core --> Devices
    Devices --> Storage
    Devices --> Network
    Devices --> Display
    Core --> Telemetry
    Devices --> Telemetry
    Service --> Plugins
    Plugins --> Service
    Service --> Kernel
```

## Module Map

| Module | Responsibility | Runs In |
| --- | --- | --- |
| `aegisvm-core` | Shared primitives, config, async runtime, errors, capabilities | User mode |
| `aegisvm-hv` | Backend-neutral hypervisor interface | User mode |
| `aegisvm-hv/backends/whp` | WHP partition, memory mapping, vCPU execution, exit decode | User mode |
| `aegisvm-hv/backends/mock` | Deterministic fake backend for tests | User mode |
| `aegisvm-vmm` | VM object model, CPU loop, memory map, exit dispatcher, IRQ routing | VM worker |
| `aegisvm-devices` | PCI/ACPI/platform/storage/network/display/input devices | VM worker |
| `aegisvm-storage` | Disk images, block cache, snapshots, integrity, compaction | Service/worker |
| `aegisvm-network` | NAT, isolated networks, DHCP, DNS, packet policy, capture | Service/worker |
| `aegisvm-ui` | DirectX + Dear ImGui or custom desktop UI | Desktop app |
| `aegisvm-telemetry` | Traces, metrics, logs, crash diagnostics, event schema | All user-mode components |
| `aegisvm-debug` | Memory inspection, vCPU state, device state, trace viewer | Desktop app/service |
| `aegisvm-plugin-api` | Stable plugin ABI/API and capability model | User mode |
| `aegisvm-host` | Host service, privilege broker, update coordinator, VM registry | Service |
| `drivers/aegisvm-net` | Future network driver integration | Kernel mode |
| `drivers/aegisvm-gpu` | Future display/GPU path | Kernel mode |
| `drivers/aegisvm-introspection` | Future low-level introspection | Kernel mode |

## Engine Layout

The VM worker process should be a small runtime around one VM:

```text
VmWorker
  VmInstance
    VmConfig
    HypervisorPartition
    GuestMemory
    VcpuSet
    ExitDispatcher
    InterruptController
    DeviceBus
    PlatformDevices
    StorageControllers
    NetworkAdapters
    DisplayAdapter
    SnapshotCoordinator
    TelemetrySession
```

Each VM process isolates crashes. If one device emulator fails, the host service can collect diagnostics and tear down only that VM.

## Virtualization Core Design

The core boundary should be backend-neutral.

Primary interfaces:

```cpp
struct IHypervisorBackend {
    virtual CapabilitySet query_capabilities() = 0;
    virtual PartitionHandle create_partition(const PartitionConfig&) = 0;
    virtual void map_memory(PartitionHandle, Gpa base, void* hva, size_t size, MemoryFlags) = 0;
    virtual VcpuHandle create_vcpu(PartitionHandle, uint32_t vcpu_id) = 0;
    virtual RunResult run_vcpu(VcpuHandle) = 0;
    virtual RegisterSet get_registers(VcpuHandle, RegisterMask) = 0;
    virtual void set_registers(VcpuHandle, const RegisterSet&) = 0;
    virtual void inject_interrupt(VcpuHandle, Interrupt) = 0;
};
```

VMM hot path:

1. `VcpuThread` calls `run_vcpu`.
2. Backend returns an exit reason.
3. `ExitDispatcher` decodes it into a normalized event.
4. Dispatcher routes to CPU, MMIO, PIO, MSR, CPUID, interrupt, or shutdown handler.
5. Device handlers update state and optionally inject interrupts.
6. vCPU resumes.

Design rules:

- No UI code in the VM worker hot path.
- No plugin calls directly inside untrusted device handlers unless the plugin is marked hot-path trusted.
- No blocking disk or network calls on a vCPU thread.
- Device state must be serializable for snapshots.
- Exit events should be traceable with sampling to avoid overhead.

## VM Lifecycle Management

States:

```text
Defined -> Creating -> FirmwareReady -> Running -> Paused -> Saving -> Saved
Running -> Pausing -> Paused
Running -> Stopping -> Stopped
Running -> Resetting -> FirmwareReady
Running -> Crashed -> DiagnosticHold -> Stopped
Paused -> Restoring -> Running
```

Lifecycle responsibilities:

- Validate host capabilities before VM creation.
- Lock VM config while running.
- Reserve memory and disk handles before starting vCPUs.
- Start device threads before vCPUs.
- Pause vCPUs before snapshot.
- Flush storage and quiesce device queues for consistent checkpoints.
- Emit lifecycle events for UI, logs, and plugins.

## Rendering and UI Pipeline

Initial UI stack:

- C++ desktop app.
- DirectX 11 first for broad compatibility, DirectX 12 renderer later if needed.
- Dear ImGui for early developer-grade tools, with a path to custom retained UI once workflows settle.

Display pipeline:

1. Guest writes to framebuffer or virtual display surface.
2. Display device marks dirty regions.
3. VM worker publishes frame metadata to UI bridge.
4. UI uploads dirty regions to a DirectX texture.
5. Console view presents at host refresh cadence.

Dashboard views:

- VM grid/list with state, CPU, memory, disk, network, uptime, alerts.
- VM console with toolbar, power controls, pause, reset, send keys.
- Resource graphs with per-vCPU and per-device breakdown.
- Snapshot timeline with branch and rollback affordances.
- Logs and event trace viewer.
- Device inspector.
- Crash diagnostics panel.

## Networking Architecture

Initial modes:

- NAT network for internet access.
- Host-only network for host/VM communication.
- Internal network for VM-to-VM isolation.

Components:

- Virtual NIC device exposed to guest.
- Packet queues between device and network engine.
- DHCP/DNS service for isolated networks.
- NAT engine with connection table.
- Packet policy engine.
- Capture/export hook.

Initial Windows guest path should favor an emulated NIC with inbox driver support. A paravirtual NIC can follow after driver signing and guest agent work.

## Storage Architecture

Initial storage layers:

```text
Guest controller -> BlockDevice -> Cache -> ImageBackend -> Host file
```

The first block backend should be intentionally boring:

- Raw fixed or sparse image file.
- Explicit flush support.
- Sector alignment validation.
- Read/write tracing.
- Deterministic fault injection tests.

Snapshot-ready architecture:

```text
base.img <- diff-0001.avd <- diff-0002.avd <- active.avd
```

The block interface must support:

- Read block range.
- Write block range.
- Flush.
- Discard/trim.
- Query allocation.
- Freeze/thaw for snapshot.
- Integrity scan.

## Snapshot System

Snapshot types:

- Disk-only snapshot: captures virtual disk state while VM is powered off or carefully paused.
- Full VM snapshot: captures disks, device state, memory, vCPU registers, timers, and VM metadata.
- Crash-consistent snapshot: equivalent to pulling power at the exact captured moment.
- Application-consistent snapshot: future guest agent coordinates filesystem/application flushes.

Full snapshot algorithm:

1. Request pause.
2. Stop vCPU entry.
3. Drain device queues.
4. Freeze block devices.
5. Capture vCPU registers and interrupt state.
6. Capture device state.
7. Dirty-track and write memory image.
8. Seal differencing disk layer.
9. Write manifest.
10. Resume or remain paused.

Snapshot manifest should include:

- VM config hash.
- Firmware version.
- Device model versions.
- Disk chain IDs.
- Memory image references.
- vCPU count and register blobs.
- Device state blobs.
- Telemetry correlation ID.

## Telemetry and Logging

Telemetry must exist from the first vCPU loop.

Event classes:

- Lifecycle: create, start, pause, resume, stop, crash.
- vCPU: exits, halt, interrupts, MSRs, CPUID, triple fault.
- Memory: mappings, MMIO, dirty tracking, faults.
- Device: MMIO/PIO, DMA, IRQ, queue state.
- Storage: read, write, flush, latency, errors, allocation.
- Network: packets, drops, NAT, DHCP, DNS.
- UI: frame timing, console latency, input latency.
- Host: capability scan, driver status, update status.

Logging design:

- Structured logs with stable event IDs.
- Per-VM trace session.
- Ring buffer for hot-path debug events.
- Exportable crash bundle with config, logs, traces, mini dumps, and recent events.
- Sampling controls so tracing can be deep without always being expensive.

## Debugging and Introspection

Developer tools:

- vCPU register inspector.
- Exit reason histogram.
- MMIO/PIO trace viewer.
- Device state inspector.
- Guest physical memory viewer.
- Disk block map viewer.
- Network packet capture.
- Timeline view correlating vCPU, device, storage, network, and UI events.

Safety rules:

- Memory inspection is read-only by default.
- Write access requires explicit debug mode.
- Introspection APIs must be capability-gated.
- Production builds should disable unsafe mutation paths unless enabled by developer policy.

## Plugin Architecture

Plugin extension points:

- UI panels.
- Telemetry sinks.
- Storage backends.
- Network policy modules.
- Device models in a restricted ABI.
- Automation actions.
- Import/export providers.

Plugin model:

- Manifest declares name, version, vendor, capabilities, minimum Aegis API version.
- Plugins run out of process by default.
- Hot-path plugins require explicit trust and compatibility review.
- Plugins receive stable events, not raw internal pointers.
- VM config records plugin dependencies for reproducibility.

## Update Architecture

Update components:

- Desktop app updater.
- Host service updater.
- Firmware/device model compatibility database.
- Guest tools updater.
- Driver update channel for signed drivers.

Rules:

- Never update device model behavior silently for an existing VM without compatibility metadata.
- VM manifests pin device model versions.
- Snapshot restore must use compatible device serializers.
- Updates are signed and verified before install.
- Driver updates have a separate rollback plan.

## Scalability Roadmap

Single-host scalability:

- One VM per worker process.
- Per-VM resource caps.
- Async storage queues.
- Efficient network switching.
- Exit histograms and hot-path profiling.
- NUMA-aware memory placement later.

Multi-host future:

- Remote VM registry.
- Remote console streaming.
- Artifact store for images and snapshots.
- Policy-based placement.
- Optional remote Linux/KVM backend.
- Fleet telemetry aggregation.

