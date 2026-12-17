#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
export RPA_BASE_URL=http://127.0.0.1:5075/
root=$(mktemp -d)
export RPA_STATE="$root/bot"
export RPA_DEMO_STORE="$root/portal"
export RPA_REPORTS="$PWD/reports/acceptance"
export RPA_INPUT="$PWD/data/claims.json"
export RPA_WORKERS=3
mkdir -p "$RPA_REPORTS" "$RPA_STATE"
pid=
stop_portal() { if [[ -n "$pid" ]]; then kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; pid=; fi; }
trap 'stop_portal; rm -rf "$root"' EXIT
start_portal() {
  if curl -fsS "$RPA_BASE_URL"health >/dev/null 2>&1; then echo "Port already occupied"; exit 1; fi
  dotnet src/Rpa.Demo/bin/Debug/net10.0/Rpa.Demo.dll --urls "$RPA_BASE_URL" >> "$RPA_REPORTS/portal.log" 2>&1 &
  pid=$!
  for i in $(seq 1 60); do curl -fsS "$RPA_BASE_URL"health >/dev/null 2>&1 && break; kill -0 "$pid"; sleep 1; done
  curl -fsS "$RPA_BASE_URL"health >/dev/null
}
run_bot() { dotnet src/Rpa.Bot/bin/Debug/net10.0/Rpa.Bot.dll "$@"; }
expect_code() { local expected=$1; shift; local code=0; "$@" || code=$?; [[ $code == "$expected" ]]; }
start_portal
run_bot | tee "$RPA_REPORTS/dry.log"
[[ $(curl -s -o /dev/null -w '%{http_code}' "$RPA_BASE_URL"claims/DEMO-001) == 404 ]]
run_bot --execute | tee "$RPA_REPORTS/first.log"
[[ $(grep -c '"Status":"Registered"' "$RPA_REPORTS/first.log") == 3 ]]
# Persistence across portal restart; repeat using CSV.
stop_portal
start_portal
export RPA_INPUT="$PWD/data/claims.csv"
run_bot --execute | tee "$RPA_REPORTS/repeat.log"
[[ $(grep -c '"Status":"AlreadyRegistered"' "$RPA_REPORTS/repeat.log") == 3 ]]
[[ $(find "$RPA_DEMO_STORE" -name 'DEMO-*.json' | wc -l) == 3 ]]
# Different input for same reference requires review.
printf '[{"reference":"DEMO-001","policy":"DEMO-POLICY","amount":999}]' > "$root/changed.json"
export RPA_INPUT="$root/changed.json"
expect_code 1 run_bot --execute > "$RPA_REPORTS/conflict.log"
grep -q '"Status":"Review"' "$RPA_REPORTS/conflict.log"
# Simulate lost portal data after completed intent: do not resubmit.
rm "$RPA_DEMO_STORE/DEMO-001.json"
export RPA_INPUT="$PWD/data/claims.json"
expect_code 1 run_bot --execute > "$RPA_REPORTS/missing.log"
grep -q '"Status":"Review"' "$RPA_REPORTS/missing.log"
[[ $(curl -s -o /dev/null -w '%{http_code}' "$RPA_BASE_URL"claims/DEMO-001) == 404 ]]
# Corrupt local journal: fail closed.
printf '{}' > "$RPA_STATE/DEMO-001.json"
expect_code 1 run_bot --execute > "$RPA_REPORTS/corrupt.log"
grep -q '"Status":"Review"' "$RPA_REPORTS/corrupt.log"
[[ $(curl -s -o /dev/null -w '%{http_code}' "$RPA_BASE_URL"claims/DEMO-001) == 404 ]]
printf '[{"reference":"REAL-001","policy":"DEMO-POLICY","amount":12}]' > "$root/invalid.json"
export RPA_INPUT="$root/invalid.json"
expect_code 2 run_bot
python3 - "$RPA_REPORTS" <<'PY'
import json, pathlib,sys
p=pathlib.Path(sys.argv[1])
reports=list(p.glob('*/report.json'))
assert len(reports)>=6
for report in reports:
    records=json.loads(report.read_text())
    summary=json.loads((report.parent/'summary.json').read_text())
    assert len(records)==summary['Total']==sum(summary['Counts'].values())
    assert (report.parent/'report.html').is_file()
PY
echo 'Acceptance checks passed'
