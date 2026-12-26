#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
# Release guard: before pushing any package, resolve every AnointedAutomation.* dependency declared in its nuspec
# against nuget.org (or against a package in the same push batch) and fail the release if one is missing.
# Usage:
#   .github/scripts/check-nuget-dependencies.sh [--dir DIR] [--selected FILE] [nupkg ...]
#   --dir DIR       directory containing .nupkg files (default: ./nupkgs)
#   --selected FILE file with one lowercase nupkg filename per line; only those packages are checked
#   nupkg ...       explicit .nupkg paths (overrides --dir/--selected)
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
EXTRACTOR="$SCRIPT_DIR/extract-nuspec.js"

dir="./nupkgs"
selected=""
explicit=()
while [ $# -gt 0 ]; do
  case "$1" in
    --dir) dir="$2"; shift 2 ;;
    --selected) selected="$2"; shift 2 ;;
    *) explicit+=("$1"); shift ;;
  esac
done

# Collect the nupkg files to check.
files=()
if [ ${#explicit[@]} -gt 0 ]; then
  files=("${explicit[@]}")
else
  if [ ! -d "$dir" ]; then
    echo "::error::nupkg directory not found: $dir" >&2
    exit 1
  fi
  if [ -n "$selected" ]; then
    # Match selected (lowercase) names case-insensitively against files in dir.
    while IFS= read -r name; do
      [ -z "$name" ] && continue
      found=""
      for f in "$dir"/*.nupkg; do
        [ -f "$f" ] || continue
        base="$(basename "$f" | tr '[:upper:]' '[:lower:]')"
        if [ "$base" = "$name" ]; then found="$f"; break; fi
      done
      if [ -z "$found" ]; then
        echo "::error::selected package $name was not packed" >&2
        exit 1
      fi
      files+=("$found")
    done < "$selected"
  else
    while IFS= read -r f; do files+=("$f"); done < <(find "$dir" -maxdepth 1 -type f -name '*.nupkg' | sort)
  fi
fi

if [ ${#files[@]} -eq 0 ]; then
  echo "No packages to check - nothing to verify"
  exit 0
fi

# Helpers for version handling.
lower() { printf '%s' "$1" | tr '[:upper:]' '[:lower:]'; }

# Returns 0 if version $2 is available for package id $1 on nuget.org.
nuget_version_exists() {
  local id="$1" version="$2"
  local idl verl status
  idl="$(lower "$id")"; verl="$(lower "$version")"
  status=$(curl -s --max-time 30 -o /dev/null -w '%{http_code}' "https://api.nuget.org/v3-flatcontainer/$idl/$verl/$idl.$verl.nupkg" 2>/dev/null || true)
  [ "$status" = "200" ]
}

# Returns 0 if any available version satisfies the range whose lower bound is $2 (empty/* => any).
nuget_range_satisfied() {
  local id="$1" lower_bound="$2"
  local idl versions
  idl="$(lower "$id")"
  versions=$(curl -s --max-time 30 "https://api.nuget.org/v3-flatcontainer/$idl/index.json" 2>/dev/null || true)
  # Extract quoted version strings.
  local avail
  avail=$(printf '%s' "$versions" | grep -oE '"[0-9][^"]*"' | tr -d '"' || true)
  if [ -z "$avail" ]; then
    return 1
  fi
  if [ -z "$lower_bound" ] || [ "$lower_bound" = "*" ]; then
    return 0
  fi
  # Check if any available version >= lower_bound.
  local v
  for v in $avail; do
    # v >= lower_bound if sort -V puts lower_bound before v (or equal).
    local last
    last=$(printf '%s\n%s\n' "$lower_bound" "$v" | sort -V | tail -n 1)
    if [ "$last" = "$v" ]; then
      return 0
    fi
  done
  return 1
}

# Build batch index: "id_lower|version_lower" for every package in this push.
declare -A BATCH=()
declare -A BATCH_VERSIONS=()  # id_lower -> space-separated versions
for f in "${files[@]}"; do
  nuspec=$(node "$EXTRACTOR" "$f" 2>/dev/null || true)
  [ -z "$nuspec" ] && { echo "::error::could not read nuspec from $f" >&2; exit 1; }
  pid=$(printf '%s' "$nuspec" | grep -oP '<id>\K[^<]+' | head -n1)
  pver=$(printf '%s' "$nuspec" | grep -oP '<version>\K[^<]+' | head -n1)
  [ -z "$pid" ] && { echo "::error::no package id in nuspec of $f" >&2; exit 1; }
  [ -z "$pver" ] && { echo "::error::no package version in nuspec of $f" >&2; exit 1; }
  BATCH["$(lower "$pid")|$(lower "$pver")"]=1
  BATCH_VERSIONS["$(lower "$pid")"]="${BATCH_VERSIONS["$(lower "$pid")"]:-} $pver"
done

# Check dependencies.
fail=0
for f in "${files[@]}"; do
  nuspec=$(node "$EXTRACTOR" "$f" 2>/dev/null || true)
  pkg_id=$(printf '%s' "$nuspec" | grep -oP '<id>\K[^<]+' | head -n1)
  # Extract dependency id/version pairs from any <dependency .../> element.
  # Handles both attribute orders.
  deps=$(printf '%s' "$nuspec" | grep -oP '<dependency\b[^>]*/>' || true)
  while IFS= read -r dep; do
    [ -z "$dep" ] && continue
    dep_id=$(printf '%s' "$dep" | grep -oP 'id="\K[^"]+' | head -n1)
    dep_ver=$(printf '%s' "$dep" | grep -oP 'version="\K[^"]*' | head -n1)
    case "$dep_id" in
      AnointedAutomation.*|anointedautomation.*) ;;
      *) continue ;;
    esac
    # Normalize case for the id check (case-insensitive prefix).
    if ! printf '%s' "$dep_id" | grep -qi '^anointedautomation\.'; then
      continue
    fi
    dep_idl="$(lower "$dep_id")"
    # Determine if satisfied by the same push batch.
    batch_ok=0
    if [ -n "${BATCH_VERSIONS[$dep_idl]:-}" ]; then
      for bv in ${BATCH_VERSIONS[$dep_idl]}; do
        # exact or range check
        if printf '%s' "$dep_ver" | grep -qE '^[0-9]'; then
          # exact-ish: if dep_ver has no range markers, require equality
          if [[ "$dep_ver" != *"["* && "$dep_ver" != *"("* && "$dep_ver" != *","* ]]; then
            if [ "$(lower "$bv")" = "$(lower "$dep_ver")" ]; then batch_ok=1; break; fi
          else
            # range: check bv satisfies
            lb=$(printf '%s' "$dep_ver" | sed -E 's/[\[\(\]]//g; s/,.*//; s/^[[:space:]]+//; s/[[:space:]]+$//')
            last=$(printf '%s\n%s\n' "$lb" "$bv" | sort -V | tail -n 1)
            if [ "$last" = "$bv" ]; then batch_ok=1; break; fi
          fi
        else
          batch_ok=1; break
        fi
      done
    fi
    if [ "$batch_ok" = "1" ]; then
      echo "  $pkg_id -> $dep_id $dep_ver : satisfied by same push batch"
      continue
    fi
    # Resolve against nuget.org.
    if printf '%s' "$dep_ver" | grep -qE '^[0-9]'; then
      if [[ "$dep_ver" != *"["* && "$dep_ver" != *"("* && "$dep_ver" != *","* ]]; then
        if nuget_version_exists "$dep_id" "$dep_ver"; then
          echo "  $pkg_id -> $dep_id $dep_ver : published on NuGet.org"
        else
          echo "::error::${pkg_id} depends on ${dep_id} ${dep_ver}, which is not published on NuGet.org" >&2
          fail=1
        fi
      else
        lb=$(printf '%s' "$dep_ver" | sed -E 's/[\[\(\]]//g; s/,.*//; s/^[[:space:]]+//; s/[[:space:]]+$//')
        if nuget_range_satisfied "$dep_id" "$lb"; then
          echo "  $pkg_id -> $dep_id $dep_ver : resolvable on NuGet.org"
        else
          echo "::error::${pkg_id} depends on ${dep_id} ${dep_ver}, which is not resolvable on NuGet.org" >&2
          fail=1
        fi
      fi
    else
      # floating or unknown version
      if nuget_range_satisfied "$dep_id" ""; then
        echo "  $pkg_id -> $dep_id ${dep_ver:-*} : resolvable on NuGet.org"
      else
        echo "::error::${pkg_id} depends on ${dep_id} ${dep_ver:-*}, which is not published on NuGet.org" >&2
        fail=1
      fi
    fi
  done <<< "$deps"
done

if [ "$fail" -ne 0 ]; then
  echo "::error::release blocked: one or more AnointedAutomation.* dependencies are not published on NuGet.org" >&2
  exit 1
fi
echo "All AnointedAutomation.* dependencies resolve on NuGet.org or in this push batch."
EOF
chmod +x /work/cloud-kilo-2/AnointedAutomation/.github/scripts/check-nuget-dependencies.sh
echo created