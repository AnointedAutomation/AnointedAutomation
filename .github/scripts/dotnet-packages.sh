#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-12-17 Jesus is King ✝️
# Prints every publishable .NET package, one per line, dependencies first: its csproj path relative to dotnet/, a tab, and its
# NuGet package id (PackageId, else the csproj file name, as MSBuild does; original case).
# Publishable = a csproj under dotnet/ that is not a test project, template content or an example, and does not set
# IsPackable to false. Order: a topological sort (tsort) of the references
# between packages, ProjectReference by path plus PackageReference to one of our own package ids (the template content
# references SSO and SSO.UI that way), so a package always comes after the packages it needs.
# nuget-publish.yml, version-increment.yml, dotnet/publish-packages.sh and check-package-lists.sh all use it: adding a package needs no list edit.
# Usage: .github/scripts/dotnet-packages.sh
set -euo pipefail

dotnet_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../dotnet" && pwd)"
cd "$dotnet_dir"

package_id() {
  local id
  id="$(sed -n '/<PackageId>/{s/.*<PackageId>\([^<]*\)<\/PackageId>.*/\1/p;q}' "$1")"
  if [ -z "$id" ]; then
    id="$(basename "$1" .csproj)"
  fi
  printf '%s\n' "$id"
}

packages=()
while IFS= read -r csproj; do
  case "$csproj" in
    *.Tests.csproj | */content/* | examples/*) continue ;;
  esac
  if grep -q '<IsPackable>[[:space:]]*false' "$csproj"; then
    continue
  fi
  packages+=("$csproj")
done < <(find . -name '*.csproj' -not -path '*/bin/*' -not -path '*/obj/*' | sed 's|^\./||' | LC_ALL=C sort)

if [ "${#packages[@]}" -eq 0 ]; then
  echo "::error::dotnet-packages.sh found no publishable csproj under $dotnet_dir" >&2
  exit 1
fi

declare -A by_id=()
declare -A by_path=()
for csproj in "${packages[@]}"; do
  by_id["$(package_id "$csproj")"]="$csproj"
  by_path["$csproj"]=1
done

{
  for csproj in "${packages[@]}"; do
    # Each package depends on itself, so a package with no references still appears in tsort's output.
    printf '%s %s\n' "$csproj" "$csproj"
    dir="$(dirname "$csproj")"
    # Every csproj in the package's folder counts (template content lives under it).
    while IFS= read -r ref; do
      ref="${ref//\\//}"
      target="$(realpath -m --relative-to="$dotnet_dir" "$(dirname "$ref")")"
      target="$target/$(basename "$ref")"
      if [ -n "${by_path[$target]:-}" ]; then
        printf '%s %s\n' "$target" "$csproj"
      fi
    done < <(find "$dir" -name '*.csproj' -not -path '*/bin/*' -not -path '*/obj/*' -print0 \
      | xargs -0 -I{} sh -c 'd=$(dirname "$1"); grep -o "<ProjectReference Include=\"[^\"]*\"" "$1" | sed "s|.*Include=\"\(.*\)\"|$d/\1|"' _ {})
    while IFS= read -r ref_id; do
      if [ -n "${by_id[$ref_id]:-}" ] && [ "${by_id[$ref_id]}" != "$csproj" ]; then
        printf '%s %s\n' "${by_id[$ref_id]}" "$csproj"
      fi
    done < <(find "$dir" -name '*.csproj' -not -path '*/bin/*' -not -path '*/obj/*' -print0 \
      | xargs -0 grep -ho '<PackageReference Include="AnointedAutomation\.[^"]*"' | sed 's/.*Include="\(.*\)"/\1/' | sort -u)
  done
} | tsort | while IFS= read -r csproj; do
  printf '%s\t%s\n' "$csproj" "$(package_id "$csproj")"
done
