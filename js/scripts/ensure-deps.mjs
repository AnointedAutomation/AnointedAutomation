// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Shared helper: installs a package's dev dependencies when they are not there yet, so `npm test`
// works from a fresh clone and in the publish workflow. Not shipped in any package.

import { existsSync } from "node:fs";
import { spawnSync } from "node:child_process";
import { fileURLToPath } from "node:url";

/**
 * @summary    Ensure the dev dependencies of one package are installed.
 * @param {URL} packageRoot the package directory URL (its node_modules is checked)
 * @param {string} packageName the dev dependency whose presence proves installation
 * @returns {void}
 */
export function ensureDeps(packageRoot, packageName) {
  if (!existsSync(new URL(`node_modules/${packageName}/package.json`, packageRoot))) {
    const npm = process.platform === "win32" ? "npm.cmd" : "npm";
    const result = spawnSync(npm, ["install", "--no-audit", "--no-fund"], { cwd: fileURLToPath(packageRoot), stdio: "inherit" });
    if (result.status !== 0) {
      throw new Error("npm install of the test dependencies failed");
    }
  }
}
