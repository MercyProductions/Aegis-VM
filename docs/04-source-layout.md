# Source Layout

The source tree is intentionally split by ownership. The hypervisor backend is not the same thing as the VM engine, and the UI is not allowed to reach into the vCPU hot path.

```text
VM/
  README.md
  artifacts/
    portable/
    installers/
  docs/
    00-architecture-decision.md
    01-virtualization-primer.md
    02-platform-architecture.md
    03-roadmap.md
    04-source-layout.md
    05-references.md
    diagrams/
    specs/
    product/
    final/
  research/
    AegisVMCore/
      adapter/
      controller/
      docs/
      driver/
      experiments/
      harness/
      logs/
      specs/
  src/
    aegisvm-core/
    aegisvm-hv/
      backends/
        whp/
        mock/
    aegisvm-vmm/
      cpu/
      memory/
      mmio/
      interrupts/
    aegisvm-devices/
      platform/
      storage/
      network/
      input/
      display/
    aegisvm-storage/
    aegisvm-network/
    aegisvm-ui/
    aegisvm-telemetry/
    aegisvm-debug/
    aegisvm-plugin-api/
    aegisvm-host/
  drivers/
    aegisvm-net/
    aegisvm-gpu/
    aegisvm-introspection/
  plugins/
  tools/
    backend/
    release/
    product/
    consolidation/
  tests/
    unit/
    integration/
    fixtures/
```

## Directory Responsibilities

`src/aegisvm-core`

Shared primitives: error handling, config loading, IDs, handles, async utilities, capability model, serialization helpers, and versioning.

`src/aegisvm-hv`

Backend-neutral hypervisor abstraction. Nothing above this layer should know whether the VM runs on WHP, KVM, or a future native backend.

`src/aegisvm-hv/backends/whp`

Windows Hypervisor Platform implementation: partition creation, partition properties, guest memory mapping, vCPU creation, vCPU run, register access, interrupt injection, and WHP exit decoding.

`src/aegisvm-hv/backends/mock`

Test backend that injects fake exits and validates lifecycle behavior without needing hardware virtualization.

`src/aegisvm-vmm`

The VM engine: VM instance, vCPU set, memory map, exit dispatcher, interrupt routing, time model, reset model, device bus, and snapshot coordinator.

`src/aegisvm-devices`

Virtual devices. Device implementations should depend on VMM abstractions for memory, IRQ, DMA, and bus registration rather than calling WHP directly.

`src/aegisvm-storage`

Virtual disk images, block cache, differencing disks, snapshot layers, integrity scans, compaction, and storage telemetry.

`src/aegisvm-network`

NAT, host-only network, internal switch, DHCP/DNS, packet queues, policy, capture, and future host network driver integration.

`src/aegisvm-ui`

Desktop application, DirectX renderer, console surface, dashboard, graphs, timeline, settings, snapshot UI, and diagnostics panels.

`src/aegisvm-telemetry`

Structured event schema, trace sessions, metrics, logging sinks, crash bundle builder, and profile markers.

`src/aegisvm-debug`

Debug APIs and tools: vCPU state, guest memory read, device state, exit timeline, disk map, packet capture, and dump analysis helpers.

`src/aegisvm-plugin-api`

Stable plugin API, manifest schema, capability restrictions, versioning, and generated bindings if Rust or scripting support is added later.

`src/aegisvm-host`

Host service and privilege broker: VM registry, lifecycle API, update coordinator, plugin manager, storage catalog, network catalog, and future driver broker.

`drivers`

Reserved for kernel-mode work. These should remain empty until a feature truly requires kernel code.

`research/AegisVMCore`

Experimental research lane for a future native virtualization engine. This folder contains VT-x/AMD-V notes, Windows driver requirements, a driver/usermode boundary design, harness planning, future adapter contracts, and milestone gates. It is not referenced by the production solution and must not replace the QEMU backend.

`plugins`

First-party and third-party plugin development area.

`tools`

Developer tools: capability probes, image tools, trace tools, disk inspectors, fuzzers, and firmware utilities.

`tools/release`

Release engineering tools: portable publish script, release readiness checks, sample release manifest, and packaging notes. These tools must not silently install dependencies or drivers.

`tools/backend`

Backend migration tools: route ownership samples, backend migration schema validation, comparison-plan checks, and fallback policy validation. These tools keep QEMU fallback explicit while native subsystems mature.

`tools/product`

Productization tools: license, feature flag, release note samples, and product documentation checks. These tools validate product contracts without contacting account or payment services.

`tools/consolidation`

Final consolidation tools: platform policy sample, Phase 20 artifact validation, release gate checks, plugin permission default-deny checks, roadmap checks, and security hardening evidence checks.

`docs/product`

User-facing documentation source for quick-start, troubleshooting, licensing, support, privacy/security, and release notes. This folder should also feed the future in-app help center.

`docs/final`

Final platform policies for architecture consolidation, security hardening, release readiness, plugin API rules, testing matrix, maintenance, roadmap, and known remaining risks.

`artifacts`

Generated build output for portable archives, installers, checksums, and signed release packages. This directory is an output area, not source.

`tests`

Unit tests, integration tests, fake backend tests, storage tests, device fuzzing, and boot fixtures.

## Build Direction

Recommended initial build system:

- CMake for C++ modules.
- vcpkg or a pinned dependency strategy for Windows dependencies.
- WDK project files only when driver work begins.
- Separate test binaries for storage, devices, VMM, and backend smoke tests.

Recommended first targets:

- `aegisvm-capability-probe`
- `aegisvm-whp-smoke`
- `aegisvm-worker`
- `aegisvm-desktop`
- `aegisvm-storage-tests`
- `aegisvm-vmm-tests`
