#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-12-24 Jesus is King ✝️
# Tests check-nuget-dependencies.sh on temporary fixture nupkgs with a mocked curl, covering:
# a dependency satisfied by another package in the same push batch, a dependency already
# published on NuGet.org, a missing dependency that must block the release, and a range
# dependency that resolves (or not) against the published versions.
# Usage: .github/scripts/test-check-nuget-dependencies.sh
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

mkdir -p "$work/.github/scripts"
cp "$root/.github/scripts/check-nuget-dependencies.sh" "$work/.github/scripts/"
cp "$root/.github/scripts/extract-nuspec.js" "$work/.github/scripts/"

# Mock curl: decide by package id in the URL and whether it is the index.json endpoint.
cat > "$work/curl" <<'MOCK'
#!/usr/bin/env bash
url=""
for a in "$@"; do case "$a" in http*) url="$a";; esac; done
id=$(printf '%s' "$url" | sed -E 's#.*/v3-flatcontainer/([^/]+)/.*#\1#' | tr '[:upper:]' '[:lower:]')
if printf '%s' "$url" | grep -q 'index.json$'; then
  case "$id" in
    anointedautomation.published) echo '{"versions":["1.0.0"]}' ;;
    anointedautomation.newer) echo '{"versions":["1.0.1"]}' ;;
    anointedautomation.range) echo '{"versions":["0.5.0","1.2.0"]}' ;;
    anointedautomation.rangemissing) echo '{"versions":["1.0.0"]}' ;;
    anointedautomation.exclusivepass) echo '{"versions":["1.2.0"]}' ;;
    anointedautomation.exclusivefail) echo '{"versions":["1.0.0"]}' ;;
    anointedautomation.prebelow) echo '{"versions":["1.0.0-beta"]}' ;;
    anointedautomation.preabove) echo '{"versions":["1.0.1-beta"]}' ;;
    *) echo '{"versions":[]}' ;;
  esac
else
  case "$id" in
    anointedautomation.published) echo 200 ;;
    *) echo 404 ;;
  esac
fi
MOCK
chmod +x "$work/curl"
export PATH="$work:$PATH"

make_nupkg() {
  local path="$1" id="$2" version="$3" deps="$4"
  local nuspecfile="$work/nuspec_tmp"
  if [ -z "$deps" ]; then
    printf '<?xml version="1.0"?><package><metadata><id>%s</id><version>%s</version></metadata></package>' "$id" "$version" > "$nuspecfile"
  else
    printf '<?xml version="1.0"?><package><metadata><id>%s</id><version>%s</version><dependencies>%s</dependencies></metadata></package>' "$id" "$version" "$deps" > "$nuspecfile"
  fi
  perl -e '
    use IO::Compress::Zip qw(zip $ZipError);
    my ($out,$name,$file) = @ARGV;
    local $/; open(my $fh,"<",$file) or die $!; my $content=<$fh>; close $fh;
    zip \$content => $out, Name => $name or die "zip failed: $ZipError\n";
  ' "$path" "$id.nuspec" "$nuspecfile"
}

# dep in batch
mkdir -p "$work/batch"
make_nupkg "$work/batch/AnointedAutomation.B.1.0.0.nupkg" "AnointedAutomation.B" "1.0.0" ""
make_nupkg "$work/batch/AnointedAutomation.A.1.0.0.nupkg" "AnointedAutomation.A" "1.0.0" '<dependency id="AnointedAutomation.B" version="1.0.0" />'

# dep published
mkdir -p "$work/published"
make_nupkg "$work/published/AnointedAutomation.C.1.0.0.nupkg" "AnointedAutomation.C" "1.0.0" '<dependency id="AnointedAutomation.Published" version="1.0.0" />'

# dep missing
mkdir -p "$work/missing"
make_nupkg "$work/missing/AnointedAutomation.D.1.0.0.nupkg" "AnointedAutomation.D" "1.0.0" '<dependency id="AnointedAutomation.Missing" version="1.0.0" />'

# range dep satisfied
mkdir -p "$work/range"
make_nupkg "$work/range/AnointedAutomation.E.1.0.0.nupkg" "AnointedAutomation.E" "1.0.0" '<dependency id="AnointedAutomation.Range" version="[1.0.0,)" />'

# range dep missing
mkdir -p "$work/rangemissing"
make_nupkg "$work/rangemissing/AnointedAutomation.F.1.0.0.nupkg" "AnointedAutomation.F" "1.0.0" '<dependency id="AnointedAutomation.RangeMissing" version="[9.0.0,)" />'

