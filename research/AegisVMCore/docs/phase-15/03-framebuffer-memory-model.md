# Framebuffer Memory Model

Initial framebuffer:

- 1024x768 default.
- BGRA32.
- 4 bytes per pixel.
- stride equals width times bytes per pixel.
- guest physical address is explicit.
- dirty tracking is enabled.

## Dirty Rectangles

Every guest update should become a bounded dirty rectangle:

- reject empty rectangles.
- reject rectangles starting outside the framebuffer.
- clip rectangles that extend past the framebuffer edge.
- coalesce overlapping rectangles before host upload.

## Host Upload

Only dirty rectangles should be uploaded when possible. Full-frame upload is useful as a debug mode but should not be the default.

## Safety

Guest-provided rectangle coordinates are untrusted. Validate every coordinate and checked arithmetic path before touching host memory.
