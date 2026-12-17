#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p artifacts
mcs -sdk:4.7.2 -langversion:7.2 -optimize+ -out:artifacts/Benchmarks.exe \
  -r:System.Windows.Forms -r:System.Drawing -r:System.Runtime.Serialization \
  Tests/Benchmarks.cs CircuitLab/Core/*.cs CircuitLab/Rendering/*.cs
mono artifacts/Benchmarks.exe
