// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { SeoFinding, SeoReport, SeoSeverity } from "./severity.js";

/**
 * What a crawler does with a page, which decides how robots.txt treats it. Mirrors the .NET CrawlerCategory and the
 * shared catalog in dotnet/AnointedAutomation.WebCrawling/CrawlerCatalog.cs.
 */
export const CrawlerCategory = Object.freeze({
  None: "none",
  SearchEngine: "search_engine",
  AiTraining: "ai_training",
  AiSearch: "ai_search",
  AiUserFetcher: "ai_user_fetcher",
});

const AI_CATEGORIES = Object.freeze([CrawlerCategory.AiTraining, CrawlerCategory.AiSearch, CrawlerCategory.AiUserFetcher]);

/** A Content Signals value: None means the signal is not stated. */
export const ContentSignalValue = Object.freeze({
  None: "none",
  Yes: "yes",
  No: "no",
});

/**
 * One catalogued crawler: the robots.txt token, what it does, the User-Agent fragments that identify it and, for
 * search engines, the reverse DNS host suffixes that prove its address.
 */
export class CrawlerBot {
  /**
   * @param {string} name The robots.txt token, for example "GPTBot".
   * @param {string} category One of CrawlerCategory.
   * @param {string[]} [userAgentFragments] Fragments matched against the User-Agent header; none given means the name.
   * @param {string[]} [hostSuffixes] Reverse DNS host suffixes that prove a search engine's address.
   */
  constructor(name, category, userAgentFragments, hostSuffixes) {
    if (typeof name !== "string" || name.trim() === "") {
      throw new TypeError("A crawler needs a name.");
    }
    if (category === CrawlerCategory.None || !Object.values(CrawlerCategory).includes(category)) {
      throw new TypeError("A crawler needs a category.");
    }
    const fragments = Array.isArray(userAgentFragments) && userAgentFragments.length > 0 ? userAgentFragments : [name.trim()];
    this.name = name.trim();
    this.category = category;
    this.userAgentFragments = Object.freeze(
      fragments.map((fragment) => {
        if (typeof fragment !== "string" || fragment.trim() === "") {
          throw new TypeError("A user agent fragment cannot be empty.");
        }
        return fragment.trim();
      }),
    );
    if (hostSuffixes !== undefined && !Array.isArray(hostSuffixes)) {
      throw new TypeError("Host suffixes must be an array.");
    }
    this.hostSuffixes = Object.freeze(Array.isArray(hostSuffixes) ? hostSuffixes.map((suffix) => suffix.trim()) : []);
  }

  /** True for every AI crawler or fetcher (training, search and citation, user triggered). */
  get isAi() {
    return AI_CATEGORIES.includes(this.category);
  }

  /**
   * True when a User-Agent header belongs to this crawler (case-insensitive fragment match).
   * @param {string} userAgent
   * @returns {boolean}
   */
  matches(userAgent) {
    return this.matchLength(userAgent) > 0;
  }

  /**
   * The length of the longest fragment the header contains, or 0 when none matches.
   * @param {string} userAgent
   * @returns {number}
   */
  matchLength(userAgent) {
    if (typeof userAgent !== "string" || userAgent === "") {
      return 0;
    }
    const header = userAgent.toLowerCase();
    let longest = 0;
    for (const fragment of this.userAgentFragments) {
      if (fragment.length > longest && header.includes(fragment.toLowerCase())) {
        longest = fragment.length;
      }
    }
    return longest;
  }
}

