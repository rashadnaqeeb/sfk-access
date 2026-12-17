#!/bin/sh
# Build the module, deploy it to the rig and hot-reload it. Stops at the first failure.
set -e
cd "$(dirname "$0")/../.."
out=$(dotnet build module/SFKAccess.Module.csproj -nologo -v q 2>&1) || { echo "$out" | grep -E "error" | sort -u; exit 1; }
tools/rig/deploy.sh "${1:-$HOME/sfk-rig}" --module-only >/dev/null
curl -s -X POST localhost:8775/reload; echo
