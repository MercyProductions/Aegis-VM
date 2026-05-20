# Input Handling Design

The console needs predictable keyboard and mouse capture before it needs advanced graphics.

## Capture

- show visible capture state.
- capture mouse and keyboard only when the console is focused.
- release on focus loss.
- release shortcut defaults to RightCtrl.
- fullscreen mode must keep the release shortcut visible in chrome or overlay.

## Injection

Input events are ordered and timestamped:

- key down.
- key up.
- pointer move.
- pointer button down/up.
- pointer wheel.
- capture changed.
- Send Ctrl+Alt+Del command.

## Mouse Modes

- absolute pointer first.
- relative pointer later.
- captured relative mode for games or OS installers later.

## Clipboard Awareness

Copy/paste should route through Phase 13 guest tools policy when guest tools are available. If guest tools are absent, paste-as-keystrokes can be a visible fallback later.
