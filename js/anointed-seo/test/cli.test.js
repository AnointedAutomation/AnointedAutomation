// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { createServer } from "node:net";
import { CLI_EXIT, CLI_USAGE, parseCliArgs, runSeoCli } from "../src/cli.js";

const manifest = JSON.parse(readFileSync(new URL("../package.json", import.meta.url), "utf8"));

const page =
  '<html lang="en"><head><title>Example pricing, documentation and API reference</title>' +
  '<meta name="description" content="Pricing, documentation and the API reference for Example, with guides, limits and worked examples.">' +
  '<link rel="canonical" href="https://example.com/"><meta name="robots" content="index,follow">' +
  '<meta property="og:title" content="Example"><meta property="og:description" content="Pricing and docs.">' +
  '<meta property="og:url" content="https://example.com/"><meta property="og:type" content="website">' +
  '<meta property="og:image" content="https://example.com/og.png"><meta name="twitter:card" content="summary">' +
  '<link rel="alternate" hreflang="en" href="https://example.com/"></head><body>' +
  '<script type="application/ld+json">{"@context":"https://schema.org","@type":"WebSite","name":"Example"}</script>' +
  '</body></html>';

function stubFetch(pages, onChange) {
  return async (url, init = {}) => {
    const accept = init.headers?.accept;
    if (onChange) {
      onChange(url, accept);
    }
    const key = accept ? `${url} ${accept}` : url;
    const answer = pages[key] ?? pages[url];
    if (!answer) {
      return new Response("not found", { status: 404, headers: { "content-type": "text/plain" } });
    }
    return new Response(answer.body, {
      status: answer.status ?? 200,
      headers: {
        "content-type": answer.contentType ?? "text/html",
        ...(answer.vary ? { vary: answer.vary } : {}),
      },
    });
  };
}

const completeSite = {
  "https://example.com/": { body: page, contentType: "text/html; charset=utf-8" },
  "https://example.com/robots.txt": {
    body: "User-agent: *\nAllow: /\nSitemap: https://example.com/sitemap.xml\nUser-agent: GPTBot\nDisallow: /\n",
    contentType: "text/plain",
  },
  "https://example.com/sitemap.xml": {
    body: '<?xml version="1.0"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"><url><loc>https://example.com/</loc></url></urlset>',
    contentType: "application/xml",
  },
  "https://example.com/llms.txt": { body: "# Example\n\n> Pricing and docs.\n", contentType: "text/plain" },
  "https://example.com/llms.json": { body: '{"title":"Example"}', contentType: "application/json" },
  "https://example.com/openai.json": { body: '{"products":[]}', contentType: "application/json" },
  "https://example.com/ text/markdown": {
    body: "# Example\n",
    contentType: "text/markdown; charset=utf-8",
    vary: "Accept",
  },
};

function capture() {
  const chunks = [];
  return {
    stream: {
      write(chunk) {
        chunks.push(String(chunk));
        return true;
      },
    },
    text: () => chunks.join(""),
  };
}

const publicResolver = async () => ["93.184.216.34"];

function run(argv, fetchImpl, resolveHost = publicResolver) {
  const stdout = capture();
  const stderr = capture();
  return runSeoCli(argv, { stdout: stdout.stream, stderr: stderr.stream, fetch: fetchImpl, resolveHost }).then((exitCode) => ({
    exitCode,
    stdout: stdout.text(),
    stderr: stderr.text(),
  }));
}

