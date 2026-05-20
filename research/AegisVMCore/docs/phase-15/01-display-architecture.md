# Display Architecture

Phase 15 introduces the basic display and console architecture for AegisVMCore.

```text
guest framebuffer
  -> dirty rectangle tracker
  -> display device model
  -> host render bridge
  -> Direct3D texture
  -> VM console UI
```

## Components

| Component | Responsibility |
| --- | --- |
| DisplayDevice | Exposes framebuffer or 2D virtual GPU commands to the guest |
| FramebufferManager | Owns dimensions, format, stride, guest address, and dirty rectangles |
| RenderBridge | Copies dirty rectangles into host-side staging resources |
| HostRenderer | Uploads pixels to a Direct3D texture and presents to the console |
| InputCapture | Captures keyboard and mouse focus in the console |
| InputInjector | Converts host input into guest-visible input events |
| ResizeController | Negotiates host window size and guest display modes |
| FallbackConsole | Shows serial/debug output when graphics is unavailable |

## Boundary

Display failure should not stop the VM. If the framebuffer stalls or host rendering fails, the VM remains running and the UI exposes the fallback console and diagnostics.
