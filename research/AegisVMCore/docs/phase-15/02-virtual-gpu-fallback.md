# Virtual GPU Fallback Design

The first goal is a stable 2D console, not GPU acceleration.

## Fallback Stack

1. RAM framebuffer.
2. UEFI GOP framebuffer.
3. basic VGA fallback research.
4. virtio-gpu 2D.
5. accelerated graphics research later.

## RAM Framebuffer

The RAM framebuffer path maps a guest-writable memory range as pixels:

- fixed width and height.
- BGRA32 first.
- explicit stride.
- dirty rectangle tracking.
- no 3D commands.

## virtio-gpu 2D Research

virtio-gpu 2D should begin with display-info, resource creation, backing attachment, scanout, transfer-to-host, and resource-flush commands.

Do not expose virgl, blob resources, Venus, or accelerated contexts in Phase 15.

## Failure Policy

- unsupported format: use software conversion or serial fallback.
- no updates: show no-framebuffer diagnostic.
- resize rejected: keep current mode.
- renderer failure: keep VM running and show fallback console.
