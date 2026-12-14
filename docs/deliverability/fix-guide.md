# Deliverability fix guide

Jesus is King ✝️

Every finding code the deliverability checks can report, with what it means in plain words, why Gmail and Yahoo (or,
for the SMS codes, the US carriers) care, and the record or field to change. You do not need to read an RFC to use this
page. Each entry names the fix and shows a corrected example.

The codes are the same in `AnointedAutomation.Deliverability`, `AnointedAutomation.Deliverability.Cli` and
`@anointedautomation/anointed-deliverability`, so the code in a report always leads to one entry here.

**How to read a finding.** A finding carries the code, a severity (`error`, `warning` or `info`), one sentence, the raw
evidence it is about, and the RFC or page that states the rule. Fix `error` first. A `warning` says mail still goes out
but loses trust or a good practice. An `info` is for your records.

**Changes take time.** DNS changes can take up to 48 hours to appear. Run the check again after that, not straight
away.

**Placeholders.** `example.org` is the sending domain in every example. Replace it with your own domain, and keep the
selector, key and URL values your mail team already uses.

## Email authentication checks

## SPF

SPF is one TXT record at the domain that lists the servers allowed to send mail for it.

### spf.missing

**What it means:** The domain has no SPF record, so a receiver cannot tell which servers may send its mail.
**Why Gmail and Yahoo care:** Bulk senders must publish SPF. Without it, mail fails the sender requirement and is
filtered or rejected.
**Fix:** Publish one TXT record with the hosts that send your mail:

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org -all"
```

### spf.multiple-records

**What it means:** The domain publishes more than one SPF record. Receivers treat this as a permanent error.
**Why Gmail and Yahoo care:** Two records give two different answers, so the receiver cannot authenticate the mail.
**Fix:** Merge the two records into one and keep every sender in that one record:

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org include:mail.example.net -all"
```

### spf.syntax

**What it means:** A part of the record is not valid SPF, so receivers cannot read it. The evidence names the bad part.
**Why Gmail and Yahoo care:** A record that does not parse counts as no record at all.
**Fix:** Correct the named part and keep only real mechanisms (`include`, `a`, `mx`, `ip4`, `ip6`, `all`):

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org ip4:192.0.2.0/24 -all"
```

### spf.ptr-used

**What it means:** The record uses the `ptr` mechanism, which asks the receiver to look the sending host up backwards.
**Why Gmail and Yahoo care:** `ptr` is slow and unreliable, and the SPF standard discourages it, so lookups time out.
**Fix:** Replace `ptr` with the named ranges or includes your mail provider publishes:

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org ip4:192.0.2.0/24 -all"
```

### spf.include-loop

**What it means:** An `include` or `redirect` points back to a domain already in the chain.
**Why Gmail and Yahoo care:** The loop never ends, so the check times out and the mail counts as unauthenticated.
**Fix:** Remove the include that points back, or ask that provider to fix its own record:

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org -all"
```

### spf.include-missing

**What it means:** An `include:` names a domain that publishes no SPF record.
**Why Gmail and Yahoo care:** Each include that answers nothing uses up one of the ten allowed lookups and authorizes
no sender.
**Fix:** Remove the include, or point it at a domain that publishes a record:

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org -all"
```

### spf.too-many-lookups

**What it means:** The record needs more than ten DNS lookups to evaluate.
**Why Gmail and Yahoo care:** Over the limit, receivers give a permanent error and stop evaluating the record.
**Fix:** Flatten the tree: replace nested includes with the addresses they resolve to, and keep the total at or under
ten:

```dns
example.org. 3600 IN TXT "v=spf1 ip4:192.0.2.0/24 ip4:198.51.100.0/24 -all"
```

### spf.too-many-void-lookups

**What it means:** More than two lookups answered "no such name" or "no data".
**Why Gmail and Yahoo care:** Over the limit, receivers stop evaluating the record, so good senders are lost.
**Fix:** Remove the includes or `mx` names that no longer answer:

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org -all"
```

### spf.too-many-mx-hosts

**What it means:** An `mx` term names more than ten hosts, so one mechanism needs more than ten lookups.
**Why Gmail and Yahoo care:** It pushes the record over the lookup limit, which is a permanent error.
**Fix:** Replace the `mx` term with an include or explicit ranges:

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org -all"
```

### spf.all-pass

