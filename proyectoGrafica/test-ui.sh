#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh
mcs -sdk:4.7.2 -langversion:7.2 -out:artifacts/UiTests.exe \
  -r:System.Windows.Forms -r:System.Drawing -r:artifacts/CircuitLab.exe Tests/UiTests.cs
mono artifacts/UiTests.exe
