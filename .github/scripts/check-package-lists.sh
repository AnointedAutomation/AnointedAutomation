#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-12-14 Jesus is King ✝️
# Release-list guard. Fails, with one line per gap, when a publishable package is missing from a list that must name it:
#   .NET (every packable csproj under dotnet/; IsPackable=false projects, tests, template content and examples are skipped):
#     nuget-publish.yml, version-increment.yml, dotnet/publish-packages.sh (by csproj path),
#     dotnet/PUBLISHING.md, README.md, llms.txt, llms.md, llms.json, PROJECT_STRUCTURE_LIBRARIES.md (by package id)
#   npm (every non-private js/*/package.json): README.md, llms.txt, llms.md, llms.json (by package name); and
#     npm-publish.yml must still discover packages through the js/*/package.json glob
# The checklist is in dotnet/PUBLISHING.md ("Release checklist"). Usage: .github/scripts/check-package-lists.sh
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$root"

dotnet_path_lists=(
  .github/workflows/nuget-publish.yml
  .github/workflows/version-increment.yml
  dotnet/publish-packages.sh
)
# A name list entry is "file|regex that must precede the package name on the same line" so a passing mention
# in prose never counts as being listed.
dotnet_name_lists=(
  'dotnet/PUBLISHING.md|^- \['
  'README.md|^\| \['
  'llms.txt|^- \['
  'llms.md|^### '
  'llms.json|"id": "'
  'PROJECT_STRUCTURE_LIBRARIES.md|^#{2,4} (?:[0-9]+[a-z]?\. )?'
)
npm_name_lists=(
  'README.md|^\| \['
  'llms.txt|^- \['
  'llms.md|^### '
  'llms.json|"id": "'
)

gaps=()
checked=0

require_file() {
  if [ ! -f "$1" ]; then
    echo "::error::check-package-lists.sh: list file $1 does not exist"
    exit 1
  fi
}

# True when the list file has a line that starts with the list's entry prefix and then names the package, not glued
# to a longer name (Concepts is not Concepts.Gemini). $1 = file, $2 = entry prefix regex, $3 = package name.
names_package() {
  grep -qP "$2\\Q$3\\E(?![A-Za-z0-9_-]|\\.[A-Za-z0-9_])" "$1"
}

for f in "${dotnet_path_lists[@]}"; do
  require_file "$f"
done
for spec in "${dotnet_name_lists[@]}" "${npm_name_lists[@]}"; do
  require_file "${spec%%|*}"
done

while IFS= read -r csproj; do
  case "$csproj" in
    *.Tests.csproj | */content/* | dotnet/examples/*) continue ;;
  esac
  if grep -q '<IsPackable>[[:space:]]*false' "$csproj"; then
    continue
  fi
  id="$(sed -n '/<PackageId>/{s/.*<PackageId>\([^<]*\)<\/PackageId>.*/\1/p;q}' "$csproj")"
  if [ -z "$id" ]; then
    id="$(basename "$csproj" .csproj)"
  fi
  rel="${csproj#dotnet/}"
  checked=$((checked + 1))
  for list in "${dotnet_path_lists[@]}"; do
    if ! grep -qP "^\\s*\\Q[\"$rel\"]\\E=" "$list"; then
      gaps+=("$id is missing from $list (expected an entry for $rel)")
    fi
  done
  for spec in "${dotnet_name_lists[@]}"; do
    list="${spec%%|*}"
    if ! names_package "$list" "${spec#*|}" "$id"; then
      gaps+=("$id is missing from $list")
    fi
  done
done < <(find dotnet -name '*.csproj' -not -path '*/bin/*' -not -path '*/obj/*' | LC_ALL=C sort)

npm_checked=0
for manifest in js/*/package.json; do
  if grep -q '"private":[[:space:]]*true' "$manifest"; then
    continue
  fi
  name="$(sed -n '/^  "name":/{s/^  "name":[[:space:]]*"\([^"]*\)".*/\1/p;q}' "$manifest")"
  if [ -z "$name" ]; then
    echo "::error::check-package-lists.sh: $manifest has no top-level name"
    exit 1
  fi
  npm_checked=$((npm_checked + 1))
  for spec in "${npm_name_lists[@]}"; do
    list="${spec%%|*}"
    if ! names_package "$list" "${spec#*|}" "$name"; then
      gaps+=("$name is missing from $list")
    fi
  done
done

if ! grep -qF 'js/*/package.json' .github/workflows/npm-publish.yml; then
  gaps+=("npm-publish.yml no longer discovers packages through the js/*/package.json glob; every js package must still be published")
fi

if [ "$checked" -eq 0 ] || [ "$npm_checked" -eq 0 ]; then
  echo "::error::check-package-lists.sh found no packages (.NET: $checked, npm: $npm_checked); the discovery is broken"
  exit 1
fi

if [ "${#gaps[@]}" -gt 0 ]; then
  echo "Package lists are out of step: ${#gaps[@]} gap(s). Fix each one (checklist: dotnet/PUBLISHING.md, Release checklist)."
  for gap in "${gaps[@]}"; do
    echo "::error::$gap"
    echo "  - $gap"
  done
  exit 1
fi

echo "Package lists OK: $checked .NET package(s) and $npm_checked npm package(s) are in every list."
