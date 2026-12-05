# Copyright © Anointed Automation Corporation., 2025. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2025-06-08 15:20:26 Jesus is King ✝️
# Edited by Takeria Thompson
# Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
#!/bin/bash

# Script to check whether this EXACT package id and version is already on NuGet.org
# Prints SHOULD_PUBLISH=false only when NuGet.org confirms it (HTTP 200); 404 or a failed check print SHOULD_PUBLISH=true
# (a failed check publishes anyway, and `dotnet nuget push --skip-duplicate` is the registry's own duplicate refusal).
# Usage: ./check-version-changes.sh <project-file> <package-name>

PROJECT_FILE="$1"
PACKAGE_NAME="$2"

# Extract version from project file
LOCAL_VERSION=$(grep -o '<Version>[^<]*</Version>' "$PROJECT_FILE" | sed 's/<Version>\(.*\)<\/Version>/\1/')

if [ -z "$LOCAL_VERSION" ]; then
    echo "No <Version> tag found in $PROJECT_FILE"
    exit 1
fi

ID_LOWER=$(printf '%s' "$PACKAGE_NAME" | tr '[:upper:]' '[:lower:]')
VERSION_LOWER=$(printf '%s' "$LOCAL_VERSION" | tr '[:upper:]' '[:lower:]')
echo "Checking NuGet.org for $ID_LOWER $VERSION_LOWER..."
STATUS=$(curl -s --max-time 30 -o /dev/null -w '%{http_code}' "https://api.nuget.org/v3-flatcontainer/$ID_LOWER/$VERSION_LOWER/$ID_LOWER.$VERSION_LOWER.nupkg" || true)

echo "LOCAL_VERSION=$LOCAL_VERSION"
if [ "$STATUS" = "200" ]; then
    echo "$ID_LOWER $VERSION_LOWER is already on NuGet.org - skipping publish"
    echo "SHOULD_PUBLISH=false"
elif [ "$STATUS" = "404" ]; then
    echo "$ID_LOWER $VERSION_LOWER is not on NuGet.org - will publish"
    echo "SHOULD_PUBLISH=true"
else
    echo "NuGet.org existence check failed (HTTP status '$STATUS') - will publish anyway (--skip-duplicate is the backstop)"
    echo "SHOULD_PUBLISH=true"
fi