# bare version resolves to a newer published version (a bare version is a minimum, not an exact match)
mkdir -p "$work/newer"
make_nupkg "$work/newer/AnointedAutomation.G.1.0.0.nupkg" "AnointedAutomation.G" "1.0.0" '<dependency id="AnointedAutomation.Newer" version="1.0.0" />'

# exclusive lower bound passes when a newer version is published
mkdir -p "$work/exclusivepass"
make_nupkg "$work/exclusivepass/AnointedAutomation.H.1.0.0.nupkg" "AnointedAutomation.H" "1.0.0" '<dependency id="AnointedAutomation.ExclusivePass" version="(1.0.0,)" />'

# exclusive lower bound fails when only the bound itself is published
mkdir -p "$work/exclusivefail"
make_nupkg "$work/exclusivefail/AnointedAutomation.I.1.0.0.nupkg" "AnointedAutomation.I" "1.0.0" '<dependency id="AnointedAutomation.ExclusiveFail" version="(1.0.0,)" />'

# bare version satisfied by a newer version in the same push batch
mkdir -p "$work/batchfloor"
make_nupkg "$work/batchfloor/AnointedAutomation.FloorB.1.0.1.nupkg" "AnointedAutomation.FloorB" "1.0.1" ""
make_nupkg "$work/batchfloor/AnointedAutomation.FloorA.2.0.0.nupkg" "AnointedAutomation.FloorA" "2.0.0" '<dependency id="AnointedAutomation.FloorB" version="1.0.0" />'

# prerelease of the bound is lower than the bound: 1.0.0-beta does not satisfy >= 1.0.0
mkdir -p "$work/prebelow"
make_nupkg "$work/prebelow/AnointedAutomation.J.1.0.0.nupkg" "AnointedAutomation.J" "1.0.0" '<dependency id="AnointedAutomation.PreBelow" version="1.0.0" />'

# prerelease of a newer version is above the bound: 1.0.1-beta satisfies >= 1.0.0
mkdir -p "$work/preabove"
make_nupkg "$work/preabove/AnointedAutomation.K.1.0.0.nupkg" "AnointedAutomation.K" "1.0.0" '<dependency id="AnointedAutomation.PreAbove" version="1.0.0" />'

# same rules in the push batch
mkdir -p "$work/batchprebelow"
make_nupkg "$work/batchprebelow/AnointedAutomation.PbB.1.0.0-beta.nupkg" "AnointedAutomation.PbB" "1.0.0-beta" ""
make_nupkg "$work/batchprebelow/AnointedAutomation.PbA.1.0.0.nupkg" "AnointedAutomation.PbA" "1.0.0" '<dependency id="AnointedAutomation.PbB" version="1.0.0" />'
mkdir -p "$work/batchpreabove"
make_nupkg "$work/batchpreabove/AnointedAutomation.PaB.1.0.1-beta.nupkg" "AnointedAutomation.PaB" "1.0.1-beta" ""
make_nupkg "$work/batchpreabove/AnointedAutomation.PaA.1.0.0.nupkg" "AnointedAutomation.PaA" "1.0.0" '<dependency id="AnointedAutomation.PaB" version="1.0.0" />'

# unreadable nupkg: the extractor's error text reaches the log
mkdir -p "$work/broken"
printf 'not a zip' > "$work/broken/AnointedAutomation.Broken.1.0.0.nupkg"

failures=0
expect() {
  local name="$1" want="$2" needle="$3" dir="$4"
  local out rc=0
  out="$("$work/.github/scripts/check-nuget-dependencies.sh" --dir "$dir" 2>&1)" || rc=$?
  if [ "$rc" -ne "$want" ] || { [ -n "$needle" ] && ! grep -qF -- "$needle" <<<"$out"; }; then
    echo "FAIL: $name (exit $rc, wanted $want, needle '$needle')"
    echo "$out" | sed 's/^/    /'
    failures=$((failures + 1))
  else
    echo "ok: $name"
  fi
}

expect "dep in batch passes" 0 "satisfied by same push batch" "$work/batch"
expect "dep published passes" 0 "published on NuGet.org" "$work/published"
expect "dep missing fails" 1 "not published on NuGet.org" "$work/missing"
expect "range dep passes" 0 "resolvable on NuGet.org" "$work/range"
expect "range dep missing fails" 1 "not resolvable on NuGet.org" "$work/rangemissing"
expect "bare version resolves to newer published" 0 "published on NuGet.org" "$work/newer"
expect "exclusive lower bound passes with newer version" 0 "resolvable on NuGet.org" "$work/exclusivepass"
expect "exclusive lower bound fails on the bound itself" 1 "not resolvable on NuGet.org" "$work/exclusivefail"
expect "bare version satisfied by newer in-batch version" 0 "satisfied by same push batch" "$work/batchfloor"
expect "prerelease of the bound does not satisfy it (NuGet)" 1 "not published on NuGet.org" "$work/prebelow"
expect "prerelease of a newer version satisfies the bound (NuGet)" 0 "published on NuGet.org" "$work/preabove"
expect "prerelease of the bound does not satisfy it (batch)" 1 "" "$work/batchprebelow"
expect "prerelease of a newer version satisfies the bound (batch)" 0 "satisfied by same push batch" "$work/batchpreabove"
expect "extractor error text is logged" 1 "could not read nuspec from $work/broken/AnointedAutomation.Broken.1.0.0.nupkg: " "$work/broken"

