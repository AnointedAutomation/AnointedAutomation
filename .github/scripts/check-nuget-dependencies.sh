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

# Filled by the NuGet lookups with the HTTP status or curl failure that explains a missing dependency.
LAST_CURL_DETAIL=""

# Returns 0 if any available version satisfies the lower bound $2 (empty/* => any).
# $3 = 1 means the bound is exclusive (a "(" in the nuspec range).
nuget_range_satisfied() {
  local id="$1" lower_bound="$2" exclusive="${3:-0}"
  local idl raw versions status rc err_file err
  idl="$(lower "$id")"
  err_file="$(mktemp)"
  # -w adds the HTTP status on its own line; keep the body and the status apart. A mock curl
  # that ignores -w returns only the body, so an absent status line is handled too.
  raw=$(curl -s --max-time 30 -w '\n%{http_code}' "https://api.nuget.org/v3-flatcontainer/$idl/index.json" 2>"$err_file")
  rc=$?
  err="$(cat "$err_file")"; rm -f "$err_file"
  if [ "$rc" -ne 0 ]; then
    LAST_CURL_DETAIL="curl exited with code $rc${err:+: $err}"
    return 1
  fi
  local last_line="${raw##*$'\n'}"
  if [[ "$last_line" =~ ^[0-9]{3}$ ]]; then
    status="$last_line"
    versions="${raw%$'\n'*}"
  else
    status=""
    versions="$raw"
  fi
  if [ -n "$status" ] && [ "$status" != "200" ]; then
    LAST_CURL_DETAIL="HTTP $status"
    return 1
  fi
  # Extract quoted version strings.
  local avail
  avail=$(printf '%s' "$versions" | grep -oE '"[0-9][^"]*"' | tr -d '"' || true)
  if [ -z "$avail" ]; then
    LAST_CURL_DETAIL="no published versions found${status:+ (HTTP $status)}"
    return 1
  fi
  if [ -z "$lower_bound" ] || [ "$lower_bound" = "*" ]; then
    return 0
  fi
  # Check if any available version satisfies the lower bound.
  local v
  for v in $avail; do
    local last
    last=$(printf '%s\n%s\n' "$lower_bound" "$v" | sort -V | tail -n 1)
    if [ "$exclusive" = "1" ]; then
      # Strictly greater than the lower bound.
      if [ "$last" = "$v" ] && [ "$(lower "$v")" != "$(lower "$lower_bound")" ]; then
        return 0
      fi
    else
      # Greater than or equal to the lower bound.
      if [ "$last" = "$v" ]; then
        return 0
      fi
    fi
  done
  LAST_CURL_DETAIL="no published version satisfies $lower_bound${status:+ (HTTP $status)}"
  return 1
}

# Sets DEP_LOWER (lower bound, empty for "any"), DEP_EXCLUSIVE (1 for a "(" bound) and DEP_BARE
# (1 for a bare version, which is a minimum and not an exact match).
parse_dep_version() {
  local v="$1"
  DEP_LOWER=""; DEP_EXCLUSIVE=0; DEP_BARE=0
  if [ -z "$v" ] || [ "$v" = "*" ]; then
    return 0
  fi
  if ! printf '%s' "$v" | grep -qE '[0-9]'; then
    return 0
  fi
  # A bare version means ">= this version", not an exact match.
  if [[ "$v" != *"("* && "$v" != *"["* && "$v" != *","* && "$v" != *")"* && "$v" != *"]"* ]]; then
    DEP_LOWER="$v"
    DEP_BARE=1
    return 0
  fi
  # Range: take the part before the first comma, then strip its bracket.
  local raw="${v%%,*}"
  raw="$(printf '%s' "$raw" | sed -E 's/^[[:space:]]+//; s/[[:space:]]+$//')"
  if [[ "$raw" == \(* ]]; then
    DEP_EXCLUSIVE=1
    raw="${raw#\(}"
  elif [[ "$raw" == \[* ]]; then
    raw="${raw#\[}"
  fi
  raw="$(printf '%s' "$raw" | sed -E 's/^[[:space:]]+//; s/[[:space:]]+$//')"
  DEP_LOWER="$raw"
}

# Build batch index: "id_lower|version_lower" for every package in this push.
declare -A BATCH_VERSIONS=()  # id_lower -> space-separated versions
for f in "${files[@]}"; do
  nuspec=$(node "$EXTRACTOR" "$f" 2>/dev/null || true)
  [ -z "$nuspec" ] && { echo "::error::could not read nuspec from $f" >&2; exit 1; }
  pid=$(printf '%s' "$nuspec" | grep -oP '<id>\K[^<]+' | head -n1)
  pver=$(printf '%s' "$nuspec" | grep -oP '<version>\K[^<]+' | head -n1)
  [ -z "$pid" ] && { echo "::error::no package id in nuspec of $f" >&2; exit 1; }
  [ -z "$pver" ] && { echo "::error::no package version in nuspec of $f" >&2; exit 1; }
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
    dep_idl="$(lower "$dep_id")"
    parse_dep_version "$dep_ver"
    # Determine if satisfied by the same push batch. A bare or ranged version is a lower bound:
    # any version in the batch at or above it satisfies the dependency.
    batch_ok=0
    if [ -n "${BATCH_VERSIONS[$dep_idl]:-}" ]; then
      for bv in ${BATCH_VERSIONS[$dep_idl]}; do
        if [ -z "$DEP_LOWER" ]; then
          batch_ok=1; break
        fi
        last=$(printf '%s\n%s\n' "$DEP_LOWER" "$bv" | sort -V | tail -n 1)
        if [ "$DEP_EXCLUSIVE" = "1" ]; then
          if [ "$last" = "$bv" ] && [ "$(lower "$bv")" != "$(lower "$DEP_LOWER")" ]; then batch_ok=1; break; fi
        else
          if [ "$last" = "$bv" ]; then batch_ok=1; break; fi
        fi
      done
    fi
    if [ "$batch_ok" = "1" ]; then
      echo "  $pkg_id -> $dep_id $dep_ver : satisfied by same push batch"
      continue
    fi
    # Resolve against nuget.org. A bare version is a lower bound, so bare and range versions
    # both go through nuget_range_satisfied; only a floating/unknown version has no bound.
    if nuget_range_satisfied "$dep_id" "$DEP_LOWER" "$DEP_EXCLUSIVE"; then
      if [ "$DEP_BARE" = "1" ]; then
        echo "  $pkg_id -> $dep_id $dep_ver : published on NuGet.org"
      else
        echo "  $pkg_id -> $dep_id ${dep_ver:-*} : resolvable on NuGet.org"
      fi
    else
      if [ "$DEP_BARE" = "1" ]; then
        echo "::error::${pkg_id} depends on ${dep_id} ${dep_ver}, which is not published on NuGet.org (${LAST_CURL_DETAIL})" >&2
      else
        echo "::error::${pkg_id} depends on ${dep_id} ${dep_ver:-*}, which is not resolvable on NuGet.org (${LAST_CURL_DETAIL})" >&2
      fi
      fail=1
    fi
  done <<< "$deps"
done

if [ "$fail" -ne 0 ]; then
  echo "::error::release blocked: one or more AnointedAutomation.* dependencies are not published on NuGet.org" >&2
  exit 1
fi
echo "All AnointedAutomation.* dependencies resolve on NuGet.org or in this push batch."
