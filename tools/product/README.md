# Product Tooling

Phase 18 product tooling validates licensing, feature flag, release notes, and documentation artifacts.

Run:

```powershell
.\tools\product\Check-Productization.ps1
```

Use `-SkipBuild` for a quick schema and documentation check.

The sample license is not a real entitlement. It exists only to validate the offline license file shape until real signing and account infrastructure exist.
