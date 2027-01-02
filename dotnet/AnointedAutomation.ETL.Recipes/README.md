# AnointedAutomation.ETL.Recipes

Jesus is King ✝️

Reusable, versioned business recipe templates for AnointedAutomation.ETL. Each recipe is an editable JSON spec with typed inputs, declared parameters, declared outputs and a built-in implementation. Runs are read-only by default: preview computes the result and counts, dry-run also checks that outputs do not overwrite inputs, and apply needs an exact approval or a bounded grant before it writes and verifies the files against a manifest.

## Installation

```bash
dotnet add package AnointedAutomation.ETL.Recipes
```

- Target framework: `net10.0`
- Dependencies: `AnointedAutomation.ETL`, `AnointedAutomation.DataMapper`, `AnointedAutomation.DataQuality`, `AnointedAutomation.Matching`, `AnointedAutomation.Reporting`, `AnointedAutomation.Reconciliation`, `AnointedAutomation.Logging`

## Quick start

Run the built-in example from a clean checkout. It loads every recipe from `fixtures/etl-recipes/recipes`, previews it, applies it with an exact approval, verifies the manifest, compares every written file with `fixtures/etl-recipes/expected` and checks that a repeat preview gives the same plan and manifest:

```bash
examples/etl-recipes/run.sh
```

The same flow from your own code:

```csharp
using AnointedAutomation.ETL.Recipes;

RecipeLibrary library = RecipeLibrary.Load("fixtures/etl-recipes/recipes");
RecipeRunner runner = new RecipeRunner(library);
RecipeRunRequest request = new RecipeRunRequest(
    "contact-dedupe",
    outputDirectory: "out",
    inputPaths: new Dictionary<string, string> { ["contacts"] = "fixtures/etl-recipes/inputs/contacts.csv" });

RecipeRun preview = await runner.PreviewAsync(request, CancellationToken.None);
// Inspect preview.Result.Counts, preview.Result.Outputs and preview.Result.PlanFingerprint.

RecipeApproval approval = new RecipeApproval(preview.Result, "operator-name");
RecipeRun applied = await runner.ApplyAsync(request, approval, null, CancellationToken.None);
if (!applied.Verified)
{
    throw new InvalidOperationException(string.Join("; ", applied.VerificationIssues));
}
```

Apply also accepts a bounded `RecipeGrant` (approver, expiry, remaining runs and maximum rows) in place of a one-time approval. An approval is tied to the exact recipe hash, input fingerprints, parameter values and resolved input and output paths. A grant is bound to the recipe hash and parameters for incremental runs, so fresh input rows are processed from the saved ids, while the resolved input and output paths stay in scope; a changed recipe, parameter set or path throws `RecipeApprovalException` until it is previewed and approved again.

## Built-in recipes and fixtures

| Recipe | Purpose | Inputs | Outputs |
|---|---|---|---|
| `supplier-price-cleanup` | Normalize supplier prices, quarantine invalid rows and compare catalog references within an inclusive percentage tolerance | `supplier-prices.csv`, `supplier-catalog.csv` | `clean.csv`, `discrepancies.csv`, `quarantine.csv` |
| `contact-dedupe` | Deduplicate contacts by normalized email and phone, keeping the lowest contact id | `contacts.csv` | `unique.csv`, `duplicates.csv`, `quarantine.csv` |
| `invoice-payment-reconciliation` | Match payments to invoices within an inclusive tolerance and balance totals per currency | `invoices.csv`, `payments.csv` | `matched.csv`, `unmatchedInvoices.csv`, `unmatchedPayments.csv`, `totals.csv` |
| `monthly-sales-inventory-rollup` | Roll up valid sales by SKU and currency and compare stock against the reorder level | `sales.csv`, `inventory.csv` | `salesBySku.csv`, `currencyTotals.csv`, `inventory.csv`, `quarantine.csv` |

Each recipe has an editable spec in `fixtures/etl-recipes/recipes/`, synthetic inputs in `fixtures/etl-recipes/inputs/` and expected outputs in `fixtures/etl-recipes/expected/`. `AnointedAutomation.ETL.Recipes.Tests` runs every recipe against those fixtures and checks the counts, key rows, currency totals, error contracts and repeat-run determinism.

## Supported and roadmap

Supported now:

- Read-only preview and dry-run, exact approval and bounded grants, atomic apply with manifest verification.
- Editable JSON recipe specs with validation, content hashes and plan fingerprints.
- Incremental runs skip rows whose sale id is already in the saved state and process only the new rows; a changed recipe or parameter set requires a full preview and apply, while new input rows are picked up from the saved ids.
- Incremental applies write `<output>.incremental.<plan-hash>.<kind>` files beside the full output. Add the rows of `salesBySku` and `currencyTotals` increments to the full output. The `inventory` increment holds the full stock list again, so replace the old inventory file instead of adding to it. Remove stale increment files after a new full run, because the full output then already contains their rows.
- Local CSV and JSON inputs; outputs never overwrite inputs.

Roadmap (not in this package yet):

- Remote or database-backed sources and sinks (use `AnointedAutomation.ETL` adapters for those today).
- A command-line host for recipes.

### Migration from AnointedAutomation.Optimization

`AnointedAutomation.Optimization` utilities are optional preparation and review tools, not a required recipe runtime. Use the `AnointedAutomation.ETL` CSV reader and writer (`CsvRecordReader`, `CsvRecordWriter`) and JSON helpers to read large sources in chunks and shape documents before they enter a JSON input, `FileComparator` and `FileManagement` to review or clean up the files around a run, and `JsonFlattener` / `BsonMap` to flatten documents. Point the recipe at the prepared CSV/JSON files and keep the recipe manifest as the run audit record; the recipe itself handles validation, mapping, quarantining and output writing.

## Migration path

1. Keep the existing process running. No data is changed by preview or dry-run.
2. Copy the closest recipe spec from `fixtures/etl-recipes/recipes/`, point `inputs[].path` at your files (or pass `inputPaths` in `RecipeRunRequest`) and set parameters to match your current rules.
3. Run `PreviewAsync` and compare the counts and rows with the output of the old process. Fix parameters or input mapping until they match.
4. Run `DryRunAsync` to confirm the output paths do not overlap the inputs.
5. Run `ApplyAsync` with an exact `RecipeApproval` (or a bounded `RecipeGrant`) and keep the run manifest as the audit record.
6. For repeated runs, turn on `incremental` with an `incrementalStatePath` so only rows whose sale id is not already saved are processed. A changed recipe or parameter set requires a full preview and apply; new input rows are processed from the saved ids.
7. For larger migrations, use `AnointedAutomation.ETL` `MigrationPlan` and `MigrationEngine`; recipes can share the same source and target adapters and CSV utilities.
