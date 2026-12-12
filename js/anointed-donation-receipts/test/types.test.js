// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { existsSync, readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import * as packageExports from "../src/index.js";

const PACKAGE_ROOT = fileURLToPath(new URL("../", import.meta.url));
const USAGE_FILE = "test/types/usage.ts";
const TSC_ARGS = Object.freeze([
  "--noEmit",
  "--strict",
  "--target",
  "es2022",
  "--module",
  "nodenext",
  "--moduleResolution",
  "nodenext",
  USAGE_FILE,
]);

/**
 * Runs the TypeScript compiler over the usage file. It uses a compiler installed next to the package first, then one on
 * the path, then `npx --yes --package typescript@5`, which is the command the CI workflow runs. There is no weaker
 * fallback: a machine that cannot obtain a compiler fails the test.
 *
 * @returns {{ command: string | null, status: number | null, output: string }} What ran, its exit status and its text.
 */
function typeCheck() {
  const local = fileURLToPath(new URL("../node_modules/.bin/tsc", import.meta.url));
  const attempts = existsSync(local)
    ? [{ command: local, args: TSC_ARGS }]
    : [
      { command: "tsc", args: TSC_ARGS },
      { command: "npx", args: ["--yes", "--package", "typescript@5", "tsc", ...TSC_ARGS] },
    ];

  const missing = [];
  for (const attempt of attempts) {
    const result = spawnSync(attempt.command, attempt.args, { cwd: PACKAGE_ROOT, encoding: "utf8" });
    if (result.error !== undefined && result.error.code === "ENOENT") {
      missing.push(attempt.command);
      continue;
    }

    return {
      command: attempt.command,
      status: result.status,
      output: `${result.stdout ?? ""}${result.stderr ?? ""}`.trim(),
    };
  }

  return { command: null, status: null, output: `No TypeScript compiler was found (${missing.join(", ")}).` };
}

/**
 * Proves the declarations type-check against a small usage file: the compiler exits 0 under `--strict`, so every
 * export, field and method the usage file names exists with the declared type. A machine without a compiler fails here
 * instead of passing on a weaker check, and the CI workflow runs the same command as its own step.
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

  const checked = typeCheck();
  assert.notEqual(checked.command, null, checked.output);
  assert.equal(checked.status, 0, `The TypeScript compiler reported a problem with ${USAGE_FILE}:\n${checked.output}`);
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
