#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
output="$(mktemp -d)"
trap 'rm -rf "$output"' EXIT

dotnet run --project "$root/examples/etl-recipes/EtlRecipesExample.csproj" --configuration Release -- "$root/fixtures/etl-recipes" "$output"