**What it means:** The record ends with `+all` or a bare `all`, which allows every server on the internet to send as
your domain.
**Why Gmail and Yahoo care:** Spoofing becomes trivial, so receivers treat such mail as abuse.
**Fix:** End the record with `-all` (or `~all` while you finish the migration):

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org -all"
```

### spf.all-neutral

**What it means:** The record ends with `?all`, which gives the receiver no verdict for unlisted senders.
**Why Gmail and Yahoo care:** A neutral result adds no trust and gives phishers the same standing as your mail.
**Fix:** Use `-all`:

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org -all"
```

### spf.all-softfail

**What it means:** The record ends with `~all`, which marks unlisted senders as a soft failure.
**Why Gmail and Yahoo care:** It is acceptable, but `-all` gives a full pass for your listed senders and a hard fail
for everyone else.
**Fix:** Move to `-all` once every sender is listed:

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org -all"
```

### spf.no-all

**What it means:** The record has no `all` term and no `redirect`, so the receiver gets no default verdict.
**Why Gmail and Yahoo care:** Unlisted senders are not rejected, so the record does not stop spoofing.
**Fix:** Add `-all` at the end:

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org -all"
```

### spf.redirect-ignored

**What it means:** The record has both an `all` and a `redirect`. The redirect is ignored.
**Why Gmail and Yahoo care:** The sender list in the redirect target never applies, so some of your mail fails.
**Fix:** Keep one of the two: remove the `all`, or remove the redirect and copy its senders in:

```dns
example.org. 3600 IN TXT "v=spf1 redirect=_spf.example.org"
```

### spf.macros-not-evaluated

**What it means:** The record uses a macro such as `%{d}`. This check reads the syntax only and does not expand it.
**Why Gmail and Yahoo care:** Receivers do expand macros, so the real result can differ from this report.
**Fix:** Prefer a literal list, or confirm the macro yourself:

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org -all"
```

### spf.dns-error

**What it means:** A DNS lookup inside the record timed out or failed, so that branch was not followed.
**Why Gmail and Yahoo care:** Receivers may see the same failure and treat the mail as unauthenticated.
**Fix:** Run the check again, then fix the include that does not answer:

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org -all"
```

### spf.record-large

**What it means:** The record is longer than 450 bytes.
**Why Gmail and Yahoo care:** Large records are truncated by some resolvers, so part of the sender list is lost.
**Fix:** Split long lists into an include, or flatten to ranges:

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org -all"
```

### spf.lookup-traversal-capped

**What it means:** The walk stopped after 50 lookups, so the counts in the report are a lower bound.
**Why Gmail and Yahoo care:** The real tree is larger than the report shows, and may already be over the limit.
**Fix:** Reduce the tree until the walk completes:

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org -all"
```

### spf.ranges-truncated

**What it means:** The record authorizes more than 500 ranges, so the list in the report is cut short.
**Why Gmail and Yahoo care:** A very large authorization set is a sign of a flattened tree that no longer matches the
senders.
**Fix:** Replace the long range list with one include per provider:

```dns
example.org. 3600 IN TXT "v=spf1 include:_spf.example.org -all"
```

## DKIM

DKIM puts a public key in DNS at `<selector>._domainkey.<domain>` and signs every message with the private half.

### dkim.none-found

**What it means:** None of the selectors that were checked has a key record.
**Why Gmail and Yahoo care:** Without a key, receivers cannot verify a signature, so the mail fails the DKIM
requirement.
**Fix:** Publish the key your provider gave you, or pass the selector you really sign with:

```dns
s1._domainkey.example.org. 3600 IN TXT "v=DKIM1; k=rsa; p=MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA..."
```

### dkim.selector-missing

**What it means:** A selector you named has no key record.
**Why Gmail and Yahoo care:** A signature made with that selector cannot be verified, so it counts as unsigned.
**Fix:** Publish the key at the selector name, or stop passing it:

```dns
s1._domainkey.example.org. 3600 IN TXT "v=DKIM1; k=rsa; p=MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA..."
```

### dkim.cname-chain-too-long

**What it means:** The selector name points through more than eight aliases, so no key was read.
**Why Gmail and Yahoo care:** Receivers stop following the chain too, so the signature cannot be verified.
**Fix:** Point the selector at the key record in one or two hops:

```dns
s1._domainkey.example.org. 3600 IN CNAME s1.domainkey.example.net.
```

### dkim.syntax