// The same entries, in the same order, as dotnet/AnointedAutomation.WebCrawling/CrawlerCatalog.cs (one list shared by the .NET SEO kit and
// APIMiddlewares crawler verification). test/crawler-catalog-parity.test.js fails when the two drift.
const CATALOG = Object.freeze([
  new CrawlerBot("Googlebot", CrawlerCategory.SearchEngine, ["Googlebot"], [".googlebot.com", ".google.com"]),
  new CrawlerBot("Bingbot", CrawlerCategory.SearchEngine, ["bingbot"], [".search.msn.com"]),
  new CrawlerBot("Applebot", CrawlerCategory.SearchEngine, ["Applebot"], [".applebot.apple.com"]),
  new CrawlerBot("YandexBot", CrawlerCategory.SearchEngine, ["YandexBot"], [".yandex.ru", ".yandex.net", ".yandex.com"]),
  new CrawlerBot("Baiduspider", CrawlerCategory.SearchEngine, ["Baiduspider"], [".baidu.com", ".baidu.jp"]),
  new CrawlerBot("GPTBot", CrawlerCategory.AiTraining, ["GPTBot"]),
  new CrawlerBot("ClaudeBot", CrawlerCategory.AiTraining, ["ClaudeBot"]),
  new CrawlerBot("Google-Extended", CrawlerCategory.AiTraining, ["Google-Extended"]),
  new CrawlerBot("Applebot-Extended", CrawlerCategory.AiTraining, ["Applebot-Extended"]),
  new CrawlerBot("CCBot", CrawlerCategory.AiTraining, ["CCBot"]),
  new CrawlerBot("Bytespider", CrawlerCategory.AiTraining, ["Bytespider"]),
  new CrawlerBot("Meta-ExternalAgent", CrawlerCategory.AiTraining, ["meta-externalagent"]),
  new CrawlerBot("OAI-SearchBot", CrawlerCategory.AiSearch, ["OAI-SearchBot"]),
  new CrawlerBot("Claude-SearchBot", CrawlerCategory.AiSearch, ["Claude-SearchBot"]),
  new CrawlerBot("PerplexityBot", CrawlerCategory.AiSearch, ["PerplexityBot"]),
  new CrawlerBot("ChatGPT-User", CrawlerCategory.AiUserFetcher, ["ChatGPT-User"]),
  new CrawlerBot("Claude-User", CrawlerCategory.AiUserFetcher, ["Claude-User"]),
  new CrawlerBot("Perplexity-User", CrawlerCategory.AiUserFetcher, ["Perplexity-User"]),
]);

/**
 * The crawler catalog, the same list as the .NET kit's shared catalog. Search engines are allowed by the default
 * policy, and every AI crawler (training, search and citation, user triggered) is blocked (owner decision on #698,
 * 2026-12-09).
 */
export const CrawlerBots = Object.freeze({
  All: CATALOG,
  SearchEngines: Object.freeze(CATALOG.filter((bot) => bot.category === CrawlerCategory.SearchEngine)),
  Ai: Object.freeze(CATALOG.filter((bot) => bot.isAi)),
  Training: Object.freeze(CATALOG.filter((bot) => bot.category === CrawlerCategory.AiTraining)),
  Search: Object.freeze(CATALOG.filter((bot) => bot.category === CrawlerCategory.AiSearch)),
  UserFetchers: Object.freeze(CATALOG.filter((bot) => bot.category === CrawlerCategory.AiUserFetcher)),

  /**
   * Finds the crawler a User-Agent header belongs to. When several fragments match the longest wins, so
   * "Applebot-Extended" is not taken for "Applebot".
   * @param {string} userAgent
   * @returns {CrawlerBot|null}
   */
  find(userAgent) {
    let best = null;
    let bestLength = 0;
    for (const bot of CATALOG) {
      const length = bot.matchLength(userAgent);
      if (length > bestLength) {
        best = bot;
        bestLength = length;
      }
    }
    return best;
  },
});

function requirePath(value, label) {
  if (typeof value !== "string" || value.trim() === "") {
    throw new TypeError(`${label} needs a path.`);
  }
  return value.trim();
}

/** One robots.txt user-agent group: the agents it applies to and their Allow, Disallow and Crawl-delay rules. */
export class RobotsGroup {
  /** @param {...string} userAgents The user agent tokens, at least one. */
  constructor(...userAgents) {
    if (userAgents.length === 0) {
      throw new TypeError("A group needs at least one user agent.");
    }
    this.userAgents = userAgents.map((agent) => {
      if (typeof agent !== "string" || agent.trim() === "") {
        throw new TypeError("A user agent cannot be empty.");
      }
      return agent.trim();
    });
    this.allows = [];
    this.disallows = [];
    this.crawlDelay = null;
  }

