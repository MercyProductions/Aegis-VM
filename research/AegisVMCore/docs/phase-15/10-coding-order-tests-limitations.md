# Coding Order, Tests, and Limitations

## Coding Order

1. Add display console models and schema.
2. Add framebuffer descriptor and bounds checks.
3. Add dirty rectangle tracker.
4. Add input event queue.
5. Add resize request validator.
6. Add fallback serial console model.
7. Add display performance metrics.
8. Add harness smoke tests.
9. Add Direct3D11 texture upload prototype.
10. Add host UI console control experiment.
11. Wire framebuffer updates from Linux boot experiment.
12. Add Windows GOP framebuffer experiment.
13. Add virtio-gpu 2D command research.
14. Add fullscreen and capture polish.
15. Add multi-monitor only after one scanout is stable.

## Test Checklist

- Display schema parses.
- Sample display config parses.
- Framebuffer size and stride are valid.
- Dirty rectangles are recorded.
- Dirty rectangles are clipped to bounds.
- Out-of-bounds rectangles are rejected.
- Input events are ordered.
- Capture release shortcut is defined.
- Resize accepts supported sizes.
- Resize rejects unsupported sizes.
- Metrics track frame and upload bytes.
- Serial fallback is available.
- Production app remains isolated from AegisVMCore.

## Known Limitations

- No guest-visible display adapter is wired yet.
- No Direct3D renderer is implemented yet.
- virtio-gpu is a research target, not an active device.
- No 3D acceleration.
- No GPU passthrough.
- Multi-monitor is disabled.
- Input injection is modeled but not connected to a running guest.