**What it means:** The key record is not a valid tag list: a tag repeats, `v` is not first, `p=` is missing, or the key
is not valid base64.
**Why Gmail and Yahoo care:** A record that does not parse is treated as no key.
**Fix:** Copy the exact record from your provider, starting with `v=DKIM1` and ending with the full `p=` value:

```dns
s1._domainkey.example.org. 3600 IN TXT "v=DKIM1; k=rsa; p=MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA..."
```

### dkim.key-type

**What it means:** The `k=` tag is neither `rsa` nor `ed25519`.
**Why Gmail and Yahoo care:** Receivers cannot use an unknown key type, so the signature fails.
**Fix:** Use one of the two allowed types:

```dns
s1._domainkey.example.org. 3600 IN TXT "v=DKIM1; k=rsa; p=MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA..."
```

### dkim.key-too-short

**What it means:** The RSA key is under 1024 bits.
**Why Gmail and Yahoo care:** Receivers reject signatures made with a key that weak.
**Fix:** Rotate to a 2048-bit key in your mail provider and publish the new record:

```dns
s1._domainkey.example.org. 3600 IN TXT "v=DKIM1; k=rsa; p=MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA..."
```

### dkim.key-short

**What it means:** The RSA key is under 2048 bits. It works, but it is below the recommended size.
**Why Gmail and Yahoo care:** 2048 bits is the size Google and Yahoo recommend, and a longer key is harder to forge.
**Fix:** Ask your provider for a 2048-bit key and publish the new record:

```dns
s1._domainkey.example.org. 3600 IN TXT "v=DKIM1; k=rsa; p=MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA..."
```

### dkim.key-revoked

**What it means:** The `p=` tag is empty, which revokes the key on purpose.
**Why Gmail and Yahoo care:** Every message signed with that selector fails, so it counts as unsigned mail.
**Fix:** Publish the real public key, or delete the record if the selector is retired:

```dns
s1._domainkey.example.org. 3600 IN TXT "v=DKIM1; k=rsa; p=MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA..."
```

### dkim.test-mode

**What it means:** The key carries `t=y`, which marks it as a test key.
**Why Gmail and Yahoo care:** Receivers may treat mail signed with a test key as unsigned.
**Fix:** Remove the `t=y` tag from the production key:

```dns
s1._domainkey.example.org. 3600 IN TXT "v=DKIM1; k=rsa; p=MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA..."
```

### dkim.sha1-only

**What it means:** The record allows only the SHA-1 hash, which newer standards deprecate.
**Why Gmail and Yahoo care:** SHA-1 is weak, so a signature that uses it carries less trust.
**Fix:** Allow SHA-256 in the `h=` tag, or remove `h=` so both are allowed:

```dns
s1._domainkey.example.org. 3600 IN TXT "v=DKIM1; k=rsa; h=sha256; p=MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA..."
```

### dkim.dns-error

**What it means:** The TXT query timed out or failed, so the selector was not checked.
**Why Gmail and Yahoo care:** Receivers may see the same failure and fail the signature check.
**Fix:** Run the check again from another network, then fix the alias or name server that does not answer:

```dns
s1._domainkey.example.org. 3600 IN TXT "v=DKIM1; k=rsa; p=MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA..."
```

## DMARC

DMARC is one TXT record at `_dmarc.<domain>`. It tells receivers what to do when SPF or DKIM does not align with the
From domain, and where to send reports.

### dmarc.missing

**What it means:** Neither the domain nor its organizational domain publishes a DMARC record.
**Why Gmail and Yahoo care:** Bulk senders must publish DMARC. Without it, mail is limited or rejected.
**Fix:** Publish a record that starts in monitor mode:

```dns
_dmarc.example.org. 3600 IN TXT "v=DMARC1; p=none; rua=mailto:dmarc@example.org"
```

### dmarc.multiple-records

**What it means:** More than one DMARC record exists at one name, so the policy is undefined.
**Why Gmail and Yahoo care:** Receivers ignore all of them, which counts as no DMARC.
**Fix:** Keep one record and delete the others:

```dns
_dmarc.example.org. 3600 IN TXT "v=DMARC1; p=quarantine; rua=mailto:dmarc@example.org"
```

### dmarc.syntax

**What it means:** The record breaks the tag order or grammar: `v=DMARC1` is not first, `p` is not second, a part is not
`tag=value`, or `pct` is not a number from 0 to 100.
**Why Gmail and Yahoo care:** A record that does not parse is treated as no record.
**Fix:** Put `v` first and `p` second, then the other tags:

