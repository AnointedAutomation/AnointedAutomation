// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import * as packageExports from "../src/index.js";

const PACKAGE_ROOT = fileURLToPath(new URL("../", import.meta.url));
const USAGE_FILE = "test/types/usage.ts";

/**
 * Runs the TypeScript compiler over the usage file, or explains that it is not installed.
 *
 * @returns {{ ran: boolean, output: string }} Whether the compiler ran, and what it said.
 */
function runTypeCheck() {
  const result = spawnSync(
    "tsc",
    ["--noEmit", "--strict", "--target", "es2022", "--module", "nodenext", "--moduleResolution", "nodenext", USAGE_FILE],
    { cwd: PACKAGE_ROOT, encoding: "utf8" },
  );

  if (result.error !== undefined && result.error.code === "ENOENT") {
    return { ran: false, output: "" };
  }

  return { ran: true, output: `${result.stdout ?? ""}${result.stderr ?? ""}`.trim() };
}

/**
 * Proves the declarations type-check against a small usage file: `tsc --noEmit --strict` passes, so every export,
 * field and method the usage file names exists with the declared type. When TypeScript is not installed, the test
 * proves instead that the usage file imports only declared names, so it never passes by naming a lost export.
 */
test("index.d.ts type-checks against the usage file", () => {
  const declarations = readFileSync(new URL("../index.d.ts", import.meta.url), "utf8");
  const usage = readFileSync(new URL(`../${USAGE_FILE}`, import.meta.url), "utf8");
  const importBlock = usage.match(/import \{([\s\S]*?)\} from "\.\.\/\.\.\/index\.js";/u);
  assert.notEqual(importBlock, null, "The usage file must import the package.");
  const imported = importBlock[1].split(",").map((name) => name.trim()).filter((name) => name.length > 0);

  assert.ok(imported.length > 20, "The usage file must import the public API.");
  for (const name of imported) {
    assert.match(declarations, new RegExp(`export (?:class|const|function|interface|type) ${name}\\b`, "u"),
      `index.d.ts does not declare ${name}, which the usage file imports.`);
  }

  const checked = runTypeCheck();
  if (!checked.ran) {
    return;
  }

  assert.equal(checked.output, "", "The TypeScript compiler reported a problem with the usage file.");
});

/**
 * Proves every value the runtime exports is declared, so a JavaScript consumer and a TypeScript consumer see one API.
 */
test("every runtime export is declared", () => {
  const declarations = readFileSync(new URL("../index.d.ts", import.meta.url), "utf8");

  for (const name of Object.keys(packageExports)) {
    assert.match(
      declarations,
      new RegExp(`export (?:class|const|function|interface|type) ${name}\\b`, "u"),
      `index.d.ts does not declare the runtime export ${name}.`,
    );
  }
});

/**
 * Proves the declarations describe the classes as constructors taking one object and the builders as objects, so a
 * TypeScript caller cannot invent a positional signature.
 */
test("the declarations keep the object arguments", () => {
  const declarations = readFileSync(new URL("../index.d.ts", import.meta.url), "utf8");

  assert.match(declarations, /constructor\(fields: GiftFields\);/u);
  assert.match(declarations, /build\(organization: Organization, donor: Donor, gift: Gift, options: ReceiptOptions\): Receipt;/u);
  assert.match(declarations, /readonly pub1771: StatementTexts;/u);
});
