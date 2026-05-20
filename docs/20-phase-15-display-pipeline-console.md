# Phase 15 Display Pipeline, Virtual GPU Fallback, and Console Experience

Phase 15 designs the basic VM display and console experience before any advanced GPU acceleration or passthrough work.

This is still an AegisVMCore research layer. It does not replace the QEMU backend or integrate into production VM launch.

## Goal

Create a reliable basic graphical console:

- RAM framebuffer or GOP framebuffer first.
- virtio-gpu 2D research later.
- host-side texture upload and present pipeline.
- keyboard and mouse capture.
- screen resize protocol.
- fullscreen and windowed modes.
- scaling options.
- clipboard-aware console actions through guest tools.
- serial/debug fallback console.
- display diagnostics and performance metrics.

## Architecture

```text
guest display writes
  -> framebuffer or virtual display command
  -> dirty rectangle tracker
  -> host staging buffer
  -> Direct3D texture upload
  -> console surface
  -> input capture and injection
  -> fallback serial/debug console when graphics fails
```

## First Adapter Strategy

Start with a simple framebuffer surface. It is not glamorous, but it gives deterministic pixels, dirty rectangle tracking, and host renderer tests without requiring a full guest GPU driver.

The virtual GPU fallback path should move in layers:

1. RAM framebuffer.
2. UEFI GOP framebuffer.
3. basic VGA fallback research.
4. virtio-gpu 2D command surface.
5. accelerated graphics much later.

## Console Experience

The production UI should eventually provide:

- embedded windowed console.
- fullscreen and borderless fullscreen.
- native, fit, fill, stretch, and integer scaling.
- visible keyboard/mouse capture state.
- release capture shortcut.
- Send Ctrl+Alt+Del command.
- clipboard-aware paste through guest tools policy.
- serial/debug fallback tab.
- display metrics drawer.

## Success Condition

A Linux or Windows guest can show a usable basic graphical console, accept reliable input, handle resize requests predictably, and fall back to serial/debug output when the graphical display path fails.

## Known Limitations

- No real guest-visible display adapter is wired yet.
- No Direct3D renderer is implemented yet.
- No 3D acceleration, virgl, GPU passthrough, or advanced Windows graphics support exists.
- Multi-monitor is research-only.
- Clipboard-aware console actions depend on Phase 13 guest tools.