```dns
_dmarc.example.org. 3600 IN TXT "v=DMARC1; p=quarantine; pct=100; rua=mailto:dmarc@example.org"
```

### dmarc.policy-invalid

**What it means:** The `p` tag is missing, or `p` or `sp` is not `none`, `quarantine` or `reject`.
**Why Gmail and Yahoo care:** A receiver with no valid policy cannot act on a failed message.
**Fix:** Use one of the three allowed values:

```dns
_dmarc.example.org. 3600 IN TXT "v=DMARC1; p=quarantine; rua=mailto:dmarc@example.org"
```

### dmarc.policy-none

**What it means:** The policy is `p=none`, so failed mail is only reported, never blocked.
**Why Gmail and Yahoo care:** `p=none` meets the minimum, but it protects nobody from spoofing.
**Fix:** Move to `quarantine`, then `reject`, once your reports are clean:

```dns
_dmarc.example.org. 3600 IN TXT "v=DMARC1; p=quarantine; rua=mailto:dmarc@example.org"
```

### dmarc.pct-partial

**What it means:** `pct` is below 100, so the policy applies to only part of the mail.
**Why Gmail and Yahoo care:** The rest of the mail is monitored only, so spoofed mail can still arrive.
**Fix:** Raise `pct` to 100 when the reports show no breakage:

```dns
_dmarc.example.org. 3600 IN TXT "v=DMARC1; p=quarantine; pct=100; rua=mailto:dmarc@example.org"
```

### dmarc.subdomain-weaker

**What it means:** The subdomain policy `sp` is weaker than the main policy `p`.
**Why Gmail and Yahoo care:** An attacker can spoof a subdomain and reach the inbox.
**Fix:** Match `sp` to `p`, or remove `sp` so `p` applies:

```dns
_dmarc.example.org. 3600 IN TXT "v=DMARC1; p=reject; sp=reject; rua=mailto:dmarc@example.org"
```

### dmarc.no-rua

**What it means:** The record names no `rua`, so no aggregate reports reach you.
**Why Gmail and Yahoo care:** Without reports you cannot see who sends as your domain, which the move to a strict
policy needs.
**Fix:** Add an address you control:

```dns
_dmarc.example.org. 3600 IN TXT "v=DMARC1; p=quarantine; rua=mailto:dmarc@example.org"
```

### dmarc.report-uri-scheme

**What it means:** A `rua` or `ruf` address is not `mailto:` or `https:`.
**Why Gmail and Yahoo care:** A receiver cannot send reports to an address it does not understand, and may reject the
whole record.
**Fix:** Use `mailto:` or `https:` for every report address:

```dns
_dmarc.example.org. 3600 IN TXT "v=DMARC1; p=quarantine; rua=mailto:dmarc@example.org"
```

### dmarc.report-uri-unauthorized

**What it means:** An outside `mailto:` report address has no authorization record at the receiving domain.
**Why Gmail and Yahoo care:** Receivers refuse to send reports to an address that did not agree, so you stay blind.
**Fix:** Ask the report host for the authorization record, or publish it yourself if you own both domains:

```dns
example.org._report._dmarc.reports.example.net. 3600 IN TXT "v=DMARC1"
```

### dmarc.alignment-invalid

**What it means:** `adkim` or `aspf` is neither `r` (relaxed) nor `s` (strict).
**Why Gmail and Yahoo care:** A receiver cannot apply an unknown alignment mode, so the result is unreliable.
**Fix:** Use `r` or `s`:

```dns
_dmarc.example.org. 3600 IN TXT "v=DMARC1; p=quarantine; adkim=r; aspf=r; rua=mailto:dmarc@example.org"
```

### dmarc.dns-error

**What it means:** The TXT lookup timed out or failed, so the policy is undetermined.
**Why Gmail and Yahoo care:** Receivers that hit the same failure fall back to no policy.
**Fix:** Run the check again, then fix the name server or alias that does not answer:

```dns
_dmarc.example.org. 3600 IN TXT "v=DMARC1; p=quarantine; rua=mailto:dmarc@example.org"
```

## Unsubscribe headers

Marketing mail needs an unsubscribe header that a mail app can act on in one click.

### unsub.missing

