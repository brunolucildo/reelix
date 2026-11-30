#!/usr/bin/env bash
# Post-deploy smoke test (spec 0028, R13). Usage: smoke-production.sh <base-url> <expected-version>
# Waits up to 5 minutes for the NEW version (X-Reelix-Version) to answer /health/ready with 200,
# then checks that authentication is wired: /api/v1/auth/me without a token must be 401.
set -euo pipefail

base="${1:?base url}"
version="${2:?expected version}"
base="${base%/}"

for attempt in $(seq 1 30); do
  headers="$(curl -sS -m 10 -o /dev/null -D - -w 'status=%{http_code}\n' "$base/health/ready" 2>/dev/null || true)"
  status="$(printf '%s' "$headers" | sed -n 's/^status=//p')"
  served="$(printf '%s' "$headers" | tr -d '\r' | sed -n 's/^[Xx]-[Rr]eelix-[Vv]ersion: //p')"
  if [ "$status" = "200" ] && [ "$served" = "$version" ]; then
    echo "ready: version $served (attempt $attempt)"
    me="$(curl -sS -m 10 -o /dev/null -w '%{http_code}' "$base/api/v1/auth/me")"
    if [ "$me" != "401" ]; then
      echo "expected 401 from /api/v1/auth/me without a token, got $me" >&2
      exit 1
    fi
    echo "auth wiring ok (401 without token)"
    exit 0
  fi
  echo "waiting (attempt $attempt): status=${status:-none} version=${served:-none}, want $version"
  sleep 10
done

echo "the new version did not become ready within 5 minutes" >&2
exit 1