  /**
   * Adds an Allow rule.
   * @param {string} path
   * @returns {RobotsGroup} This group, so calls chain.
   */
  allow(path) {
    this.allows.push(requirePath(path, "An Allow rule"));
    return this;
  }

  /**
   * Adds a Disallow rule.
   * @param {string} path The path, or "/" for everything.
   * @returns {RobotsGroup} This group, so calls chain.
   */
  disallow(path) {
    this.disallows.push(requirePath(path, "A Disallow rule"));
    return this;
  }

  /**
   * Sets the Crawl-delay.
   * @param {number} seconds Zero or more.
   * @returns {RobotsGroup} This group, so calls chain.
   */
  withCrawlDelay(seconds) {
    if (typeof seconds !== "number" || !Number.isFinite(seconds) || seconds < 0) {
      throw new RangeError("A Crawl-delay is zero or more seconds.");
    }
    this.crawlDelay = seconds;
    return this;
  }
}

/**
 * A robots.txt policy: user-agent groups, Sitemap lines and Content Signals (search, ai-input, ai-train), rendered by
 * toText() and checked by validate().
 */
export class RobotsPolicy {
  constructor() {
    this.groups = [];
    this.sitemaps = [];
    this.comments = [];
    this.search = ContentSignalValue.None;
    this.aiInput = ContentSignalValue.None;
    this.aiTrain = ContentSignalValue.None;
  }

  /**
   * Adds a user-agent group.
   * @param {...string} userAgents At least one user agent token.
   * @returns {RobotsGroup} The new group, so rules can be added to it.
   */
  addGroup(...userAgents) {
    const group = new RobotsGroup(...userAgents);
    this.groups.push(group);
    return group;
  }

  /**
   * Adds a Sitemap line.
   * @param {string} url The sitemap URL; validation reports a relative one.
   * @returns {RobotsPolicy} This policy, so calls chain.
   */
  addSitemap(url) {
    if (typeof url !== "string" || url.trim() === "") {
      throw new TypeError("A sitemap needs a URL.");
    }
    this.sitemaps.push(url.trim());
    return this;
  }

  /**
   * Adds a comment line, rendered as "# ..." at the top of the file.
   * @param {string} text
   * @returns {RobotsPolicy} This policy, so calls chain.
   */
  withComment(text) {
    if (typeof text !== "string" || text.trim() === "") {
      throw new TypeError("A comment needs text.");
    }
    this.comments.push(text.trim());
    return this;
  }

  /**
   * Sets all three Content Signals.
   * @param {string} search
   * @param {string} aiInput
   * @param {string} aiTrain
   * @returns {RobotsPolicy} This policy, so calls chain.
   */
  withContentSignals(search, aiInput, aiTrain) {
    this.search = search;
    this.aiInput = aiInput;
    this.aiTrain = aiTrain;
    return this;
  }

  /** Sets the search Content Signal. */
  withSearchSignal(value) {
    this.search = value;
    return this;
  }

  /** Sets the AI input Content Signal. */
  withAiInputSignal(value) {
    this.aiInput = value;
    return this;
  }

  /** Sets the AI training Content Signal. */
  withAiTrainSignal(value) {
    this.aiTrain = value;
    return this;
  }

  /**
   * Checks the policy: every group has an Allow or Disallow rule, a sitemap is absolute, and a policy with no groups
   * or no sitemap is reported.
   * @returns {SeoReport}
   */
  validate() {
    const report = new SeoReport();

    if (this.groups.length === 0) {
      report.add(new SeoFinding("robots.policy.empty", SeoSeverity.Warning, "The policy has no user-agent groups."));
    }
    if (this.sitemaps.length === 0) {
      report.add(new SeoFinding("robots.sitemap.missing", SeoSeverity.Warning, "The policy declares no Sitemap line."));
    } else {
      for (const sitemap of this.sitemaps) {
        if (!/^https?:\/\//i.test(sitemap)) {
          report.add(new SeoFinding("robots.sitemap.relative", SeoSeverity.Error, `Sitemap "${sitemap}" is not an absolute http(s) URL.`, sitemap));
        }
      }
    }

    for (const group of this.groups) {
      if (group.userAgents.length === 0) {
        report.add(new SeoFinding("robots.group.empty", SeoSeverity.Error, "A group has no user agent."));
        continue;
      }
      if (group.allows.length === 0 && group.disallows.length === 0) {
        report.add(new SeoFinding("robots.group.no-rules", SeoSeverity.Error, `The group for ${group.userAgents.join(", ")} has no Allow or Disallow rule.`));
      }
      if (group.crawlDelay !== null && group.crawlDelay > 120) {
        report.add(new SeoFinding("robots.crawl-delay.long", SeoSeverity.Warning, `Crawl-delay is ${group.crawlDelay} seconds; most crawlers ignore a delay over 120.`));
      }
    }

    if (this.search === ContentSignalValue.None && this.aiInput === ContentSignalValue.None && this.aiTrain === ContentSignalValue.None) {
      report.add(new SeoFinding("robots.content-signal.missing", SeoSeverity.Info, "The policy states no Content Signals; agents fall back to their defaults."));
    }
    return report;
  }

