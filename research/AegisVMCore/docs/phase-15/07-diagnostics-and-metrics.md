# Diagnostics and Metrics

Display systems fail quietly unless they are instrumented. Phase 15 tracks both correctness and responsiveness.

## Diagnostics

- framebuffer created.
- framebuffer updated.
- no framebuffer updates.
- unsupported framebuffer format.
- renderer initialized.
- texture upload failed.
- present latency high.
- resize requested.
- resize rejected.
- input captured.
- input released.
- input injected.
- fullscreen entered/exited.
- serial fallback enabled.

## Metrics

- frames presented.
- dirty rectangles.
- bytes uploaded.
- average frame time.
- last present latency.
- estimated frames per second.
- input events queued.
- dropped display frames later.

## Failure Bundles

Display failure bundles should include VM ID, resolution, format, stride, framebuffer address, dirty queue depth, renderer backend, last present latency, and fallback state.
