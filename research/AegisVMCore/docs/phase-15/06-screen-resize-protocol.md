# Screen Resize Protocol

Resize is a negotiation, not just a host window event.

## Policy Modes

| Mode | Behavior |
| --- | --- |
| disabled | Host never proposes resize |
| hostSuggests | Host suggests a size and guest may ignore it |
| guestConfirms | Host waits for guest confirmation before changing mode |
| immediateForResearch | Harness-only mode for deterministic tests |

## Bounds

Initial bounds:

- minimum 640x480.
- maximum 3840x2160.
- one scanout.

## Flow

```text
host window resize
  -> resize request
  -> bounds validation
  -> guest mode proposal
  -> guest ack or reject
  -> framebuffer reconfiguration
  -> display event
```

If resize fails, keep the current mode and log the reason.
