# AegisVMCore Telemetry Event Draft

AegisVMCore needs structured telemetry before it needs performance tuning. Exit-heavy systems become impossible to debug without consistent event records.

## Event Envelope

```json
{
  "timestampUtc": "2026-05-19T00:00:00.0000000Z",
  "runId": "local-run-id",
  "component": "driver",
  "eventName": "aegisvmcore.vcpu.exit",
  "severity": "info",
  "vmId": "vm-handle-or-profile-id",
  "vcpuId": 0,
  "fields": {}
}
```

## Driver Events

| Event | Severity | Purpose |
| --- | --- | --- |
| `aegisvmcore.driver.loaded` | info | Driver entry completed |
| `aegisvmcore.driver.unload.requested` | info | Unload started |
| `aegisvmcore.driver.unload.blocked` | error | Active objects prevent unload |
| `aegisvmcore.host.caps` | info | Capability report generated |
| `aegisvmcore.cpu.vmxon` | info | Intel VMX enabled on a logical processor |
| `aegisvmcore.cpu.vmxoff` | info | Intel VMX disabled on a logical processor |
| `aegisvmcore.cpu.svm.enabled` | info | AMD SVM state prepared |
| `aegisvmcore.vm.created` | info | VM context created |
| `aegisvmcore.vm.destroyed` | info | VM context destroyed |
| `aegisvmcore.vcpu.enter` | debug | vCPU entering guest |
| `aegisvmcore.vcpu.exit` | debug | vCPU exited guest |
| `aegisvmcore.vcpu.faulted` | error | Unrecoverable vCPU failure |

## Controller Events

| Event | Severity | Purpose |
| --- | --- | --- |
| `aegisvmcore.controller.started` | info | Controller process initialized |
| `aegisvmcore.controller.plan.created` | info | Launch plan generated |
| `aegisvmcore.controller.ioctl.failed` | error | Driver request failed |
| `aegisvmcore.controller.device.emulation` | debug | Usermode device emulation event |
| `aegisvmcore.controller.shutdown` | info | Controller shutdown |

## Harness Events

| Event | Severity | Purpose |
| --- | --- | --- |
| `aegisvmcore.harness.run.started` | info | Harness run started |
| `aegisvmcore.harness.level.passed` | info | Harness level passed |
| `aegisvmcore.harness.level.failed` | error | Harness level failed |
| `aegisvmcore.harness.output.saved` | info | Log or report written |

## Linux Boot Events

| Event | Severity | Purpose |
| --- | --- | --- |
| `aegisvmcore.linux.plan` | info | Linux boot plan generated |
| `aegisvmcore.linux.config_check` | info/error | Linux boot config validated |
| `aegisvmcore.linux.bzimage_inspected` | info/warning | Linux kernel setup header inspected |
| `aegisvmcore.linux.loader.memory_populated` | info | Future loader populated guest memory |
| `aegisvmcore.linux.vcpu.enter` | debug | Future Linux vCPU entry started |
| `aegisvmcore.linux.vcpu.exit` | debug | Future Linux vCPU exit captured |
| `aegisvmcore.linux.serial.line` | info | Serial console line captured |
| `aegisvmcore.linux.kernel_panic` | error | Kernel panic detected from serial or exit stream |
| `aegisvmcore.linux.triple_fault` | error | Guest triple fault or shutdown detected |

## Device Events

| Event | Severity | Purpose |
| --- | --- | --- |
| `aegisvmcore.hardware.plan` | info | Virtual hardware plan generated |
| `aegisvmcore.hardware.schema_check` | info | Virtual hardware schema/config parsed |
| `aegisvmcore.hardware.smoke` | info/error | Virtual hardware smoke suite completed |
| `aegisvmcore.device.event.sample` | info | Sample device event emitted |
| `aegisvmcore.device.serial.write` | debug/info | Serial byte captured |
| `aegisvmcore.device.pio.unhandled` | warning | PIO access had no device handler |
| `aegisvmcore.device.mmio.unhandled` | warning | MMIO access had no device handler |
| `aegisvmcore.device.timer.calibration_timeout` | error | Timer calibration did not complete |
| `aegisvmcore.device.interrupt.lost_irq` | error | Interrupt was raised but not delivered |
| `aegisvmcore.device.acpi.bad_checksum` | error | ACPI table checksum validation failed |

