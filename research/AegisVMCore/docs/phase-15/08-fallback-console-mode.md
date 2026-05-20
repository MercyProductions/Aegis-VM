# Fallback Console Mode

The fallback console is the emergency light for display bring-up.

## Sources

- serial COM1.
- early boot debug output.
- text mode fallback later.
- host-side boot/device events.

## Activation

Show fallback console when:

- no display adapter is exposed.
- framebuffer does not update during boot timeout.
- host renderer fails.
- guest is in early boot/debug mode.
- display format is unsupported.

The fallback console should sit beside the graphical console, not replace it permanently.
