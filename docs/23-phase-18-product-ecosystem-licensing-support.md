# Phase 18 Product Ecosystem, Licensing, Docs, and Support Tooling

Phase 18 turns AegisVM into something that can be operated like a product: users can understand it, install it, choose a tier, troubleshoot problems, export support data, and read release notes without needing direct developer help.

This phase does not add payment processing or a real account server. It creates the contracts, documentation, and local workflows that a future service can safely plug into.

## Success Condition

A user can:

- understand what AegisVM does.
- install or run it portably.
- choose a free or paid tier.
- validate a license online or offline in a planned flow.
- find troubleshooting guidance.
- export a local support bundle.
- draft a feedback or support report.
- understand feature flags and release notes.
- review privacy and security behavior before sharing data.

## Productization Roadmap

```text
product docs
  -> first-run guidance
  -> account/license state
  -> feature tier checks
  -> feature flags
  -> help center
  -> troubleshooting flows
  -> support issue draft
  -> local support bundle
  -> release notes
```

The product layer must never become a hidden dependency for core safety. If licensing, account access, or the support service fails, the app should still open, show diagnostics, and preserve VM data.

## Licensing Model

Recommended tiers:

- Community: local VM creation, QEMU backend, basic snapshots, local support bundles, self-service docs.
- Pro: snapshot timeline, custom templates, basic automation, priority issue workflow.
- Workstation: advanced networking, scheduled snapshots, deeper diagnostics, preview features.
- Enterprise: offline signed license files, managed policy, enterprise support metadata, future admin deployment.

Core safety features are not paid-only:

- config backup.
- crash recovery.
- support bundle export.
- diagnostics needed to understand failures.
- uninstall data preservation.
- security and release notes.

## Offline and Online Validation Plan

Offline validation:

1. Load a signed license file.
2. Validate required fields.
3. Verify signature using a pinned public key.
4. Check tier, expiration, machine or organization binding, and feature list.
5. Cache a last-known-good result for a limited grace period.
6. Fall back to Community when validation fails.

Online validation:

1. User signs in through a product account.
2. Service returns a signed entitlement token.
3. Desktop stores the token locally.
4. Offline checks use the token until it expires.
5. App refreshes the token when updates or account changes occur.

Failure rules:

- Never stop a running VM solely because a license check fails.
- Never hide diagnostics required for data recovery.
- Never require a network connection to read docs or export logs.

## Feature Tier System

Feature checks should use stable IDs:

- `vm.create`
- `backend.qemu`
- `snapshots.basic`
- `snapshots.timeline`
- `templates.custom`
- `automation.basic`
- `automation.scheduled`
- `networks.advanced`
- `diagnostics.deep`
- `support.bundle`
- `license.offline`

The UI should explain disabled paid features without breaking the workflow. For example, a Community user can still create and boot a VM, but scheduled snapshots can show an upgrade note.

## Feature Flags

Feature flags control rollout risk, not core product identity.

Initial flags:

- `ui.help-center`
- `support.issue-draft`
- `license.offline-file`
- `updates.release-notes`
- `diagnostics.deep-report`

Rules:

- Security fixes and safety notes are never hidden by flags.
- Feature flags must default safely.
- Paid-tier feature flags must also pass license entitlement checks.
- Remote rollout can be added later; local config comes first.

## Documentation Plan

User docs live under `docs/product`:

```text
docs/product/
  README.md
  quick-start.md
  troubleshooting.md
  licensing.md
  support.md
  privacy-security.md
  release-notes.md
```

The same content can later feed a static docs site and an in-app help center. Keep pages short, task-driven, and searchable.

## In-App Help Center

The help center should include:

- Quick Start.
- Backend Setup.
- Create a VM.
- Snapshots.
- Troubleshooting.
- Licensing.
- Privacy and Security.
- Export Support Bundle.
- Release Notes.

Help should work offline from bundled Markdown. A future online docs site can be linked, but the desktop app should not depend on it.

## Troubleshooting Knowledge Base

Initial articles:

- QEMU backend not found.
- UEFI firmware missing.
- VM fails to start.
- VM process crashed.
- ISO path missing.
- Disk path missing.
- NAT networking does not work.
- WHPX acceleration unavailable.
- Snapshot restore warning.
- Support bundle export.

Each article should include symptoms, checks, fixes, and escalation data.

## Support Tooling Design

Support flow:

1. User opens Help or Diagnostics.
2. User selects an issue type.
3. App generates a support issue draft.
4. User optionally creates a local support bundle.
5. App previews what is included and excluded.
6. User copies the draft or attaches the bundle manually.

No automatic upload is allowed in Phase 18.

Support bundles should include:

- logs.
- diagnostics.
- VM profile JSON.
- settings JSON.
- support manifest.

Support bundles should exclude:

- VM disks.
- ISO files.
- memory dumps unless explicitly selected later.
- credentials.
- private license tokens.

## Feedback and Report Issue Flow

Draft templates:

- VM failed to start.
- Backend setup problem.
- Licensing or activation issue.
- Snapshot restore issue.
- Networking issue.
- Display/input issue.
- Performance issue.
- Documentation feedback.

The first implementation can be copy-to-clipboard plus local bundle export. A future authenticated support portal can upload only after explicit review.

## Release Notes System

Release notes should be versioned and channel-aware:

- highlights.
- fixes.
- breaking changes.
- known issues.
- security notes.

Release notes must be readable offline after an update. Security notes must never be hidden behind paid tiers or feature flags.

## UI Integration Plan

Add these screens:

- Account and License settings.
- Feature tier comparison.
- Help Center.
- Troubleshooting guided flow.
- Support Bundle preview.
- Feedback draft dialog.
- Release Notes dialog after update.

The VM dashboard should stay focused on VM work; product/account surfaces belong in Settings, Help, and About.

## Coding Order

1. Add productization models and service.
2. Add license, feature flag, and release note schemas.
3. Add sample license, feature flag, and release note files.
4. Add product docs.
5. Add productization check script.
6. Add Account and License settings UI.
7. Add Help Center view.
8. Add Troubleshooting guided flow.
9. Add support issue draft export.
10. Implement cryptographic license signature validation.
11. Add optional online account adapter.

## Testing Checklist

- Community tier can create and run a VM.
- Paid-only features show clear disabled states.
- Offline license sample validates schema.
- Invalid license falls back safely.
- Feature flag sample validates.
- Help docs are present and readable offline.
- Support issue draft is generated without network.
- Support bundle excludes disks and ISOs.
- Release notes sample renders required fields.
- Privacy doc states no automatic upload.

## Known Limitations

- No real payment, account, or license service exists yet.
- Offline license signatures are schema-planned but not enforced cryptographically yet.
- Feature flags are local config contracts, not remote rollout infrastructure.
- Help center UI is not wired into WPF yet.
- Support submission is manual copy/export only.
- License tier language is a product plan, not a legal license agreement.
