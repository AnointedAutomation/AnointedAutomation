#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2025. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-11-30 Jesus is King ✝️
# Discovers every test project under dotnet/ and runs the ones for the given runner kind.
#   portable   : projects with at least one non-.NET-Framework target (run on Linux)
#   framework  : projects that target only .NET Framework (net4x), which need Windows
# Discovery is by target framework, so new test projects are picked up with no edit here.
# Usage: run-dotnet-tests.sh <portable|framework> [extra dotnet test args...]
set -euo pipefail

kind="${1:?usage: run-dotnet-tests.sh <portable|framework> [dotnet test args]}"
shift
case "$kind" in portable | framework) ;; *) echo "::error::unknown kind '$kind'"; exit 2 ;; esac

ran=0
while IFS= read -r project; do
  frameworks="$(dotnet msbuild "$project" -nologo -getProperty:TargetFrameworks | tr -d '[:space:]')"
  if [ -z "$frameworks" ]; then
    frameworks="$(dotnet msbuild "$project" -nologo -getProperty:TargetFramework | tr -d '[:space:]')"
  fi
  if [ -z "$frameworks" ]; then
    echo "::error::$project has no TargetFramework(s)"
    exit 1
  fi
  framework_only=true
  IFS=';' read -ra list <<< "$frameworks"
  for tfm in "${list[@]}"; do
    if ! [[ "$tfm" =~ ^net4[0-9]+$ ]]; then framework_only=false; fi
  done
  if { [ "$kind" = "framework" ] && [ "$framework_only" = true ]; } || { [ "$kind" = "portable" ] && [ "$framework_only" = false ]; }; then
    echo "::group::dotnet test $project ($frameworks)"
    dotnet test "$project" --configuration Release "$@"
    echo "::endgroup::"
    ran=$((ran + 1))
  fi
done < <(find . -name '*Tests.csproj' -not -path '*/obj/*' -not -path '*/bin/*' | sort)

if [ "$ran" -eq 0 ]; then
  echo "::error::no $kind test projects found"
  exit 1
fi
echo "Ran $ran $kind test project(s)"