  /**
   * Renders robots.txt: comments, user-agent groups, Sitemap lines and, when any signal is stated, a Content
   * Signals group.
   * @returns {string}
   */
  toText() {
    const lines = [];

    for (const comment of this.comments) {
      lines.push(`# ${comment}\n`);
    }
    this.renderGroups(lines, this.groups);
    this.renderSitemaps(lines, this.sitemaps);
    const signals = this.contentSignalLine();
    if (signals !== "") {
      if (lines.length > 0) {
        lines.push("\n");
      }
      lines.push(`User-agent: *\n${signals}`);
    }
    return lines.join("");
  }

  /**
   * Renders user-agent groups: comments, Allow/Disallow rules and Crawl-delay.
   * @param {string[]} lines
   * @param {{userAgents: string[], allows: string[], disallows: string[], crawlDelay: number|null}} groups
   */
  renderGroups(lines, groups) {
    for (const group of groups) {
      if (lines.length > 0) {
        lines.push("\n");
      }
      for (const agent of group.userAgents) {
        lines.push(`User-agent: ${agent}\n`);
      }
      for (const path of group.disallows) {
        lines.push(`Disallow: ${path}\n`);
      }
      for (const path of group.allows) {
        lines.push(`Allow: ${path}\n`);
      }
      if (group.crawlDelay !== null) {
        lines.push(`Crawl-delay: ${group.crawlDelay}\n`);
      }
    }
  }

  /**
   * Renders Sitemap lines.
   * @param {string[]} lines
   * @param {string[]} sitemaps
   */
  renderSitemaps(lines, sitemaps) {
    for (const sitemap of sitemaps) {
      if (lines.length > 0) {
        lines.push("\n");
      }
      lines.push(`Sitemap: ${sitemap}\n`);
    }
  }

  contentSignalLine() {
    const parts = [];
    if (this.search !== ContentSignalValue.None) {
      parts.push(`search=${this.search === ContentSignalValue.Yes ? "yes" : "no"}`);
    }
    if (this.aiInput !== ContentSignalValue.None) {
      parts.push(`ai-input=${this.aiInput === ContentSignalValue.Yes ? "yes" : "no"}`);
    }
    if (this.aiTrain !== ContentSignalValue.None) {
      parts.push(`ai-train=${this.aiTrain === ContentSignalValue.Yes ? "yes" : "no"}`);
    }
    return parts.length === 0 ? "" : `Content-Signal: ${parts.join(", ")}\n`;
  }
}

/**
 * Fluent robots.txt builder. The default policy is searchEnginesOnly() (owner decision on #698, 2026-12-09): allow only
 * search engines and block every AI crawler, training and AI search alike, with AI agents pointed to an API or MCP
 * server by pointAgentsTo(). The other AI presets (block training bots, allow search and citation bots, note the user
 * triggered fetchers) are opt-in only. Bot names come from CrawlerBots, the shared catalog, not a copy.
 */
export class RobotsPolicyBuilder {
  constructor() {
    this.policy = new RobotsPolicy();
    this.current = null;
  }

  /**
   * Starts a group for the given user agents; later allow, disallow and crawlDelay calls join it.
   * @param {...string} userAgents
   * @returns {RobotsPolicyBuilder} This builder, so calls chain.
   */
  startGroup(...userAgents) {
    this.current = this.policy.addGroup(...userAgents);
    return this;
  }

