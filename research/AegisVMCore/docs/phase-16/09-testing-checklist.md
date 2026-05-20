# Testing Checklist

- Reliability schema parses.
- Sample reliability config parses.
- Exit counter totals match window totals.
- Host memory growth is calculated.
- Latency samples include disk, network, and display channels.
- Watchdog evaluator does not trigger for healthy sessions.
- Negative watchdog tests trigger for stale sessions later.
- Crash report format has required fields.
- Stress suite includes repeated boot and crash recovery tests.
- Automated report includes findings.
- Production app remains isolated from AegisVMCore.

Future integration tests:

- QEMU-backed session produces a reliability summary.
- repeated boot/shutdown loop creates a report.
- crash recovery loop leaves no orphan process.
- leak detection catches simulated handle/runtime-folder growth.
- display latency appears in reports.
- guest tools reports are joined when available.