**What it means:** The message has no `List-Unsubscribe` header.
**Why Gmail and Yahoo care:** Marketing mail from a bulk sender must let the reader unsubscribe in one click.
**Fix:** Add the header to every marketing message:

```text
List-Unsubscribe: <https://example.org/unsubscribe?token=123>
List-Unsubscribe-Post: List-Unsubscribe=One-Click
```

### unsub.duplicate-header

**What it means:** More than one `List-Unsubscribe` header is present.
**Why Gmail and Yahoo care:** The recipient's app cannot tell which one to use, so the button may not work.
**Fix:** Send one header, with every URI inside it:

```text
List-Unsubscribe: <https://example.org/unsubscribe?token=123>
```

### unsub.syntax

**What it means:** The header has text outside the `<URI>` entries.
**Why Gmail and Yahoo care:** A header that does not parse gives the reader no working unsubscribe link.
**Fix:** Keep only bracketed URIs:

```text
List-Unsubscribe: <https://example.org/unsubscribe?token=123>
```

### unsub.no-https

**What it means:** The header has no `https:` address, so a one-click unsubscribe is impossible.
**Why Gmail and Yahoo care:** Gmail and Yahoo require an HTTPS address for the one-click button.
**Fix:** Add an HTTPS address:

```text
List-Unsubscribe: <https://example.org/unsubscribe?token=123>
```

### unsub.http-uri

**What it means:** An unsubscribe address uses plain `http:`.
**Why Gmail and Yahoo care:** The link and the token travel unencrypted, so anyone on the path can unsubscribe someone
else.
**Fix:** Move the endpoint to HTTPS:

```text
List-Unsubscribe: <https://example.org/unsubscribe?token=123>
```

### unsub.multiple-https

**What it means:** More than one HTTPS address is in the header. A client uses the first.
**Why Gmail and Yahoo care:** A second address is dead weight, and the reader may land on the wrong page.
**Fix:** Keep the one address you want the reader to use:

```text
List-Unsubscribe: <https://example.org/unsubscribe?token=123>
```

### unsub.no-post-header

**What it means:** The message has no `List-Unsubscribe-Post` header.
**Why Gmail and Yahoo care:** One-click unsubscribe needs that header. Without it, the reader must open a page.
**Fix:** Add the exact value:

```text
List-Unsubscribe-Post: List-Unsubscribe=One-Click
```

### unsub.post-value

**What it means:** The post value is not exactly `List-Unsubscribe=One-Click`. The value is case-sensitive.
**Why Gmail and Yahoo care:** A receiver that does not read the exact value will not offer the button.
**Fix:** Copy the value exactly:

```text
List-Unsubscribe-Post: List-Unsubscribe=One-Click
```

### unsub.no-dkim-signature

**What it means:** The message has no `DKIM-Signature` header.
**Why Gmail and Yahoo care:** One-click unsubscribe must be protected by a signature, so a third party cannot post it.
**Fix:** Sign every marketing message with DKIM:

```text
DKIM-Signature: v=1; a=rsa-sha256; d=example.org; s=s1; h=from:to:subject:list-unsubscribe:list-unsubscribe-post;
```

### unsub.not-signed

**What it means:** The signature does not list both unsubscribe headers in `h=`.
**Why Gmail and Yahoo care:** Anyone can change an unsigned header, so the receiver will not trust the button.
**Fix:** Add both header names to `h=` when you sign:

```text
DKIM-Signature: v=1; a=rsa-sha256; d=example.org; s=s1; h=from:to:subject:list-unsubscribe:list-unsubscribe-post;
```

### unsub.signature-not-verified

**What it means:** A signature covers both headers, but this check does not verify the signature.
**Why Gmail and Yahoo care:** Nothing to fix here. The receiver does the verification.
**Fix:** Keep signing with the selector and key your check already passes:

```text
DKIM-Signature: v=1; a=rsa-sha256; d=example.org; s=s1; h=from:to:subject:list-unsubscribe:list-unsubscribe-post;
```

## 10DLC SMS campaign checks

These codes come from a US A2P 10DLC campaign registration draft, not from DNS. The "why" names the carriers because
they, not Gmail and Yahoo, approve the campaign.

### campaign.use-case-missing

**What it means:** The draft names no campaign use case.
**Why the carriers care:** A campaign cannot be registered without a use case, so the messages cannot be sent.
**Fix:** Name one of the registry's use cases:

```json
{ "useCase": "Marketing" }
```

### campaign.description-vague

