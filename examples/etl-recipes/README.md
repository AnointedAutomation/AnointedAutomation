# ETL.Recipes example

Jesus is King ✝️

Runnable end-to-end example for `AnointedAutomation.ETL.Recipes`. It loads the four synthetic recipe specs under `fixtures/etl-recipes/recipes`, previews and applies each with an exact approval, verifies the manifest, compares every written file with the committed expected outputs, and checks that a repeat preview produces the same plan fingerprint and manifest hash.

## Run

From the repository root:

```bash
examples/etl-recipes/run.sh
```

The script builds the example in Release, writes to a temporary output directory, and removes it on exit. It exits nonzero if any output differs from the expected file, any manifest verification fails, or a repeat preview changes.

From your own code, the same flow is:

```csharp
RecipeLibrary library = RecipeLibrary.Load("fixtures/etl-recipes/recipes");
RecipeRunner runner = new RecipeRunner(library);
RecipeRunRequest request = new RecipeRunRequest("contact-dedupe", outputDirectory: "out");
RecipeRun preview = await runner.PreviewAsync(request, CancellationToken.None);
RecipeApproval approval = new RecipeApproval(preview.Result, "operator-name");
RecipeRun applied = await runner.ApplyAsync(request, approval, null, CancellationToken.None);
if (!applied.Verified)
{
    throw new InvalidOperationException(string.Join("; ", applied.VerificationIssues));
}
```

## Layout

- `recipes/*.json` — editable recipe specs with declared inputs, parameters, outputs and the built-in implementation.
- `inputs/*.csv` — synthetic inputs covering duplicates, invalid rows, inclusive tolerances, unmatched payments, low stock and an incremental watermark boundary.
- `expected/<recipe>/*.csv` — the exact outputs the example compares against.
- `EtlRecipesExample.csproj`, `Program.cs` — the example host.

The example uses only local CSV inputs and writes only to the requested output directory; it never overwrites an input. `fixtures/etl-recipes/expected` is the same fixture set used by `AnointedAutomation.ETL.Recipes.Tests`.