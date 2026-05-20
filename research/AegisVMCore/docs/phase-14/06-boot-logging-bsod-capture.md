# Boot Logging and BSOD Capture

## Boot Stage Logging

Track boot stages as a host-side timeline:

- Firmware entry.
- Windows Boot Manager.
- `winload.efi`.
- kernel init.
- PnP enumeration.
- session init.
- login UI.

Each event should include VM ID, boot attempt ID, firmware digest, ACPI digest, last VM exit, and recent device event.

## Windows Boot Logs

Prepared lab images can use BCDEdit options for boot logging and kernel debugging. These settings belong in disposable guests and should be recorded in the host boot attempt metadata.

Guest artifacts to collect later:

- `%WINDIR%\Ntbtlog.txt`
- Windows setup logs.
- minidumps or memory dump files.
- event logs after first successful boot.

## BSOD Capture

The host should capture:

- bug check code.
- bug check parameters.
- last boot stage.
- last VM exit reason.
- last ACPI table digest.
- recent storage events.
- recent interrupt/timer events.

The host must stop after repeated boot failures and preserve logs. It should not scrape arbitrary guest memory by default.
