# AegisVMCore Usermode Controller

The controller will eventually be the usermode bridge between the backend adapter and the kernel driver.

Responsibilities:

- Validate Aegis VM profiles for AegisVMCore compatibility.
- Build launch plans.
- Open the driver device.
- Own VM and vCPU handles.
- Coordinate usermode device emulation.
- Collect driver telemetry.
- Convert low-level driver failures into structured backend errors.
- Keep all experimental behavior separate from the production QEMU backend.

The controller should start as a console or library used only by the harness. It should not be loaded by the desktop app until the diagnostics-only adapter gate exists.

