# Test Signing Setup Notes

These notes are for a dedicated test machine only. Do not enable test signing on a daily-use host unless you accept the security tradeoff.

## Requirements

- Visual Studio with Windows driver tooling.
- Windows Driver Kit.
- Administrator access on the test machine.
- Kernel debugging ready before VMX/SVM experiments.
- Recovery media or restore point.

## Build

Use a Developer Command Prompt or Visual Studio configured for WDK:

```powershell
msbuild "research\AegisVMCore\driver\AegisVMCoreDrv\AegisVMCoreDrv.vcxproj" /p:Configuration=Debug /p:Platform=x64
```

## Enable Test-Signed Driver Loading

Microsoft documents the test-signing boot option through BCDEdit. On a dedicated test machine:

```powershell
bcdedit /set testsigning on
```

Reboot after changing this setting. Windows displays a test mode watermark when test signing is enabled.

## Disable Test-Signed Driver Loading

```powershell
bcdedit /set testsigning off
```

Reboot again.

## Important Boundaries

- Test-signed drivers are for development and testing only.
- Public distribution requires a real driver signing plan.
- The Aegis desktop app must not enable test signing, install drivers, or change boot configuration.