# selected subset: only the dependent, not its in-batch dependency -> must resolve via nuget (missing -> fail)
printf 'anointedautomation.a.1.0.0.nupkg\n' > "$work/selected.txt"
out="$("$work/.github/scripts/check-nuget-dependencies.sh" --dir "$work/batch" --selected "$work/selected.txt" 2>&1)" || rc=$?
rc=${rc:-0}
if [ "$rc" -ne 1 ] || ! grep -qF "not published on NuGet.org" <<<"$out"; then
  echo "FAIL: selected subset fails to detect missing dep (exit $rc)"
  echo "$out" | sed 's/^/    /'
  failures=$((failures + 1))
else
  echo "ok: selected subset detects missing dep"
fi

# Held back: our own IsPackable=false project is a missing dependency.
mkdir -p "$work/dotnet/AnointedAutomation.Secret"
printf '<Project><PropertyGroup><IsPackable>false</IsPackable></PropertyGroup></Project>' > "$work/dotnet/AnointedAutomation.Secret/AnointedAutomation.Secret.csproj"
mkdir -p "$work/held"
make_nupkg "$work/held/AnointedAutomation.V.1.0.1.nupkg" "AnointedAutomation.V" "1.0.1" '<dependency id="AnointedAutomation.Secret" version="1.0.0" />'
make_nupkg "$work/held/AnointedAutomation.W.1.0.0.nupkg" "AnointedAutomation.W" "1.0.0" '<dependency id="AnointedAutomation.V" version="1.0.1" />'
make_nupkg "$work/held/AnointedAutomation.L.3.0.5.nupkg" "AnointedAutomation.L" "3.0.5" ""
make_nupkg "$work/held/AnointedAutomation.D.1.0.0.nupkg" "AnointedAutomation.D" "1.0.0" '<dependency id="AnointedAutomation.Missing" version="1.0.0" />'

# expect_selected NAME WANT_RC NEEDLE SELECTED_IN WANT_SELECTED_AFTER
expect_selected() {
  local name="$1" want="$2" needle="$3" input="$4" after="$5"
  local out rc=0 got
  printf '%b' "$input" > "$work/sel.txt"
  out="$("$work/.github/scripts/check-nuget-dependencies.sh" --dir "$work/held" --selected "$work/sel.txt" 2>&1)" || rc=$?
  got="$(cat "$work/sel.txt")"
  if [ "$rc" -ne "$want" ] || { [ -n "$needle" ] && ! grep -qF -- "$needle" <<<"$out"; } || { [ "$want" = "0" ] && [ "$got" != "$(printf '%b' "$after")" ]; }; then
    echo "FAIL: $name (exit $rc, wanted $want, selected after: '$got')"
    echo "$out" | sed 's/^/    /'
    failures=$((failures + 1))
  else
    echo "ok: $name"
  fi
}

expect_selected "held back alone, the rest is kept" 0 "::warning::holding back AnointedAutomation.V.1.0.1.nupkg" \
  'anointedautomation.v.1.0.1.nupkg\nanointedautomation.l.3.0.5.nupkg\n' 'anointedautomation.l.3.0.5.nupkg'
expect_selected "held back with a dependent" 0 "::warning::holding back AnointedAutomation.W.1.0.0.nupkg" \
  'anointedautomation.v.1.0.1.nupkg\nanointedautomation.w.1.0.0.nupkg\nanointedautomation.l.3.0.5.nupkg\n' 'anointedautomation.l.3.0.5.nupkg'
expect_selected "everything held back leaves an empty list" 0 "holding back" \
  'anointedautomation.v.1.0.1.nupkg\n' ''
expect_selected "an unknown missing dependency still fails" 1 "not published on NuGet.org" \
  'anointedautomation.v.1.0.1.nupkg\nanointedautomation.d.1.0.0.nupkg\n' ''
expect_selected "an empty list passes" 0 "nothing to verify" '' ''

if [ "$failures" -ne 0 ]; then
  exit 1
fi
echo "All check-nuget-dependencies tests passed"
