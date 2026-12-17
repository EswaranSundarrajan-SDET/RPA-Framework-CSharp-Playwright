# RPA Framework — C# and Playwright

A reusable browser RPA starter, not a test-only framework. A local insurance demo registers synthetic claim records, verifies the result, and generates JSON and HTML reports. No real insurance system is contacted. Requires .NET 10 SDK, PowerShell, Chromium through Playwright and (for acceptance script) Bash, curl and Python 3.

## Layout

- `src/Rpa.Bot/Core`: configuration, input validation, read retry, durable intent journal, reporting.
- `src/Rpa.Bot/Pages`: browser adapter with label-based Playwright locators.
- `src/Rpa.Bot/Workflows`: transaction orchestration and reconciliation.
- `src/Rpa.Demo`: local synthetic claim portal with reference-based duplicate protection.
- `data`: synthetic claim input.
- `scripts`: acceptance checks, and `.github/workflows`: CI.

## Setup

From the root:

```sh
dotnet build src/Rpa.Bot
dotnet build src/Rpa.Demo
pwsh src/Rpa.Bot/bin/Debug/net10.0/playwright.ps1 install chromium
```

On Linux CI use `install --with-deps chromium`. Start the demo in another terminal:

```sh
dotnet run --no-build --project src/Rpa.Demo --no-launch-profile --urls http://127.0.0.1:5075/
```

Run the bot (dry run by default, explicit opt-in for writes):

```sh
dotnet run --no-build --project src/Rpa.Bot
dotnet run --no-build --project src/Rpa.Bot -- --execute
```

The second execution while the same portal is running should report `AlreadyRegistered`. To run the isolated acceptance suite, stop the manually started demo first, then `bash scripts/acceptance.sh`.

## Flow

Read JSON → validate all records → dry-run report or explicit execution → acquire state lock → launch browser → bounded parallel isolated contexts → read-only lookup → fill form → persist Pending → submit once → reconcile server result → persist Complete → report. Existing matching records are skipped; changed references and ambiguous writes are routed to manual review. Never blindly retry a business write. Playwright auto-waits for controls; bounded retry applies only to reads. Browser and contexts are disposed. The demo intentionally restricts all browser requests to its loopback origin.

## Settings

| Variable | Default | Purpose |
|---|---|---|
| RPA_BASE_URL | http://127.0.0.1:5075/ | Local demo origin only |
| RPA_WORKERS | 2 | 1–8 concurrent records |
| RPA_TIMEOUT_MS | 15000 | 1000–60000 ms |
| RPA_HEADLESS | true | Set false to observe the browser |
| RPA_INPUT | data/claims.json | Synthetic JSON file |
| RPA_STATE | state | Durable local intent directory |
| RPA_REPORTS | reports | Per-run reports |

Exit codes: 0 all accepted or dry run; 1 record requires review, failed or skipped; 2 fatal configuration/input/setup error. Logs contain synthetic references and result types, not credentials or raw exception content.

## Scope and limitations

This is a browser RPA starter. The demo server uses an in-memory store; restarting it clears claims while bot intent files remain. This intentionally triggers manual review instead of resubmission. For a fresh synthetic experiment use a new state directory. Never remove pending state to force a real transaction. Do not share a state folder across machines; the local exclusive lock is not a distributed lock. For real deployment replace the page/workflow adapter, enforce access authorization and secret management, add durable server-side idempotency, data protection, human review, audit storage, monitoring, and environment-specific acceptance tests. Native desktop automation, email, Excel, live APIs, external authentication, and production scheduling are not implemented. CI validates only synthetic data. Package versions are pinned; review dependency security before deployment. The provided code has not been compiled or run in the authoring environment.
