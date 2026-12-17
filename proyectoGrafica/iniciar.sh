#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
if [ ! -f artifacts/CircuitLab.exe ]; then bash build.sh; fi
exec mono artifacts/CircuitLab.exe
