# Host Rendering Pipeline

The first host renderer should use Direct3D 11 because it is mature and maps well to a 2D texture console path.

## Pipeline

```text
dirty rectangles
  -> host staging buffer
  -> Direct3D 2D texture update
  -> textured quad
  -> swap chain present
```

## Rendering Rules

- Keep device emulation off the UI thread.
- Present only when pixels change unless diagnostics mode requests otherwise.
- Coalesce dirty rectangles.
- Drop display frames under pressure rather than blocking vCPU exit handling.
- Track frame time, present latency, bytes uploaded, and dirty rectangle count.

## Modes

- windowed.
- fullscreen.
- borderless fullscreen.

Borderless fullscreen should be the first fullscreen implementation because focus recovery is easier.