## Storage Events

| Event | Severity | Purpose |
| --- | --- | --- |
| `aegisvmcore.storage.plan` | info | Storage plan generated |
| `aegisvmcore.storage.schema_check` | info | Storage schema/config parsed |
| `aegisvmcore.storage.smoke` | info/error | Storage smoke suite completed |
| `aegisvmcore.storage.event.sample` | info | Sample storage event emitted |
| `storage.disk.created` | info | Disk image created |
| `storage.block.read` | debug | Block read completed |
| `storage.block.write` | debug | Block write completed |
| `storage.block.flush` | info | Host flush completed |
| `storage.block.barrier` | info | Barrier completed |
| `storage.disk.integrity_checked` | info/error | Disk integrity checked |
| `storage.snapshot.metadata_created` | info | Snapshot metadata created |
| `storage.snapshot.restore_blocked` | warning/error | Snapshot restore blocked by safety checks |

## Network Events

| Event | Severity | Purpose |
| --- | --- | --- |
| `aegisvmcore.network.plan` | info | Network plan generated |
| `aegisvmcore.network.schema_check` | info | Network schema/config parsed |
| `aegisvmcore.network.smoke` | info/error | Network smoke suite completed |
| `aegisvmcore.network.event.sample` | info | Sample network event emitted |
| `network.packet.queued` | debug/info | Packet queued for virtual NIC processing |
| `network.packet.delivered` | debug | Packet delivered from a queue |
| `network.packet.dropped` | warning | Packet dropped by queue or policy |
| `network.health.completed` | info | Network health checks completed |
| `network.dhcp.lease_offered` | info | DHCP lease offered |
| `network.dns.forwarded` | debug | DNS request forwarded |
| `network.port_forward.bound` | info | Port forward bound successfully |
| `network.port_forward.bind_failed` | error | Port forward host bind failed |

## Guest Tools Events

| Event | Severity | Purpose |
| --- | --- | --- |
| `aegisvmcore.guest_tools.plan` | info | Guest tools plan generated |
| `aegisvmcore.guest_tools.schema_check` | info | Guest tools schema/config parsed |
| `aegisvmcore.guest_tools.smoke` | info/error | Guest tools smoke suite completed |
| `aegisvmcore.guest_tools.event.sample` | info | Sample guest tools event emitted |
| `guest_tools.channel.unavailable` | warning | Guest tools channel is missing or disconnected |
| `guest_tools.agent.hello` | info | Guest agent announced version and capabilities |
| `guest_tools.heartbeat.received` | debug/info | Heartbeat received from guest agent |
| `guest_tools.heartbeat.timeout` | warning | Guest heartbeat exceeded timeout |
| `guest_tools.guest_info.updated` | info | Guest OS/IP/hostname information changed |
| `guest_tools.time_sync.requested` | info | Host requested guest time synchronization |
| `guest_tools.clipboard.blocked` | warning | Clipboard transfer blocked by policy |
| `guest_tools.clipboard.synced` | info | Clipboard metadata sync completed |
| `guest_tools.shared_folder.path_rejected` | warning | Shared folder guest path rejected |
| `guest_tools.shared_folder.transfer_failed` | error | Shared folder transfer failed |
| `guest_tools.power.shutdown_requested` | info | Graceful shutdown requested through guest agent |
| `guest_tools.power.reboot_requested` | info | Graceful reboot requested through guest agent |
| `guest_tools.command.ack` | debug/info | Guest acknowledged a host command |
| `guest_tools.command.error` | warning/error | Guest returned a command error |

## Windows Guest Events

