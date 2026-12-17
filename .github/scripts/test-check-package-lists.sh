#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-12-14 Jesus is King ✝️
# Tests check-package-lists.sh on a temporary copy of the repository lists: it passes on the real lists, fails when a
# list entry is removed, and does not let Concepts.Gemini stand in for Concepts.
# Usage: .github/scripts/test-check-package-lists.sh
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

cd "$root"
{
  git ls-files -- '*.csproj' 'js/*/package.json'
  printf '%s\n' .github/scripts/check-package-lists.sh .github/scripts/dotnet-packages.sh .github/workflows/nuget-publish.yml \
    .github/workflows/version-increment.yml .github/workflows/npm-publish.yml dotnet/publish-packages.sh \
    dotnet/PUBLISHING.md README.md llms.txt llms.md llms.json PROJECT_STRUCTURE_LIBRARIES.md
} | tar -cf - -T - | tar -xf - -C "$work"

failures=0
expect() {
  local name="$1" want="$2" needle="$3" out rc=0
  out="$("$work/.github/scripts/check-package-lists.sh" 2>&1)" || rc=$?
  if [ "$rc" -ne "$want" ] || { [ -n "$needle" ] && ! grep -qF -- "$needle" <<<"$out"; }; then
    echo "FAIL: $name (exit $rc, wanted $want, needle '$needle')"
    echo "$out" | sed 's/^/    /'
    failures=$((failures + 1))
  else
    echo "ok: $name"
  fi
}

expect "real lists pass" 0 "Package lists OK"

cp "$work/llms.json" "$work/llms.json.orig"
sed -i 's/"id": "AnointedAutomation.Imaging"/"id": "x"/' "$work/llms.json"
expect "removed llms.json entry fails" 1 "AnointedAutomation.Imaging is missing from llms.json"
mv "$work/llms.json.orig" "$work/llms.json"

sed -i '/^- \[AnointedAutomation.Concepts\](/d' "$work/llms.txt"
expect "Concepts.Gemini does not stand in for Concepts" 1 "AnointedAutomation.Concepts is missing from llms.txt"

# dotnet-packages.sh on a small fake dotnet/ tree: skips tests, IsPackable=false, template content and examples, and
# orders every package after the ones it references (ProjectReference, or PackageReference to one of our own ids).
fake="$work/fake"
mkdir -p "$fake/.github/scripts" "$fake/dotnet/A" "$fake/dotnet/B" "$fake/dotnet/C" "$fake/dotnet/A.Tests" "$fake/dotnet/Off" \
  "$fake/dotnet/examples/Ex" "$fake/dotnet/T/content/App"
cp "$root/.github/scripts/dotnet-packages.sh" "$fake/.github/scripts/"
printf '<Project><ItemGroup><ProjectReference Include="..\\B\\B.csproj" /></ItemGroup></Project>\n' > "$fake/dotnet/A/A.csproj"
printf '<Project><ItemGroup><ProjectReference Include="..\\C\\C.csproj" /></ItemGroup></Project>\n' > "$fake/dotnet/B/B.csproj"
printf '<Project><PropertyGroup><PackageId>Cee</PackageId></PropertyGroup></Project>\n' > "$fake/dotnet/C/C.csproj"
printf '<Project></Project>\n' > "$fake/dotnet/A.Tests/A.Tests.csproj"
printf '<Project><PropertyGroup><IsPackable>false</IsPackable></PropertyGroup></Project>\n' > "$fake/dotnet/Off/Off.csproj"
printf '<Project></Project>\n' > "$fake/dotnet/examples/Ex/Ex.csproj"
printf '<Project></Project>\n' > "$fake/dotnet/T/T.csproj"
printf '<Project><ItemGroup><PackageReference Include="AnointedAutomation.A" Version="*" /></ItemGroup></Project>\n' > "$fake/dotnet/T/content/App/App.csproj"
mv "$fake/dotnet/A/A.csproj" "$fake/dotnet/A/AnointedAutomation.A.csproj"
sed -i 's|<Project>|<Project><PropertyGroup><PackageId>AnointedAutomation.A</PackageId></PropertyGroup>|' "$fake/dotnet/A/AnointedAutomation.A.csproj"
got="$("$fake/.github/scripts/dotnet-packages.sh" | tr '\t\n' ': ')"
want="C/C.csproj:Cee B/B.csproj:B A/AnointedAutomation.A.csproj:AnointedAutomation.A T/T.csproj:T "
if [ "$got" = "$want" ]; then
  echo "ok: dotnet-packages.sh skips non-packages, orders dependencies first and names each id"
else
  echo "FAIL: dotnet-packages.sh printed '$got', wanted '$want'"
  failures=$((failures + 1))
fi

if [ "$failures" -ne 0 ]; then
  exit 1
fi
