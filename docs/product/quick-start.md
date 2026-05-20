# Quick Start

## Install Or Run Portable

Use the installer when available, or run the portable build from a writable folder. Portable mode stores data beside the app under `AegisVMData`.

## Configure Backend

AegisVM currently uses QEMU as the real VM backend.

Backend lookup order:

1. Per-VM configured backend path.
2. App-local `backends/qemu` folder.
3. `AEGISVM_QEMU_HOME`.
4. `PATH`.
5. User-selected folder.

Run diagnostics after selecting a backend.

## Create A VM

1. Open the VM wizard.
2. Pick OS type.
3. Select ISO.
4. Choose CPU, RAM, disk size, firmware mode, and networking.
5. Review summary.
6. Create the VM.

## Boot

Start the VM from the dashboard. Watch backend status, launch preview, live logs, and boot progress. If the VM fails to start, open Troubleshooting and export a support bundle.

## Export Logs

Use support bundle export from Help or Diagnostics. Bundles are local by default and exclude VM disks and ISO files.
