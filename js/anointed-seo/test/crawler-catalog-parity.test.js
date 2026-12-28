// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import { fileURLToPath } from "node:url";
import { CrawlerBots, CrawlerCategory } from "../src/robots.js";

// The .NET kit and APIMiddlewares share one crawler catalog (dotnet/AnointedAutomation.WebCrawling/CrawlerCatalog.cs). The JS kit cannot
// load C#, so it keeps its own copy and this test reads the .NET file so the two cannot drift (#698).
const CATALOG_PATH = fileURLToPath(new URL("../../../dotnet/AnointedAutomation.WebCrawling/CrawlerCatalog.cs", import.meta.url));

const KIND_TO_CATEGORY = Object.freeze({
  SearchEngine: CrawlerCategory.SearchEngine,
  AiTraining: CrawlerCategory.AiTraining,
  AiSearch: CrawlerCategory.AiSearch,
  AiUserFetcher: CrawlerCategory.AiUserFetcher,
});

function parseStrings(list) {
  if (list === "EmptyTokens") {
    return [];
  }
  const inner = /^new\[\] \{ (.*) \}$/.exec(list);
  assert.ok(inner, `unexpected list in CrawlerCatalog.cs: ${list}`);
  return inner[1].split(",").map((item) => JSON.parse(item.trim()));
}

function readDotnetCatalog() {
  const text = readFileSync(CATALOG_PATH, "utf8");
  const pattern =
    /new CrawlerEntry\("([^"]+)", "([^"]+)", CrawlerKind\.(\w+), (EmptyTokens|new\[\] \{[^}]*\}), (EmptyTokens|new\[\] \{[^}]*\})\),/g;
  const entries = [];
  for (const match of text.matchAll(pattern)) {
    const category = KIND_TO_CATEGORY[match[3]];
    assert.ok(category, `unknown CrawlerKind.${match[3]}`);
    entries.push({ name: match[1], token: match[2], category, hostSuffixes: parseStrings(match[4]) });
  }
  return entries;
}

test("the JS crawler list matches the shared .NET catalog entry for entry", () => {
  const dotnet = readDotnetCatalog();
  const js = CrawlerBots.All.map((bot) => ({
    name: bot.name,
    token: bot.userAgentFragments[0],
    category: bot.category,
    hostSuffixes: [...bot.hostSuffixes],
  }));

  assert.equal(dotnet.length, 18);
  assert.deepEqual(js, dotnet);
  assert.ok(CrawlerBots.All.every((bot) => bot.userAgentFragments.length === 1));
});

test("the .NET catalog file has one entry line per crawler", () => {
  const text = readFileSync(CATALOG_PATH, "utf8");
  const lines = text.split("\n").filter((line) => line.includes("new CrawlerEntry(\""));

  assert.equal(lines.length, readDotnetCatalog().length);
});
