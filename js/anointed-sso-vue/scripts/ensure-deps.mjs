// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Test-only helper: installs the dev dependencies (vue, @vue/server-renderer) when they are not there yet, so
// `npm test` works from a fresh clone and in the publish workflow. Not shipped in the package.

import { ensureDeps } from "../../scripts/ensure-deps.mjs";

ensureDeps(new URL("..", import.meta.url), "vue");

await import("../../anointed-sso/scripts/link-sibling.mjs");
