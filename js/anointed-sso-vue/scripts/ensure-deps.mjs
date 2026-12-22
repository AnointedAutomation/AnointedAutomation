// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Test-only helper: installs the dev dependencies (vue, @vue/server-renderer) when they are not there yet, so
// `npm test` works from a fresh clone and in the publish workflow. Not shipped in the package.

import { ensureDeps } from "../../scripts/ensure-deps.mjs";
import { existsSync, mkdirSync, rmSync, symlinkSync } from "node:fs";
import { fileURLToPath } from "node:url";

ensureDeps(new URL("..", import.meta.url), "vue");

// In this monorepo @anointedautomation/sso lives next door in ../anointed-sso. Link the sibling into
// node_modules so `npm test` runs against this repository's sso code (including `buildStartUrl`,
// not yet published to the registry). Override a registry install when present.
const ssoTarget = new URL("../node_modules/@anointedautomation/sso", import.meta.url);
const ssoSibling = new URL("../../anointed-sso", import.meta.url);
if (existsSync(new URL("package.json", ssoSibling.href + "/"))) {
  mkdirSync(fileURLToPath(new URL("../node_modules/@anointedautomation/", import.meta.url)), { recursive: true });
  if (existsSync(new URL("package.json", ssoTarget.href + "/"))) {
    rmSync(ssoTarget, { recursive: true, force: true });
  }
  symlinkSync(fileURLToPath(ssoSibling), fileURLToPath(ssoTarget), "dir");
}
