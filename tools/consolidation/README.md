# Platform Consolidation Tooling

Phase 20 tooling validates final platform consolidation artifacts.

Run:

```powershell
.\tools\consolidation\Check-PlatformConsolidation.ps1
```

Use `-SkipBuild` to validate docs, schemas, policy samples, plugin permission defaults, stable-release gates, and roadmap horizons without rebuilding.

Sensitive plugin permissions must remain default-deny. Stable release must have blocking gates. Native driver and native CPU execution remain gated until safety evidence exists.
