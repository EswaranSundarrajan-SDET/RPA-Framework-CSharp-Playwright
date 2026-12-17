#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
export RPA_BASE_URL=http://127.0.0.1:5075/
export RPA_STATE="$(mktemp -d)"
export RPA_REPORTS="$PWD/reports/acceptance"
export RPA_INPUT="$PWD/data/claims.json"
mkdir -p "$RPA_REPORTS"
portal_log=$(mktemp)
dotnet run --no-build --project src/Rpa.Demo --no-launch-profile --urls "$RPA_BASE_URL" > "$portal_log" 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; rm -rf "$RPA_STATE" "$portal_log"' EXIT
for i in $(seq 1 60); do curl -fsS "$RPA_BASE_URL"health >/dev/null 2>&1 && break; sleep 1; done
curl -fsS "$RPA_BASE_URL"health >/dev/null
run_bot() { dotnet run --no-build --project src/Rpa.Bot -- "$@"; }
run_bot | tee "$RPA_REPORTS/dry.log"
# Dry run must not create a transaction.
[[ $(curl -s -o /dev/null -w '%{http_code}' "$RPA_BASE_URL"claims/DEMO-001) == 404 ]]
run_bot --execute | tee "$RPA_REPORTS/first.log"
[[ $(grep -c '"Status":"Registered"' "$RPA_REPORTS/first.log") == 3 ]]
run_bot --execute | tee "$RPA_REPORTS/repeat.log"
[[ $(grep -c '"Status":"AlreadyRegistered"' "$RPA_REPORTS/repeat.log") == 3 ]]
# Changed input must be flagged for review rather than registered again.
python3 - "$RPA_STATE/changed.json" <<'PY'
import json,sys
with open(sys.argv[1], 'w') as f: json.dump([{'reference':'DEMO-001','policy':'DEMO-POLICY','amount':999}],f)
PY
export RPA_INPUT="$RPA_STATE/changed.json"
set +e
run_bot --execute | tee "$RPA_REPORTS/conflict.log"
code=${PIPESTATUS[0]}
set -e
[[ $code == 1 ]]
grep -q '"Status":"Review"' "$RPA_REPORTS/conflict.log"
# Reject non-demo records with exit code 2.
printf '[{"reference":"REAL-001","policy":"DEMO-POLICY","amount":12}]' > "$RPA_STATE/invalid.json"
export RPA_INPUT="$RPA_STATE/invalid.json"
set +e
run_bot
code=$?
set -e
[[ $code == 2 ]]
echo 'Acceptance checks passed'