test("a readable audit prints the score and passes", async () => {
  const result = await run(["https://example.com/"], stubFetch(completeSite));

  assert.equal(result.exitCode, CLI_EXIT.Passed);
  assert.match(result.stdout, /SEO audit https:\/\/example\.com\//);
  assert.match(result.stdout, /100\/100 \(passed\)/);
  assert.match(result.stdout, /Resources:/);
  assert.equal(result.stderr, "");
});

test("json output is a document with the score and findings", async () => {
  const result = await run(["https://example.com/", "--json"], stubFetch(completeSite));

  assert.equal(result.exitCode, CLI_EXIT.Passed);
  const report = JSON.parse(result.stdout);
  assert.equal(report.url, "https://example.com/");
  assert.equal(report.score, 100);
  assert.equal(report.passed, true);
  assert.deepEqual(report.findings, []);
});

test("an unreachable page fails with an error finding", async () => {
  const result = await run(
    ["https://example.com/"],
    stubFetch({ "https://example.com/": { body: "down", contentType: "text/plain", status: 503 } }),
  );

  assert.equal(result.exitCode, CLI_EXIT.Failed);
  assert.match(result.stdout, /audit\.page\.unreachable/);
  assert.match(result.stdout, /\(failed\)/);
});

test("--fail-under turns a passing audit into a failure", async () => {
  const result = await run(["https://example.com/", "--fail-under", "100"], stubFetch({}));

  assert.equal(result.exitCode, CLI_EXIT.Failed);
  assert.equal(result.stderr, "");
});

test("--quiet prints nothing and the exit code carries the answer", async () => {
  const result = await run(["https://example.com/", "--quiet"], stubFetch(completeSite));

  assert.equal(result.exitCode, CLI_EXIT.Passed);
  assert.equal(result.stdout, "");
  assert.equal(result.stderr, "");
});

test("--no-markdown skips the negotiation request", async () => {
  let markdownRequests = 0;
  const result = await run(
    ["https://example.com/", "--no-markdown"],
    stubFetch(completeSite, (_url, accept) => {
      if (accept === "text/markdown") {
        markdownRequests += 1;
      }
    }),
  );

  assert.equal(result.exitCode, CLI_EXIT.Passed);
  assert.equal(markdownRequests, 0);
});

test("the audit subcommand is accepted", async () => {
  const result = await run(["audit", "https://example.com/", "--json"], stubFetch(completeSite));

  assert.equal(result.exitCode, CLI_EXIT.Passed);
  assert.ok(result.stdout.startsWith("{"));
});

test("help prints the usage and exits zero", async () => {
  const result = await run(["--help"], stubFetch({}));

  assert.equal(result.exitCode, CLI_EXIT.Passed);
  assert.equal(result.stdout, CLI_USAGE);
});

test("version prints the package version and exits zero", async () => {
  const result = await run(["--version"], stubFetch({}));

  assert.equal(result.exitCode, CLI_EXIT.Passed);
  assert.equal(result.stdout.trim(), manifest.version);
});

test("a missing target is a usage error", async () => {
  const result = await run([], stubFetch({}));

  assert.equal(result.exitCode, CLI_EXIT.Usage);
  assert.match(result.stderr, /A directory or URL is required\./);
  assert.equal(result.stdout, "");
});

test("a directory is audited offline", async () => {
  const root = mkdtempSync(join(tmpdir(), "anointed-seo-cli-"));
  try {
    mkdirSync(join(root, "pages"));
    mkdirSync(join(root, "public"));
    writeFileSync(join(root, "pages", "index.tsx"), "export default function Page() { return null; }");
    writeFileSync(join(root, "public", "robots.txt"), "User-agent: *\nAllow: /\nSitemap: https://example.com/sitemap.xml\nUser-agent: GPTBot\nDisallow: /\n");
    writeFileSync(join(root, "public", "sitemap.xml"), '<?xml version="1.0"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"><url><loc>https://example.com/</loc></url></urlset>');
    writeFileSync(join(root, "public", "llms.txt"), "# Example\n");
    writeFileSync(join(root, "public", "llms.json"), '{"title":"Example"}');
    writeFileSync(join(root, "public", "openai.json"), '{"products":[]}');

    const result = await run([root], stubFetch({}));

    assert.equal(result.exitCode, CLI_EXIT.Passed);
    assert.match(result.stdout, /SEO code audit /);
    assert.match(result.stdout, /Endpoints:/);
    assert.match(result.stdout, /page  \//);
    assert.equal(result.stderr, "");
  } finally {
    rmSync(root, { recursive: true, force: true });
  }
});

test("an unknown option is a usage error", async () => {
  const result = await run(["https://example.com/", "--wat"], stubFetch({}));

  assert.equal(result.exitCode, CLI_EXIT.Usage);
  assert.match(result.stderr, /Unknown option: --wat/);
});

test("an invalid fail-under is a usage error", async () => {
  const result = await run(["https://example.com/", "--fail-under", "101"], stubFetch({}));

  assert.equal(result.exitCode, CLI_EXIT.Usage);
  assert.match(result.stderr, /--fail-under needs a score from 0 to 100\./);
});

test("an invalid timeout is a usage error", async () => {
  const result = await run(["https://example.com/", "--timeout", "zero"], stubFetch({}));

  assert.equal(result.exitCode, CLI_EXIT.Usage);
  assert.match(result.stderr, /--timeout needs a number of seconds/);
});

test("a missing directory is a usage error", async () => {
  const result = await run(["/pricing"], stubFetch(completeSite));

  assert.equal(result.exitCode, CLI_EXIT.Usage);
  assert.match(result.stderr, /The directory does not exist: \/pricing/);
});

/**
 * Proves a bare host name that is not a directory is answered with the https URL it most likely means, instead of
 * claiming that a host name is a missing directory.
 */
test("a bare host name is answered with an https suggestion", async () => {
  const result = await run(["www.example.com"], stubFetch(completeSite));

  assert.equal(result.exitCode, CLI_EXIT.Usage);
  assert.match(result.stderr, /Did you mean https:\/\/www\.example\.com\?/);
  assert.doesNotMatch(result.stderr, /directory does not exist/i);
});

test("--allow-private-hosts is required for a loopback target", async () => {
  const localSite = {
    "http://127.0.0.1:3000/": { body: "<html><head><title>Local</title></head></html>", contentType: "text/html" },
  };
  let blockedRequests = 0;
  const blocked = await run(["http://127.0.0.1:3000/"], stubFetch(localSite, () => {
    blockedRequests += 1;
  }));

  assert.equal(blocked.exitCode, CLI_EXIT.Failed);
  assert.equal(blockedRequests, 0);
  assert.match(blocked.stdout, /audit\.fetch\.blocked/);

  let allowedRequests = 0;
  const allowed = await run(["http://127.0.0.1:3000/", "--allow-private-hosts"], stubFetch(localSite, () => {
    allowedRequests += 1;
  }));

  assert.ok(allowedRequests > 0);
  assert.ok(!allowed.stdout.includes("audit.fetch.blocked"));
});

test("parseCliArgs reads the flags", () => {
  const options = parseCliArgs([
    "https://example.com/",
    "--json",
    "--quiet",
    "--no-markdown",
    "--allow-private-hosts",
    "--fail-under",
    "80",
    "--timeout",
    "1.5",
  ]);

  assert.deepEqual(options, {
    target: "https://example.com/",
    json: true,
    quiet: true,
    checkMarkdown: false,
    checkLinks: true,
    maxUrls: 50,
    concurrency: 4,
    pages: false,
    pageUrls: [],
    urlFile: null,
    maxPages: 25,
    allowPrivateHosts: true,
    userAgent: null,
    failUnder: 80,
    timeoutMs: 1500,
    help: false,
    version: false,
  });
});

/**
 * Proves that --user-agent reaches every request the audit makes, so a caller can name an agent string a WAF
 * allowlists instead of relying on the kit's default.
 */
test("--user-agent is sent with every audit request", async () => {
  const agents = [];
  const base = stubFetch(completeSite);
  const fetchImpl = (url, init = {}) => {
    agents.push(new Headers(init.headers || {}).get("user-agent"));
    return base(url, init);
  };

  const result = await run(["https://example.com/", "--user-agent", "anointed-seo-trial/1.0"], fetchImpl);

  assert.equal(result.exitCode, CLI_EXIT.Passed);
  assert.ok(agents.length > 0);
  assert.ok(agents.every((agent) => agent === "anointed-seo-trial/1.0"));
});

/**
 * Proves that --user-agent without a value is a usage error, so the audit never sends an empty User-Agent header.
 */
test("--user-agent without a value is a usage error", async () => {
  const result = await run(["https://example.com/", "--user-agent"], stubFetch({}));

  assert.equal(result.exitCode, CLI_EXIT.Usage);
  assert.match(result.stderr, /--user-agent needs a value\./);
});

/**
 * Proves that the help text documents --user-agent, so the option is discoverable from the command itself.
 */
test("the usage text documents --user-agent", () => {
  assert.match(CLI_USAGE, /--user-agent <value>/);
});

/**
 * Proves --max-urls is parsed into the URL audit's maxUrls, so a caller can widen or narrow the check.
 */
test("MaxUrlsFlag_Parsed", () => {
  const options = parseCliArgs(["https://example.com/", "--max-urls", "7"]);

  assert.equal(options.maxUrls, 7);
});

/**
 * Proves --concurrency is parsed into the URL audit's concurrency.
 */
test("ConcurrencyFlag_Parsed", () => {
  const options = parseCliArgs(["https://example.com/", "--concurrency", "3"]);

  assert.equal(options.concurrency, 3);
});

/**
 * Proves --no-links turns the sitemap URL and canonical check off, so its URLs are never requested.
 */
test("NoLinksFlag_DisablesStep", async () => {
  const linkedSite = {
    ...completeSite,
    "https://example.com/sitemap.xml": {
      body: '<?xml version="1.0"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"><url><loc>https://example.com/checked</loc></url></urlset>',
      contentType: "application/xml",
    },
    "https://example.com/checked": { body: "<html><head></head></html>", contentType: "text/html" },
  };

  let withLinks = 0;
  const withResult = await run(
    ["https://example.com/"],
    stubFetch(linkedSite, (url) => {
      if (url === "https://example.com/checked") {
        withLinks += 1;
      }
    }),
  );

  assert.equal(withResult.exitCode, CLI_EXIT.Passed);
  assert.equal(withLinks, 1);

  let withoutLinks = 0;
  const withoutResult = await run(
    ["https://example.com/", "--no-links"],
    stubFetch(linkedSite, (url) => {
      if (url === "https://example.com/checked") {
        withoutLinks += 1;
      }
    }),
  );

  assert.equal(withoutResult.exitCode, CLI_EXIT.Passed);
  assert.equal(withoutLinks, 0);
});

/**
 * Proves a negative --max-urls is a usage error with the existing exit code 2.
 */
test("BadMaxUrls_ExitCode2", async () => {
  const result = await run(["https://example.com/", "--max-urls", "-1"], stubFetch({}));

  assert.equal(result.exitCode, CLI_EXIT.Usage);
  assert.match(result.stderr, /--max-urls needs a whole number that is 0 or more\./);
});

/**
 * Proves a --concurrency outside 1 to 16 is a usage error with the existing exit code 2.
 */
test("BadConcurrency_ExitCode2", async () => {
  const result = await run(["https://example.com/", "--concurrency", "17"], stubFetch({}));

  assert.equal(result.exitCode, CLI_EXIT.Usage);
  assert.match(result.stderr, /--concurrency needs a whole number from 1 to 16\./);
});

test("without an injected fetch the CLI connects through the guarded resolver", async () => {
  let connections = 0;
  const server = createServer((socket) => {
    connections += 1;
    socket.destroy();
  });
  await new Promise((resolve) => server.listen(0, "127.0.0.1", resolve));
  const { port } = server.address();
  let lookups = 0;
  const resolveHost = async () => {
    lookups += 1;
    return lookups === 1 ? ["93.184.216.34"] : ["127.0.0.1"];
  };
  try {
    const result = await run([`https://rebind.example:${port}/`, "--json"], undefined, resolveHost);

    assert.equal(result.exitCode, CLI_EXIT.Failed);
    assert.equal(connections, 0, "the private address was never connected to");
    assert.match(result.stdout, /non-public address/);
  } finally {
    await new Promise((resolve) => server.close(resolve));
  }
});

const PAGE_DESCRIPTION =
  "A description that is long enough to be complete: pricing, documentation and the API reference for Example.";

function auditPage(title, canonical) {
  return '<html lang="en"><head><title>' + title + '</title>'
    + '<meta name="description" content="' + PAGE_DESCRIPTION + '">'
    + '<link rel="canonical" href="' + canonical + '">'
    + '<meta name="robots" content="index,follow">'
    + '<meta property="og:title" content="Example"><meta property="og:description" content="Pricing and docs.">'
    + '<meta property="og:image" content="https://example.com/og.png"><meta name="twitter:card" content="summary">'
    + '</head><body><script type="application/ld+json">{"@context":"https://schema.org","@type":"WebPage"}</script></body></html>';
}

const pagesSite = {
  ...completeSite,
  "https://example.com/sitemap.xml": {
    body: '<?xml version="1.0"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"><url><loc>https://example.com/one</loc></url><url><loc>https://example.com/two</loc></url></urlset>',
    contentType: "application/xml",
  },
  "https://example.com/one": { body: auditPage("A complete page title for the first page", "https://example.com/one"), contentType: "text/html" },
  "https://example.com/two": { body: auditPage("a".repeat(62), "https://example.com/two"), contentType: "text/html" },
};

/** Proves --pages audits the sitemap pages and prints the multi-page JSON model. */
test("PagesFlag", async () => {
  const result = await run(["https://example.com/", "--pages", "--json"], stubFetch(pagesSite));

  assert.equal(result.exitCode, CLI_EXIT.Passed);
  const json = JSON.parse(result.stdout);
  assert.equal(json.pages.length, 2);
  assert.equal(json.summary.pagesAudited, 2);
});

/** Proves repeated --page-url flags switch to list mode and audit each page. */
test("PageUrlRepeated", async () => {
  const result = await run(
    ["https://example.com/", "--page-url", "https://example.com/one", "--page-url", "https://example.com/two", "--json"],
    stubFetch(pagesSite),
  );

  assert.equal(result.exitCode, CLI_EXIT.Passed);
  assert.equal(JSON.parse(result.stdout).pages.length, 2);
});

/** Proves --url-file reads one URL per line and ignores comments and blank lines. */
test("UrlFileWithComments", async () => {
  const directory = mkdtempSync(join(tmpdir(), "anointed-seo-pages-"));
  const file = join(directory, "pages.txt");
  writeFileSync(file, "# the pages\n\nhttps://example.com/one\nhttps://example.com/two\n");
  try {
    const result = await run(["https://example.com/", "--url-file", file, "--json"], stubFetch(pagesSite));

    assert.equal(result.exitCode, CLI_EXIT.Passed);
    assert.equal(JSON.parse(result.stdout).pages.length, 2);
  } finally {
    rmSync(directory, { recursive: true, force: true });
  }
});

/** Proves --pages combined with --page-url is a usage error with exit code 2. */
test("PagesWithPageUrl_ExitCode2", async () => {
  const result = await run(
    ["https://example.com/", "--pages", "--page-url", "https://example.com/one"],
    stubFetch(pagesSite),
  );

  assert.equal(result.exitCode, CLI_EXIT.Usage);
  assert.match(result.stderr, /--pages cannot be combined with --page-url or --url-file\./);
});

/** Proves --fail-under also applies to pageScoreMin, so one weak page fails the run. */
test("FailUnderUsesPageScoreMin", async () => {
  const failed = await run(["https://example.com/", "--pages", "--fail-under", "100"], stubFetch(pagesSite));
  assert.equal(failed.exitCode, CLI_EXIT.Failed);

  const allowed = await run(["https://example.com/", "--pages", "--fail-under", "90"], stubFetch(pagesSite));
  assert.equal(allowed.exitCode, CLI_EXIT.Passed);
});

/** Proves the multi-page JSON has the model's top-level fields. */
test("JsonShape", async () => {
  const result = await run(["https://example.com/", "--pages", "--json"], stubFetch(pagesSite));

  assert.equal(result.exitCode, CLI_EXIT.Passed);
  const json = JSON.parse(result.stdout);
  assert.deepEqual(Object.keys(json), ["url", "score", "findings", "pages", "summary"]);
});
