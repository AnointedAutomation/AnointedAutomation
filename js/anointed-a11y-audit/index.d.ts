// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

export const A11yLevel: {
  readonly None: 0;
  readonly A: 1;
  readonly AA: 2;
};

export const A11yImpact: {
  readonly None: 0;
  readonly Minor: 1;
  readonly Moderate: 2;
  readonly Serious: 3;
  readonly Critical: 4;
};

export const A11yStatus: {
  readonly None: 0;
  readonly Failed: 1;
  readonly NeedsReview: 2;
};

export const A11ySource: {
  readonly None: 0;
  readonly Native: 1;
  readonly Axe: 2;
  readonly Both: 3;
};

export type A11yLevelValue = 0 | 1 | 2;
export type A11yImpactValue = 0 | 1 | 2 | 3 | 4;
export type A11yStatusValue = 0 | 1 | 2;
export type A11ySourceValue = 0 | 1 | 2 | 3;

export const MAX_SNIPPET: number;

export class A11yRule {
  constructor(
    id: string,
    criteria: readonly string[],
    level: A11yLevelValue,
    impact: A11yImpactValue,
    help: string,
    helpUrl: string,
  );
  readonly id: string;
  readonly criteria: string[];
  readonly level: A11yLevelValue;
  readonly impact: A11yImpactValue;
  readonly help: string;
  readonly helpUrl: string;
  toString(): string;
}

export class A11yFinding {
  constructor(
    ruleId: string,
    status: A11yStatusValue,
    impact: A11yImpactValue,
    pageUrl: string,
    path: string,
    snippet: string,
    message: string,
    line: number,
    column: number,
    source: A11ySourceValue,
  );
  readonly ruleId: string;
  readonly status: A11yStatusValue;
  readonly impact: A11yImpactValue;
  readonly pageUrl: string;
  readonly path: string;
  /** The element's HTML, escaped, then cut to 200 characters. */
  readonly snippet: string;
  readonly message: string;
  readonly line: number;
  readonly column: number;
  readonly source: A11ySourceValue;
  toString(): string;
}

export interface A11yAttribute {
  name: string;
  value: string;
}

export class HtmlElement {
  readonly tagName: string;
  readonly parent: HtmlElement | null;
  readonly children: HtmlElement[];
  /** Names are lower case, except inside svg and math where the source case is kept. */
  readonly attributes: A11yAttribute[];
  readonly ownText: string;
  readonly line: number;
  readonly column: number;
  readonly sourceIndex: number;
  readonly startTagSource: string;
  /** The selector path, for example "html > body > img:nth-of-type(1)". */
  readonly path: string;
  getAttribute(name: string): string | null;
  hasAttribute(name: string): boolean;
  textContent(): string;
}

export class HtmlDocument {
  readonly root: HtmlElement;
  readonly allElements: HtmlElement[];
  getElementById(id: string): HtmlElement | null;
}

/**
 * Parses HTML into a tree. Any string parses, because the parser tolerates invalid markup; a non-string throws a
 * TypeError.
 */
export function parseHtml(html: string): HtmlDocument;

export const ruleRegistry: {
  readonly pageRules: readonly A11yRule[];
  readonly siteRules: readonly A11yRule[];
  find(id: string): A11yRule;
  allRules(): A11yRule[];
};