**What it means:** The description is too short, or it never names the brand.
**Why the carriers care:** The registry rejects a description that does not say who sends the messages and why.
**Fix:** Say who sends the messages and what they are about:

```json
{ "description": "Example Org sends weekly order updates to customers who asked for them." }
```

### campaign.samples-too-few

**What it means:** The draft has fewer sample messages than the registry requires.
**Why the carriers care:** The registry reviews real samples before it approves the campaign.
**Fix:** Supply at least two sample messages:

```json
{ "samples": ["Example Org: your order 1042 ships today. Reply STOP to opt out.", "Example Org: order 1043 is out for delivery. Reply STOP to opt out."] }
```

### campaign.samples-too-many

**What it means:** The draft has more sample messages than the registry accepts.
**Why the carriers care:** Extra samples slow the review, and the form may be refused.
**Fix:** Keep two to five samples:

```json
{ "samples": ["Example Org: your order 1042 ships today. Reply STOP to opt out."] }
```

### campaign.sample-missing-brand

**What it means:** A sample message never names the brand.
**Why the carriers care:** The reader must know who sent the message, so the carriers require the brand in each sample.
**Fix:** Put the brand name at the start of each sample:

```json
{ "samples": ["Example Org: your order 1042 ships today. Reply STOP to opt out."] }
```

### campaign.sample-missing-opt-out

**What it means:** No sample message tells the reader how to stop the messages.
**Why the carriers care:** Every campaign must offer an opt-out, and the carriers check the samples for it.
**Fix:** End each sample with the opt-out instruction:

```json
{ "samples": ["Example Org: your order 1042 ships today. Reply STOP to opt out."] }
```

### campaign.public-shortener

**What it means:** A sample message links through a public link shortener.
**Why the carriers care:** Shorteners hide the real address and attract spam, so the carriers reject them.
**Fix:** Use a link on your own domain:

```json
{ "samples": ["Example Org: see https://example.org/orders/1042. Reply STOP to opt out."] }
```

### campaign.sample-use-case-mismatch

**What it means:** A sample reads like marketing, but the use case is not marketing.
**Why the carriers care:** The campaign is approved for one use case, and a mismatched message breaks the registration.
**Fix:** Match the samples to the use case, or register the marketing use case:

```json
{ "useCase": "Marketing", "samples": ["Example Org: 20% off this week only. Reply STOP to opt out."] }
```

### campaign.links-undeclared

**What it means:** The draft says its messages contain no links, but a sample has one.
**Why the carriers care:** The registry checks the declaration against the samples and rejects a mismatch.
**Fix:** Set the link flag to match the samples:

```json
{ "containsLinks": true, "samples": ["Example Org: see https://example.org/orders/1042. Reply STOP to opt out."] }
```

### campaign.links-not-in-samples

**What it means:** The draft says its messages contain links, but no sample has one.
**Why the carriers care:** The registry needs a real sample of the link, or the declaration is unproven.
**Fix:** Add a sample with the link, or set the flag to false:

```json
{ "containsLinks": true, "samples": ["Example Org: see https://example.org/orders/1042. Reply STOP to opt out."] }
```

### campaign.opt-in-unproven

**What it means:** The opt-in is verbal or other with no written evidence, or no method is named.
**Why the carriers care:** The carriers require a consent record they can inspect for every number.
**Fix:** Name the method and attach the evidence, such as the form wording:

```json
{ "optIn": { "method": "WebForm", "evidence": "Checkbox on https://example.org/checkout: Text me order updates. Msg and data rates may apply." } }
```

### campaign.opt-out-keywords

**What it means:** The opt-out keywords do not include STOP.
**Why the carriers care:** STOP is the keyword every carrier honors, so a campaign without it is rejected.
**Fix:** Include STOP, and the usual helpers:

```json
{ "optOutKeywords": ["STOP", "STOPALL", "UNSUBSCRIBE", "CANCEL"] }
```

### campaign.help-missing

**What it means:** The help keywords lack HELP, or the help response is missing or never names the brand.
**Why the carriers care:** The reader must be able to ask for help and get a named answer.
**Fix:** Add HELP and a response that names the brand:

```json
{ "helpKeywords": ["HELP"], "helpResponse": "Example Org support: help@example.org. Msg and data rates may apply. Reply STOP to opt out." }
```

### campaign.frequency-missing

