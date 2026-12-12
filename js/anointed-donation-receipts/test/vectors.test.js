// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import {
  Donor,
  FixedClock,
  Gift,
  GiftBenefit,
  InMemoryReceiptNumbering,
  Organization,
  PostalAddress,
  ReceiptBuilder,
  StatementTexts,
} from "../src/index.js";

/**
 * The vectors live in the .NET test project, so one committed fixture feeds both stacks. The path is relative to this
 * test file and works for a checkout of the repository, which is where both test suites run.
 */
const VECTOR_URL = new URL("../../../dotnet/AnointedAutomation.DonationReceipts.Tests/Vectors/receipt-vectors.json", import.meta.url);

function vectors() {
  return JSON.parse(readFileSync(VECTOR_URL, "utf8"));
}

function address(fields) {
  return new PostalAddress({
    line1: fields.line1,
    line2: fields.line2,
    city: fields.city,
    region: fields.region,
    postalCode: fields.postalCode,
    countryCode: fields.countryCode,
  });
}

/**
 * Builds the receipt one vector case names, with its fixed clock date and receipt number.
 */
function build(root, entry) {
  const sharedAddress = address(root.address);
  const organization = new Organization({
    legalName: entry.organization.legalName,
    ein: entry.organization.ein,
    address: sharedAddress,
    isReligiousOrg: entry.organization.isReligiousOrg,
    signerName: entry.organization.signerName,
    signerTitle: entry.organization.signerTitle,
  });
  const donor = new Donor({
    id: entry.donor.id,
    displayName: entry.donor.displayName,
    familyName: entry.donor.familyName,
    address: sharedAddress,
    emails: entry.donor.emails,
    householdId: entry.donor.householdId,
  });
  const gift = new Gift({
    id: entry.gift.id,
    donorId: donor.id,
    date: entry.gift.date,
    kind: entry.gift.kind,
    amountMinor: entry.gift.amountMinor,
    currency: entry.gift.currency,
    description: entry.gift.description,
    nonCashCategory: entry.gift.nonCashCategory,
    fundOrNote: entry.gift.fundOrNote,
    benefits: entry.gift.benefits.map((benefit) => new GiftBenefit(benefit)),
  });

  let issued = 0;
  return ReceiptBuilder.build(organization, donor, gift, {
    texts: StatementTexts.Pub1771,
    clock: new FixedClock({ today: entry.issuedOn }),
    numbering: {
      next() {
        issued += 1;
        if (issued > 1) {
          throw new Error("A vector names one receipt number, so the numbering may only be asked once.");
        }
        return entry.receiptNumber;
      },
    },
    donorFilingDeadline: entry.donorFilingDeadline,
  });
}

/**
 * Proves the vector file carries every case and its expected JSON, so a deleted case cannot pass silently.
 */
test("vectors carry every case and an expected result", () => {
  const root = vectors();

  assert.ok(Array.isArray(root.cases));
  assert.equal(root.cases.length, 7);
  for (const entry of root.cases) {
    assert.equal(typeof entry.expected, "string", `${entry.receiptNumber} has no expected JSON`);
    assert.notEqual(entry.expected.trim(), "");
  }
});

/**
 * Proves every vector produces exactly the JSON the .NET package recorded, byte for byte.
 */
test("each vector produces its expected json", () => {
  const root = vectors();

  for (const entry of root.cases) {
    assert.equal(build(root, entry).toJson(), entry.expected, `vector ${entry.gift.id} produced different JSON`);
  }
});

/**
 * Proves the npm package reads the same shared address the .NET tests read, so the fixture is one file, not two.
 */
test("vectors use the shared address", () => {
  const root = vectors();

  assert.equal(root.address.line1, "1 Example Way");
  assert.equal(root.address.countryCode, "US");
});

/**
 * Proves InMemoryReceiptNumbering pads to six digits like the .NET class, so a caller can mirror the fixture too.
 */
test("receipt numbering pads to six digits", () => {
  const numbering = new InMemoryReceiptNumbering({ prefix: "R-", start: 1 });

  assert.equal(numbering.next(), "R-000001");
  assert.equal(numbering.next(), "R-000002");
});
