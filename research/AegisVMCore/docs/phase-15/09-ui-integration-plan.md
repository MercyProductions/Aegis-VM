# UI Integration Plan

The future production UI should embed the console in the VM detail page.

## Console Toolbar

- pause/resume.
- fullscreen.
- scaling mode.
- release capture.
- Send Ctrl+Alt+Del.
- fallback console tab.
- diagnostics drawer.

## Display State

Show:

- resolution.
- scaling mode.
- capture state.
- frame rate.
- dirty rectangle count.
- upload bytes.
- present latency.
- fallback state.

## Layout

Keep the console surface primary. Logs and metrics should be available, but not competing with the display unless the user opens diagnostics.
