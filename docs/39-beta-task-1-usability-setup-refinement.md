# Beta Task 1 Usability and Setup Refinement

## Scope Decision

This is Stable Beta work. It improves first-run usability and guided VM creation without changing the backend abstraction, adding a new hypervisor, or silently installing dependencies.

## Implemented Files

- `src/aegisvm-host/VmCreationTemplate.cs`
- `src/aegisvm-host/MvpVmCreationRequest.cs`
- `src/aegisvm-host/MvpVmManager.cs`
- `src/aegisvm-ui/CreateVmWizardWindow.xaml`
- `src/aegisvm-ui/CreateVmWizardWindow.xaml.cs`
- `src/aegisvm-ui/MvpSetupWindow.xaml`
- `src/aegisvm-ui/MvpSetupWindow.xaml.cs`
- `src/aegisvm-ui/MainWindow.xaml.cs`
- `docs/specs/mvp-vm-profile.schema.json`

## Setup Flow Improvements

- Backend setup now includes an `Install Help` tab with plain-language QEMU setup and recovery guidance.
- Backend check can auto-fill missing or broken QEMU paths when QEMU is detected.
- A `Use Detected` action lets users apply detected `qemu-system-x86_64.exe` and `qemu-img.exe` paths.
- Setup guidance explains that QEMU, Windows optional features, certificates, and drivers are never installed silently.
- Backend details include recovery suggestions for missing QEMU, missing `qemu-img`, missing UEFI firmware, and slow/non-accelerated operation.

## VM Creation Improvements

- The creation wizard is now template-driven.
- Supported templates:
  - Windows 11
  - Windows 10
  - Ubuntu Desktop
  - Debian
  - Lightweight Linux
  - Custom
- Beginner mode uses template recommendations and locks resource fields.
- Advanced mode unlocks CPU, RAM, disk size, firmware, OS type, and network mode.
- Mock and QEMU can be selected during creation.
- Template metadata is stored in `VmProfile.TemplateId` and `beta.creation.template`.
- Recommended presets are applied to the profile.

## Validation and Recovery

- ISO validation checks extension, existence, readability, empty files, and implausibly tiny files.
- Wizard warnings detect likely OS/template mismatches based on ISO filename.
- Warnings explain when QEMU+UEFI needs OVMF/edk2 firmware.
- Review screen includes recovery suggestions before creation.
- Profile editing now uses the stronger ISO validation path too.

## Testing Checklist

- Fresh first-run setup shows Settings, Backend Check, and Install Help.
- With empty QEMU paths, Backend Check detects common QEMU installs and fills paths if found.
- `Use Detected` applies detected paths.
- Missing QEMU explains install and manual browse recovery.
- Create Windows 11 template in beginner mode and verify 4 CPU, 8192 MB RAM, 96 GB disk, UEFI.
- Create Ubuntu template and verify 2 CPU, 4096 MB RAM, 40 GB disk.
- Disable beginner mode and verify resource fields are editable.
- Choose QEMU in the wizard and verify the created profile stores `mvp.backend=qemu`.
- Select a missing ISO and confirm the wizard blocks creation.
- Select a wrong-looking ISO name and confirm the wizard warns but does not crash.
- Build passes with zero warnings.

## Known Limitations

- Dependency guidance is instructional only; the app does not download or install QEMU.
- Windows 11 TPM/Secure Boot support is still not implemented.
- Templates are static local recommendations, not a remote catalog.
- Advanced networking remains outside the guided wizard.
- ISO filename mismatch detection is heuristic and intentionally non-blocking.

## Next Task

Beta Task 2 should focus on first real user-session hardening: guided launch readiness checks before `Start`, clearer failed-boot triage, and a single recovery panel that maps backend diagnostics to safe actions.
