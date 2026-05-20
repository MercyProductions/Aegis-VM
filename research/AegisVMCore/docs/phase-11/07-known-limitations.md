# Known Limitations

- Raw is the only executable disk format in the harness.
- qcow2 is research-only and must be handled with QEMU tools for now.
- AegisSparseV0 is only a proposed custom format.
- Full-copy restore is designed but not implemented against guest execution.
- Copy-on-write snapshots are not implemented.
- Suspend/resume is research-only.
- No production VM disk should be opened by AegisVMCore.
- No Windows boot, GPU passthrough, advanced networking, or production integration is included.