**What it means:** The draft states no message frequency.
**Why the carriers care:** The registry requires the expected message count, and the form is rejected without it.
**Fix:** State the frequency, for example messages per month:

```json
{ "frequency": "Up to 4 messages per month." }
```

### campaign.privacy-missing

**What it means:** The draft has no privacy policy URL.
**Why the carriers care:** The registry requires a public policy that covers the SMS data.
**Fix:** Add the URL of your published policy:

```json
{ "privacyPolicyUrl": "https://example.org/privacy" }
```

### campaign.url-not-https

**What it means:** The privacy, terms or opt-in URL does not use HTTPS.
**Why the carriers care:** The registry refuses a plain HTTP link, because the reader's data would travel unencrypted.
**Fix:** Use the HTTPS address:

```json
{ "privacyPolicyUrl": "https://example.org/privacy" }
```

### campaign.privacy-no-sms-statement

**What it means:** The supplied policy text has no statement that SMS data is not shared or sold.
**Why the carriers care:** The registry looks for that statement before it approves the campaign.
**Fix:** Add the statement to the policy text:

```text
We do not share or sell your mobile phone number or SMS opt-in data with any third party.
```

### campaign.privacy-text-not-supplied

**What it means:** No policy text was supplied, so the SMS statement was not checked.
**Why the carriers care:** Nothing is wrong yet, but the registry will look at the page itself.
**Fix:** Paste the policy text so the check can read it:

```json
{ "privacyPolicyText": "We do not share or sell your mobile phone number or SMS opt-in data with any third party." }
```

### campaign.terms-missing

**What it means:** The draft has no terms of service URL.
**Why the carriers care:** The registry asks for the terms the reader agrees to.
**Fix:** Add the URL of your published terms:

```json
{ "termsUrl": "https://example.org/terms" }
```

### campaign.charity-needs-ein

**What it means:** The Charity use case has no EIN.
**Why the carriers care:** A charity campaign must show its registration number before it is approved.
**Fix:** Add the EIN:

```json
{ "useCase": "Charity", "ein": "12-3456789" }
```

### campaign.prohibited-content

**What it means:** The draft flags sex, hate, alcohol, firearms or tobacco content.
**Why the carriers care:** Those categories are not allowed on 10DLC, so the campaign cannot be approved.
**Fix:** Remove the prohibited content, or move the campaign off 10DLC:

```json
{ "prohibitedContent": false }
```

### campaign.age-gated

**What it means:** The draft flags age-gated content.
**Why the carriers care:** Age-gated campaigns face extra review and may be refused.
**Fix:** Set the flag only when the content really is age-gated, and expect a longer review:

```json
{ "ageGated": true }
```

## Codes outside the SPF, DKIM, DMARC, unsubscribe and 10DLC tables

The two checks below report four more codes. They are listed here so no code is missing from this page.

| Code | Meaning | Fix |
|---|---|---|
| `ptr.missing` | A sending IP has no reverse DNS name. | Ask the hosting provider to set a PTR record that names your mail host, such as `mail.example.org`. |
| `ptr.not-forward-confirmed` | The reverse name does not point back to the same IP. | Make the A or AAAA record of the PTR name the same address, for example `mail.example.org. 3600 IN A 192.0.2.10`. |
| `readiness.requirement-failed` | A Gmail or Yahoo requirement failed, so the score is capped at 69. | Fix the finding named in the evidence, such as `gmail:dmarc-published`. |
| `readiness.not-assessed` | A requirement got no input, so it is not counted as a pass. | Supply the missing input, such as `--spam-rate` or `--sender-ip`. |

## Where the rules come from

- RFC 7208, SPF: https://www.rfc-editor.org/rfc/rfc7208
- RFC 6376, DKIM: https://www.rfc-editor.org/rfc/rfc6376 and RFC 8301: https://www.rfc-editor.org/rfc/rfc8301
- RFC 7489, DMARC: https://www.rfc-editor.org/rfc/rfc7489
- RFC 2369 and RFC 8058, `List-Unsubscribe` and one-click: https://www.rfc-editor.org/rfc/rfc2369 and
  https://www.rfc-editor.org/rfc/rfc8058
- Google, Email sender guidelines: https://support.google.com/a/answer/81126
- Yahoo Sender Hub, best practices: https://senders.yahooinc.com/best-practices
- The Campaign Registry: https://www.campaignregistry.com/

Re-check each source before you rely on it. Sender rules change.
