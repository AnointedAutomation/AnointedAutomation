// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { DeliverabilityFinding, DeliverabilitySeverity } from "../src/index.js";

// Proves a finding keeps the code, severity, message and subject it was created with.
test("finding keeps its fields", () => {
  const finding = new DeliverabilityFinding({
    code: "spf.record.missing",
    severity: DeliverabilitySeverity.Error,
    message: "The domain has no SPF record.",
    subject: "example.com",
  });

  assert.equal(finding.code, "spf.record.missing");
  assert.equal(finding.severity, DeliverabilitySeverity.Error);
  assert.equal(finding.message, "The domain has no SPF record.");
  assert.equal(finding.subject, "example.com");
});

// Proves a finding with no subject is allowed, because a check may concern the whole message.
test("finding without a subject allows null", () => {
  const finding = new DeliverabilityFinding({
    code: "headers.unsubscribe.missing",
    severity: DeliverabilitySeverity.Warning,
    message: "The message has no List-Unsubscribe header.",
  });

  assert.equal(finding.subject, null);
});

// Proves an empty code is rejected with the exact message consumers match on.
test("finding with an empty code throws", () => {
  assert.throws(
    () => new DeliverabilityFinding({ code: " ", severity: DeliverabilitySeverity.Info, message: "A message." }),
    { name: "TypeError", message: "A finding needs a code." },
  );
});

// Proves the undetermined severity is rejected, so a check never reports nothing.
test("finding with the None severity throws", () => {
  assert.throws(
    () => new DeliverabilityFinding({ code: "spf.record.missing", severity: DeliverabilitySeverity.None, message: "A message." }),
    { name: "TypeError", message: "A finding needs a severity other than None." },
  );
});

// Proves an empty message is rejected, so every finding can be shown to a non-expert.
test("finding with an empty message throws", () => {
  assert.throws(
    () => new DeliverabilityFinding({ code: "spf.record.missing", severity: DeliverabilitySeverity.Error, message: "" }),
    { name: "TypeError", message: "A finding needs a message." },
  );
});

// Proves a finding is frozen, so a report cannot be edited after a check produced it.
test("finding is frozen", () => {
  const finding = new DeliverabilityFinding({
    code: "dmarc.record.missing",
    severity: DeliverabilitySeverity.Warning,
    message: "The domain has no DMARC record.",
  });

  assert.equal(Object.isFrozen(finding), true);
  assert.throws(() => {
    finding.code = "dmarc.record.found";
  }, { name: "TypeError" });
});

// Proves a finding without a subject renders without a trailing empty parentheses pair.
test("finding renders without a subject", () => {
  const finding = new DeliverabilityFinding({
    code: "dmarc.record.missing",
    severity: DeliverabilitySeverity.Warning,
    message: "The domain has no DMARC record.",
  });

  assert.equal(finding.toString(), "[Warning] dmarc.record.missing: The domain has no DMARC record.");
});

// Proves a finding with a subject renders it after the message, for staff or CI output.
test("finding renders with a subject", () => {
  const finding = new DeliverabilityFinding({
    code: "dkim.key.revoked",
    severity: DeliverabilitySeverity.Error,
    message: "The selector key is revoked.",
    subject: "selector1._domainkey.example.com",
  });

  assert.equal(
    finding.toString(),
    "[Error] dkim.key.revoked: The selector key is revoked. (selector1._domainkey.example.com)",
  );
});
