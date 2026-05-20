# Watchdog Design

Watchdogs detect stuck systems without pretending every stall is fatal.

## Conditions

- no heartbeat.
- vCPU no progress.
- storage queue stalled.
- network queue stalled.
- display no present.
- process exited.
- memory growth exceeded.
- deadlock suspected.

## Actions

- record warning.
- capture diagnostics.
- request graceful stop.
- force stop after timeout.
- block restart until reviewed.

## Rules

- Watchdogs must be visible in reports.
- Watchdog actions must be deterministic.
- Force stop is a last resort.
- A watchdog trigger should collect evidence before cleanup.
- Repeated watchdog failures should block promotion.
