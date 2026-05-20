# Backend Migration Tooling

Phase 19 backend tooling validates the QEMU-to-native migration contracts.

Run:

```powershell
.\tools\backend\Check-BackendMigration.ps1
```

Use `-SkipBuild` for a quick schema and sample validation pass.

The migration sample intentionally defaults to hybrid mode. Native experimental mode stays blocked until subsystem maturity and fallback recovery gates pass.