| Event | Severity | Purpose |
| --- | --- | --- |
| `aegisvmcore.windows_guest.plan` | info | Windows compatibility plan generated |
| `aegisvmcore.windows_guest.schema_check` | info | Windows guest schema/config parsed |
| `aegisvmcore.windows_guest.smoke` | info/error | Windows guest compatibility smoke suite completed |
| `aegisvmcore.windows_guest.event.sample` | info | Sample Windows guest event emitted |
| `windows_guest.compatibility.plan_created` | info | Compatibility checklist generated |
| `windows_guest.uefi.configured` | info | UEFI/OVMF boot path configured |
| `windows_guest.acpi.validation_planned` | info | ACPI validation manifest generated |
| `windows_guest.boot.stage` | info | Windows boot stage changed |
| `windows_guest.interrupt.unhandled` | warning | Unhandled interrupt observed |
| `windows_guest.interrupt.storm` | error | Interrupt storm detected |
| `windows_guest.timer.calibration_timeout` | error | Timer calibration timed out |
| `windows_guest.storage.boot_device_missing` | error | Windows boot disk was not visible |
| `windows_guest.display.blank_after_handoff` | warning | Display went blank after firmware handoff |
| `windows_guest.bugcheck.detected` | error | Bugcheck or stop code captured |
| `windows_guest.failure_capture.planned` | info | Failure capture fields configured |

## Display Events

| Event | Severity | Purpose |
| --- | --- | --- |
| `aegisvmcore.display.plan` | info | Display console plan generated |
| `aegisvmcore.display.schema_check` | info | Display schema/config parsed |
| `aegisvmcore.display.smoke` | info/error | Display smoke suite completed |
| `aegisvmcore.display.event.sample` | info | Sample display event emitted |
| `display.framebuffer.created` | info | Framebuffer surface created |
| `display.framebuffer.updated` | debug | Dirty framebuffer rectangles recorded |
| `display.framebuffer.presented` | info | Frame presented to host console |
| `display.framebuffer.no_updates` | warning | No framebuffer updates arrived during boot window |
| `display.renderer.initialized` | info | Host renderer initialized |
| `display.renderer.upload_failed` | error | Host texture upload failed |
| `display.renderer.present_latency_high` | warning | Present latency exceeded threshold |
| `display.resize.requested` | info | Host or guest requested display resize |
| `display.resize.rejected` | warning | Resize request rejected by policy or bounds |
| `display.input.captured` | info | Keyboard or mouse capture entered |
| `display.input.released` | info | Keyboard or mouse capture released |
| `display.input.injected` | debug | Input event injected into guest model |
| `display.console.fullscreen_entered` | info | Console entered fullscreen mode |
| `display.console.fullscreen_exited` | info | Console exited fullscreen mode |
| `display.fallback.serial_enabled` | info/warning | Serial fallback console became available |

## Reliability Events

| Event | Severity | Purpose |
| --- | --- | --- |
| `aegisvmcore.reliability.plan` | info | Reliability plan generated |
| `aegisvmcore.reliability.schema_check` | info | Reliability schema/config parsed |
| `aegisvmcore.reliability.smoke` | info/error | Reliability smoke suite completed |
| `aegisvmcore.reliability.event.sample` | info | Sample reliability event emitted |
| `reliability.profiler.sample` | info/debug | Profiler sample captured |
| `reliability.exits.window_completed` | info | VM exit analytics window completed |
| `reliability.latency.sample` | debug/info | Latency sample recorded |
| `reliability.watchdog.triggered` | warning/error | Watchdog condition exceeded policy |
| `reliability.watchdog.evaluated` | info | Watchdog rules evaluated |
| `reliability.crash_report.created` | error/info | Crash report bundle created |
| `reliability.recovery.step` | info/error | Crash recovery step completed or failed |
| `reliability.leak.warning` | warning | Leak detector warning threshold exceeded |
| `reliability.stress.iteration` | info/error | Stress-test iteration completed |
| `reliability.report.generated` | info | Automated reliability report generated |
