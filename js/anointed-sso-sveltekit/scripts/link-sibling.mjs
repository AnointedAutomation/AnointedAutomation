// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Test-only helper (not shipped): in this monorepo the dependency @anointedautomation/sso lives next door in
// ../anointed-sso. Link the sibling into node_modules so `npm test` runs against the code in this repository
// (including changes not yet published to the registry). Does nothing when already linked.

import { existsSync, mkdirSync, rmSync, symlinkSync } from "node:fs";
import { fileURLToPath } from "node:url";

const target = new URL("../node_modules/@anointedautomation/sso", import.meta.url);
const sibling = new URL("../../anointed-sso", import.meta.url);

if (!existsSync(new URL("package.json", sibling.href + "/"))) {
  throw new Error("@anointedautomation/sso is not installed and ../anointed-sso was not found");
}

mkdirSync(fileURLToPath(new URL("../node_modules/@anointedautomation/", import.meta.url)), { recursive: true });
if (existsSync(new URL("package.json", target.href + "/"))) {
  rmSync(target, { recursive: true, force: true });
}
symlinkSync(fileURLToPath(sibling), fileURLToPath(target), "dir");
