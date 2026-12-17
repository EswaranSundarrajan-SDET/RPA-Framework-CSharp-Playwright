# Production deployment gate

This framework is a synthetic, local, browser-RPA reference implementation. The following criteria must be independently approved for a real application. No real business write is enabled by this implementation.

## Implemented engineering controls

- Reusable framework project for bounded concurrency, read retry, isolated browser contexts and atomic file replacement.
- JSON/CSV schema and business validation; dry-run default; explicit execute flag.
- One transaction per isolated context; controlled origin; no downloads; service workers blocked.
- Intent journal before submission; no automatic write retry; read-back reconciliation; conflicts and corrupt state fail closed.
- Local durable demo store with reference uniqueness and process locks. Local disk storage is not a distributed queue, database, or high-availability guarantee.
- Per-run HTML/JSON/summary reports, synthetic-only structured logs, deterministic exit codes.
- Automated framework checks, restart/replay and corrupt state cases, dependency audit, Dependabot and CI artifacts.

## Operator runbook

1. Validate input using dry-run and review the report. Confirm the target is the local demo.
2. Execute explicitly with the same input and dedicated state directory.
3. Exit 0: inspect report and archive it. Exit 1: reconcile Review/Failed/Skipped items with the authoritative application; do not blindly retry a write. Exit 2: correct setup or input before running.
4. For recovery, preserve the journal and authoritative data; never delete pending records to force resubmission.
5. Restrict filesystem permissions and backup the state and report directories; use a unique state location per workflow/tenant. Local locking only supports one process on the same host.
6. Schedule only approved synthetic execution. Real schedules need an explicit approval gate, service account, alerting, retention and isolation.

## Mandatory before real production

- Authorized target, non-production sandbox, approved integration design and data classification.
- Managed identities/secrets, least privilege, authentication, access reviews and network egress policy.
- Durable central transaction queue/database with distributed lease, server idempotency, reconciliation, immutable audit and disaster recovery.
- Data retention, encryption, privacy review, change approvals and monitoring/incident response.
- Target-specific workflow, locators, identity validation and acceptance tests, including fault injection, security tests, browser/version coverage, load and soak tests.
- Sign-off from business owner, security, operations and QA. Dependency audit is not a complete security review.

Out of scope: native desktop, email, XLSX, real API integration, external scheduler/orchestrator, multi-host failover, AI self-healing, live enterprise credentials. CSV is supported, but no Excel runtime integration is claimed.
