# Resource and Latency Tracking

## Host Resource Monitor

Track:

- host CPU percent.
- VM process CPU percent.
- working set and private bytes.
- committed guest memory.
- thread and handle counts.
- disk bytes per second.
- network bytes per second.
- display present latency.
- host free memory and disk space.

## Guest Resource Reports

Guest resource reporting is optional and depends on guest tools.

Guest reports are advisory. Host runtime state remains authoritative for lifecycle, crashes, and cleanup.

## Latency Channels

- disk read.
- disk write.
- network transmit.
- network receive.
- display present.
- input inject.
- snapshot restore.
- VM start.
- VM stop.

Track p50, p95, p99, max, and sample count.
