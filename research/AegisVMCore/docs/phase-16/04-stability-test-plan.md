# Stability Test Plan

Start with repeatable short tests before overnight runs.

## Test Order

1. Repeated boot/shutdown loop.
2. Disk I/O pressure with integrity checks.
3. Snapshot restore loop.
4. Network latency sweep.
5. Display resize loop.
6. Guest tools heartbeat loss.
7. Crash recovery loop.
8. Overnight idle session.

## Stop Conditions

- three consecutive boot failures.
- host free memory below safety floor.
- watchdog force-stop action.
- storage integrity failure.
- snapshot rollback failure.
- orphaned backend process.
- unexplained deadlock.

Every stress run should produce a reliability report.
