// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Test-only helper (not shipped): links the sibling @anointedautomation/sso from ../anointed-sso into
// node_modules so `npm test` runs against the code in this repository. Intended to be imported from
// each kit's pretest script. Does nothing when the dependency already resolves. Throws when it is not
// installed and the sibling is missing so a broken monorepo layout fails fast.

import { existsSync, mkdirSync, symlinkSync } from "node:fs";
import { fileURLToPath, pathToFileURL } from "node:url";

const root = process.cwd();
const rootUrl = new URL(pathToFileURL(root) + "/");
const target = new URL("node_modules/@anointedautomation/sso", rootUrl);
const sibling = new URL("../anointed-sso", rootUrl);

if (!existsSync(new URL("package.json", target.href + "/"))) {
  if (!existsSync(new URL("package.json", sibling.href + "/"))) {
    throw new Error("@anointedautomation/sso is not installed and ../anointed-sso was not found");
  }
  mkdirSync(new URL("node_modules/@anointedautomation/", rootUrl), { recursive: true });
  symlinkSync(fileURLToPath(sibling), fileURLToPath(target), "dir");
}
