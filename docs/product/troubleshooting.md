# Troubleshooting

## QEMU Backend Not Found

Symptoms:

- Backend status says missing dependency.
- Launch preview is unavailable.

Checks:

- Confirm `qemu-system-x86_64.exe` exists.
- Confirm `qemu-img.exe` exists.
- Check `AEGISVM_QEMU_HOME`.
- Check the configured backend folder.

Fixes:

- Select the QEMU folder in Settings.
- Install QEMU manually.
- Run diagnostics again.

## UEFI Firmware Missing

Symptoms:

- UEFI guest cannot boot.
- Firmware warning appears.

Fixes:

- Select an OVMF firmware path.
- Use BIOS mode only when the guest supports it.

## VM Fails To Start

Checks:

- ISO path exists.
- Disk path exists.
- No duplicate VM launch is running.
- Disk folder is writable.
- Launch arguments preview looks correct.

Fixes:

- Re-select ISO.
- Recreate missing disk.
- Stop stuck backend process from the app recovery flow.
- Export support bundle if the issue repeats.

## Networking Does Not Work

Checks:

- Confirm network mode is NAT for the first test.
- Confirm guest OS sees the network adapter.
- Check backend logs.

Fixes:

- Start with NAT mode.
- Avoid advanced bridged or host-only modes until diagnostics pass.

## Export Support Bundle

Support bundles include logs, diagnostics, profiles, settings, and a manifest. They exclude disks, ISOs, and memory dumps by default.
