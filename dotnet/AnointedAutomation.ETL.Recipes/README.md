# AnointedAutomation.ETL.Recipes

Jesus is King ✝️

Reusable, versioned business recipe templates for `AnointedAutomation.ETL`. Each recipe is an editable JSON spec with typed inputs, declared parameters, declared outputs and a built-in implementation. Runs are read-only by default: preview computes the result and counts, dry-run also checks that outputs do not overwrite inputs, and apply needs an exact approval or a bounded grant before it writes and verifies the files against a manifest.

## Installation

```bash
dotnet add package AnointedAutomation.ETL.Recipes
```

- Target framework: `net10.0`
- Dependencies: `AnointedAutomation.ETL`, `AnointedAutomation.DataMapper`, `AnointedAutomation.DataQuality`, `AnointedAutomation.Matching`, `AnointedAutomation.Reporting`, `AnointedAutomation.Reconciliation`, `AnointedAutomation.Logging`

## Monthly sales and inventory rollup recipe

`monthly-sales-inventory-rollup` reads two or more sales channel exports (`sales-<channel>`), one stock export per channel (`stock-<channel>`) and a `sku-map` lookup table that maps a channel SKU to one product key by `(channel, sku)`. A SKU without a lookup row maps to its own normalized key. The recipe:

- rolls units sold, revenue, refund units, refunds and net revenue up by month and product key;
- reports stock by month, product key and channel with a `lowStock` flag at or below `lowStockThreshold`;
- flags `missing-from-channel` for a product that has no sales or stock row in a channel, and `stock-disagreement` when channel stock values differ for one product and month;
- quarantines invalid rows with a stable reason code and the offending value;
- keeps the report deterministic, so a repeat run gives identical output;
- on incremental runs, reprocesses the `overlapDays` window before the saved watermark, skips seen `(channel, orderId)` rows, adds a late-arriving order to its already reported month without double counting, and saves the running aggregates with the watermark.

The sample spec is `fixtures/etl-recipes/recipes/monthly-sales-inventory-rollup.json`, with synthetic two-channel inputs in `fixtures/etl-recipes/inputs/` and exact expected outputs in `fixtures/etl-recipes/expected/monthly-sales-inventory-rollup/`.

```csharp
RecipeLibrary library = RecipeLibrary.Load("fixtures/etl-recipes/recipes");
RecipeRunner runner = new RecipeRunner(library);
RecipeRunRequest request = new RecipeRunRequest(
    "monthly-sales-inventory-rollup",
    outputDirectory: "out",
    incremental: true,
    incrementalStatePath: "state/rollup.json");

RecipeRun preview = await runner.PreviewAsync(request, CancellationToken.None);
RecipeApproval approval = new RecipeApproval(preview.Result, "operator-name");
RecipeRun applied = await runner.ApplyAsync(request, approval, null, CancellationToken.None);
```

## Supported and roadmap

Supported now:

- Read-only preview and dry-run, exact approval and bounded grants, atomic apply with manifest verification.
- Editable JSON recipe specs with validation, content hashes and plan fingerprints.
- Incremental runs with a saved watermark, overlap window and opaque recipe state, skipped when the recipe, version or plan changes.
- Local CSV and JSON inputs; outputs never overwrite inputs.

Roadmap (not in this package yet):

- Remote or database-backed sources and sinks (use `AnointedAutomation.ETL` adapters for those today).
- A command-line host for recipes.
- Spreadsheet output targets when the Google Sheets connector is available.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
