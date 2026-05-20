# Windows Driver Requirements

AegisVMCore needs a Windows kernel driver only for privileged virtualization operations that cannot be performed safely from normal usermode.

## Toolchain

- Visual Studio with Windows SDK.
- Windows Driver Kit.
- Driver signing tools from the WDK.
- Dedicated test machine or disposable test environment.
- Kernel debugging setup before guest execution experiments.

## Driver Model

The first driver can be a minimal device driver with a small IOCTL surface. KMDF can simplify PnP and queue management, but low-level VMX/SVM operations still require careful native kernel code.

Recommendation:

- Use KMDF for device lifetime, request queues, synchronization, and basic IOCTL plumbing if it does not obscure low-level control.
- Keep CPU-specific VMX/SVM code in small native modules with strict ownership.
- Keep the usermode controller responsible for policy and orchestration.

## Signing

On x64 Windows, kernel-mode drivers must be signed before Windows will load them. Development can use test signing on dedicated machines. Public distribution requires a real signing and certification plan.

## Driver Objects

Initial internal objects:

- Driver global state.
- Device context.
- Host capability cache.
- Per-processor virtualization state.
- VM context.
- vCPU context.
- Guest memory map.
- EPT/NPT context.
- Telemetry ring buffer.

## IOCTL Requirements

- Version every structure.
- Include explicit input and output sizes.
- Validate all user-provided handles.
- Validate every memory range.
- Return structured status, not only `NTSTATUS`.
- Never block driver unload on an uninterruptible user request.

## Build Gates

The driver should not grow a run loop until these gates pass:

1. Loads and unloads cleanly.
2. Reports version.
3. Reports CPU feature data.
4. Fails gracefully when virtualization is unavailable.
5. Can be stress-tested for repeated open/close and IOCTL calls.

