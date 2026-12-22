#!/usr/bin/env bash
# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
# Exercise the actual publish step against temporary manifests and a fake npm.
set -euo pipefail
workflow="$(dirname "$0")/../workflows/npm-publish.yml"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
awk '/^      - name: Test, then publish changed packages/ {step=1; next}
     step && /^        run: \|/ {body=1; next}
     body && /^      - / {exit}
     body {sub(/^          /,""); print}' "$workflow" > "$work/run.sh"
cd "$work"
export RUNNER_TEMP="$work" GITHUB_STEP_SUMMARY="$work/summary" PATH="$work:$PATH"
cat > npm <<'MOCK'
#!/usr/bin/env bash
set -eu
case "$1" in
  view)
    echo "view $2" >> "$RUNNER_TEMP/calls"
    case "$2" in
      current@*) echo 1.0.0 ;;
      fallback@*) echo E503 >&2; exit 1 ;;
      *) echo E404 >&2; exit 1 ;;
    esac ;;
  test|publish)
    echo "$1 ${PWD##*/}" >> "$RUNNER_TEMP/calls"
    if [[ "$1" == test && "${PWD##*/}" == badtest ]]; then exit 2; fi
    if [[ "$1" == publish && "${PWD##*/}" == badpublish ]]; then exit 3; fi ;;
  *) exit 4 ;;
esac
MOCK
chmod +x npm
for name in badpublish badtest current fallback last private; do
  mkdir -p "js/$name"
  printf '{"name":"%s","version":"1.0.0"}\n' "$name" > "js/$name/package.json"
done
echo '{"private":true}' > js/private/package.json
mkdir js/broken
echo '{' > js/broken/package.json
if bash run.sh >log 2>&1; then echo "Expected failed release"; exit 1; fi
grep -qx 'publish last' calls
grep -qx 'publish fallback' calls
if grep -Eq '^publish (badtest|current|private|broken)|^test current|^view private' calls; then exit 1; fi
for failure in 'badpublish@1.0.0 (publish)' 'badtest@1.0.0 (test)' 'js/broken/package.json (manifest)'; do
  grep -Fq "$failure" summary
  grep -Fq "$failure" log
done
grep -Fq 'last@1.0.0' summary
mkdir excluded
mv js/{badpublish,badtest,broken} excluded/
bash run.sh >log 2>&1
grep -Fq 'last@1.0.0' log
mv js/{fallback,last} excluded/
bash run.sh >log 2>&1
grep -Fq 'nothing to publish' log
echo 'Passed mixed failures, successful release and no-op release'
