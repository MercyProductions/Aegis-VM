# UI Integration Plan

The production UI should not show AegisVMCore guest tools as usable until the backend can boot a Linux guest and the channel exists. Once it is ready, add guest tools surfaces gradually.

## VM Dashboard

- Guest tools badge: unavailable, starting, healthy, degraded, timeout.
- Guest OS and IP, only when reported by the agent.
- Graceful shutdown button when healthy.
- Warning banner when guest tools are enabled but not installed.

## VM Detail Page

- Agent version.
- Last heartbeat.
- Guest OS/hostname/IP.
- Shared folders table.
- Clipboard mode.
- Time sync status.
- Recent integration events.

## Settings

- Enable guest tools per VM.
- Clipboard mode selector.
- Shared folder add/edit/remove.
- Time sync toggle.
- Heartbeat interval and timeout under advanced settings.
- Diagnostics log level with payload redaction always enforced.

## Event Timeline

Add events for hello, heartbeat, timeout, guest info update, time sync, clipboard decision, shared folder transfer, shutdown request, reboot request, ack, and error.
