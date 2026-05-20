# VM Exit Analytics

VM exit frequency is one of the clearest signals of virtualization overhead.

## Track Separately

- CPUID.
- MSR read/write.
- I/O port.
- MMIO.
- EPT/NPT violation.
- HLT.
- interrupt window.
- triple fault.
- unknown exits.

## Windows

Correlate exit spikes with ACPI, APIC, timer, storage, display, and boot stage events.

## Linux

Correlate exit spikes with serial, timer, block, network, and panic events.

## Hotspot Rules

- single category above 70 percent of exits.
- sustained exit rate above threshold.
- max handler time above threshold.
- exit spike immediately before boot failure.

The report should show count, exits per second, average handling time, and max handling time.
