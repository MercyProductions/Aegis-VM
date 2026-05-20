# Safe Harness Implementation Plan

## First Harness Version

Build a research-only console app:

```text
research/AegisVMCore/harness/src/AegisVMCore.Harness/AegisVMCore.Harness.csproj
```

It should be excluded from the production solution. If a solution is needed, create a separate research solution under `research/AegisVMCore`.

## Commands

```text
diagnostics
schema-check
write-sample-log
driver-version
load-unload --repeat 20
caps
```

Only the first three commands are safe before a driver exists.

## Diagnostics Fields

- OS version.
- Process architecture.
- Elevated/admin status.
- CPU vendor.
- CPUID virtualization bits if implemented.
- Total RAM.
- Free disk space for research logs.
- Whether the main Aegis desktop binaries are present.
- Whether the QEMU backend files were modified during the run.

## Output

Write to:

```text
research/AegisVMCore/logs/harness-<timestamp>-<runid>.jsonl
```

Each line should be one event envelope from the telemetry draft.

## Safety Prompts

Before any command that can touch a driver, require explicit flags:

```text
--i-understand-this-is-kernel-code
--requires-dedicated-test-machine
```

The harness should refuse driver commands without those flags.

