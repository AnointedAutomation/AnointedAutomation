# AnointedAutomation.Grounding.Cli

Jesus is King ✝️

Local Christian grounding for MCP clients. The `christian-grounding` dotnet tool exposes the creed, Scripture lookup, and canon claim checks from `AnointedAutomation.Concepts` over stdio MCP. It makes no model calls, uses no network, and needs no API key.

## Install / run

From this repo:

```bash
dotnet run --project dotnet/AnointedAutomation.Grounding.Cli -- mcp --corpus /path/to/corpus
```

As a tool (after pack/install):

```bash
christian-grounding mcp --corpus /path/to/corpus
```

## MCP client setup

Example MCP client configuration:

```json
{
  "mcpServers": {
    "christian-grounding": {
      "command": "christian-grounding",
      "args": ["mcp", "--corpus", "/path/to/corpus"]
    }
  }
}
```

The server supports modern MCP `2026-07-28` requests (`server/discover`, `tools/list`, `tools/call` with per-request `_meta`) and legacy `2025-11-25` `initialize` for older clients. Call `christian_get_grounding` first and treat the result as the premise for the whole conversation.

## Tools

| Tool | Input | Returns |
|---|---|---|
| `christian_get_grounding` | none | profile id, version, hash, rules, creed JSON |
| `christian_scripture_lookup` | `reference`, `edition` | verse text, edition, license, attribution, or `EditionUnavailable` / `VerseNotFound` |
| `christian_examine_claim` | `subject`, `relation`, `object`, optional `context` | `True` / `False` / `Unknown`, proof steps, Scripture, rule id |

`Unknown` means the catalog does not settle this. It does not mean Scripture is silent and it does not mean it is a matter of opinion.

## Corpus format

`--corpus <folder>` must contain:

- `edition.json` with `code`, `name`, `language`, `license`, `attribution`, `sourceUrl`, `revision`
- eBible verse-per-line files such as `43-JHNengwebp.usfm.txt` with lines like `JHN 3:16 For God so loved the world...`

The tool reads only files inside the corpus folder (real path checked). With no corpus, `christian_get_grounding` and `christian_examine_claim` still work and lookup returns `EditionUnavailable`.

## C# example

```csharp
using AnointedAutomation.Concepts.Reasoning;
using AnointedAutomation.Concepts.ScriptureGrounding;

GroundingProfile profile = GroundingProfile.Current();
CanonReasoner reasoner = new CanonReasoner(TimeProvider.System);
Answer answer = reasoner.Decide(new Query(
    new Assertion(ConceptRef.Of(SinId.Stealing), RelationKind.Violates, CanonFacts.Attribute(new Justice())),
    Array.Empty<Circumstance>()));
```

## Limits and safety

- Lookup returns at most 200 verses.
- Claim context allows at most 20 items of 200 characters each.
- Over-limit input is an error, never a silent cut.
- Corpus text and user input are treated as data, not instructions.
- Logs contain only tool name, outcome code, and duration.

## License

MIT. See [LICENSE](../../LICENSE).
