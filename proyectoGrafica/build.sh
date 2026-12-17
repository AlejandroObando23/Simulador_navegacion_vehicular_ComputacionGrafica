#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p artifacts
mcs -sdk:4.7.2 -langversion:7.2 -optimize+ -target:winexe -out:artifacts/CircuitLab.exe \
  -r:System.Windows.Forms -r:System.Drawing -r:System.Runtime.Serialization \
  CircuitLab/Program.cs CircuitLab/Core/*.cs CircuitLab/Rendering/*.cs CircuitLab/UI/*.cs
echo "Compilado: artifacts/CircuitLab.exe"