  /** Adds an Allow rule to the current group. */
  allow(path) {
    this.currentGroup().allow(path);
    return this;
  }

  /** Adds a Disallow rule to the current group. */
  disallow(path) {
    this.currentGroup().disallow(path);
    return this;
  }

  /** Sets the Crawl-delay of the current group. */
  crawlDelay(seconds) {
    this.currentGroup().withCrawlDelay(seconds);
    return this;
  }

  /** Adds a Sitemap line. */
  sitemap(url) {
    this.policy.addSitemap(url);
    return this;
  }

  /** Adds a comment line. */
  comment(text) {
    this.policy.withComment(text);
    return this;
  }

  /** Sets all three Content Signals. */
  contentSignals(search, aiInput, aiTrain) {
    this.policy.withContentSignals(search, aiInput, aiTrain);
    return this;
  }

  /** Allows every crawler (a "User-agent: *" group with "Allow: /"). */
  allowEverything() {
    return this.startGroup("*").allow("/");
  }

  /**
   * The default policy: one "Allow: /" group naming every CrawlerBots.SearchEngines entry, one "Disallow: /" group
   * naming every CrawlerBots.Ai entry (training, AI search and citation, user triggered fetchers alike), a
   * "User-agent: *" group with "Disallow: /" so only search engines are allowed, and the Content Signals
   * search=yes, ai-input=no, ai-train=no.
   */
  searchEnginesOnly() {
    this.startGroup(...CrawlerBots.SearchEngines.map((bot) => bot.name)).allow("/");
    this.startGroup(...CrawlerBots.Ai.map((bot) => bot.name)).disallow("/");
    this.startGroup("*").disallow("/");
    this.policy.withContentSignals(ContentSignalValue.Yes, ContentSignalValue.No, ContentSignalValue.No);
    return this;
  }

  /**
   * Adds a comment that points AI agents to an API or MCP server instead of crawling. A comment, not a directive:
   * robots.txt has no standard field for it.
   * @param {string} url The API or MCP endpoint agents should use.
   */
  pointAgentsTo(url) {
    if (typeof url !== "string" || url.trim() === "") {
      throw new TypeError("Pointing agents somewhere needs a URL.");
    }
    this.policy.withComment(`AI agents: use ${url.trim()} instead of crawling this site.`);
    return this;
  }

  /**
   * Opt-in: blocks training crawlers only, one "Disallow: /" group per CrawlerBots.Training entry (GPTBot, ClaudeBot,
   * Google-Extended and the rest) and an ai-train=no Content Signal. The default policy, searchEnginesOnly(), blocks
   * every AI crawler instead.
   */
  blockTrainingBots() {
    for (const bot of CrawlerBots.Training) {
      this.startGroup(bot.name).disallow("/");
    }
    this.policy.withAiTrainSignal(ContentSignalValue.No);
    return this;
  }

  /**
   * Opt-in, not the default: allows the AI crawlers that answer queries and cite pages, one "Allow: /" group per
   * CrawlerBots.Search entry (OAI-SearchBot, Claude-SearchBot, PerplexityBot). The default policy,
   * searchEnginesOnly(), blocks them.
   */
  allowSearchAndCitationBots() {
    for (const bot of CrawlerBots.Search) {
      this.startGroup(bot.name).allow("/");
    }
    this.policy.withSearchSignal(ContentSignalValue.Yes);
    return this;
  }

  /**
   * Opt-in: notes the user triggered fetchers (ChatGPT-User and the rest) in a comment without a rule, for a policy
   * that blocks only training. The default policy, searchEnginesOnly(), blocks them.
   */
  noteUserTriggeredFetchers() {
    for (const bot of CrawlerBots.UserFetchers) {
      this.policy.withComment(`${bot.name} fetches only when a person asks for the page; it is not a training crawler.`);
    }
    return this;
  }

  /** The policy built so far. */
  build() {
    return this.policy;
  }

  currentGroup() {
    if (this.current === null) {
      throw new Error("Start a group with startGroup before adding rules.");
    }
    return this.current;
  }
}
