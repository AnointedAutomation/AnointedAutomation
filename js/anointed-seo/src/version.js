// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { readFileSync } from "node:fs";

/**
 * The package version, read once from the manifest at load time so the one manifest reader is shared and a missing or
 * broken package.json fails fast instead of shipping a wrong User-Agent or version.
 */
export const PACKAGE_VERSION = JSON.parse(
  readFileSync(new URL("../package.json", import.meta.url), "utf8"),
).version;
