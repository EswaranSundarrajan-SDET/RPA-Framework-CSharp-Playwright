# RPA Framework — C# and Playwright

Production-oriented local browser RPA reference framework. The example registers synthetic insurance claims, verifies results and produces audit-friendly reports. Real business deployment is not enabled; review [production gates and runbook](docs/PRODUCTION-READINESS.md).

## Structure

- src/Rpa.Framework — reusable execution, retry, browser isolation, atomic storage
- src/Rpa.Bot — configuration, domain models, input adapters, journal, reporting, pages, workflows
- src/Rpa.Demo — persistent synthetic claims portal
- tests/Rpa.Checks — executable framework checks
- data — JSON and CSV sample inputs
- scripts/acceptance.sh — end-to-end acceptance
- .github/workflows/acceptance.yml — compilation, checks, dependency audit, browser execution and artifacts

## Setup

Requires .NET 10, PowerShell, Playwright Chromium. CI acceptance also requires Bash, curl and Python 3.

```sh
dotnet build src/Rpa.Bot
dotnet build src/Rpa.Demo
dotnet build tests/Rpa.Checks
dotnet run --no-build --project tests/Rpa.Checks
pwsh src/Rpa.Bot/bin/Debug/net10.0/playwright.ps1 install chromium
```

Run from the repository root. In another terminal start the synthetic portal:

```sh
dotnet run --no-build --project src/Rpa.Demo --no-launch-profile --urls http://127.0.0.1:5075/
```

Dry run (default) and explicit execute:

```sh
dotnet run --no-build --project src/Rpa.Bot
dotnet run --no-build --project src/Rpa.Bot -- --execute
```

Repeat while preserving state and portal data to verify AlreadyRegistered. To run isolated acceptance checks stop your manually started demo first:

```sh
bash scripts/acceptance.sh
```

## Execution flow

Validate input → dry-run or explicit execute → exclusive local state lock → bounded parallel contexts → authoritative lookup → prepare form → persist Pending intent → submit once → verify server record → persist Complete → per-run reports. Conflicting references, missing previously submitted records or corrupt journal require human review.

## Settings

| Variable | Default | Purpose |
|---|---|---|
| RPA_BASE_URL | http://127.0.0.1:5075/ | Local demo origin only |
| RPA_WORKERS | 2 | 1–8 workers |
| RPA_TIMEOUT_MS | 15000 | 1000–60000 ms |
| RPA_HEADLESS | true | false shows browser |
| RPA_INPUT | data/claims.json | JSON or CSV, max 1000 records and 4 MiB |
| RPA_STATE | state | Bot intent directory |
| RPA_REPORTS | reports | Per-run report directory |
| RPA_DEMO_STORE | demo-state | Portal durable local store |

Exit code 0 = successful or dry run; 1 = one or more records need attention; 2 = invalid input/configuration or fatal setup failure. Reports include individual statuses and aggregate counts. The public repo contains synthetic data only. Never commit real claims or credentials.

## Deployment scope

The demo permits only synthetic references and loopback interaction. It intentionally uses local single-host persistence, not a distributed production queue. Live API, desktop, email, Excel XLSX, cloud identity, business scheduler and actual enterprise application integration are out of scope. See the [production readiness gate](docs/PRODUCTION-READINESS.md). CI evidence validates the synthetic implementation only.
