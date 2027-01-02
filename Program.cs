using System;
using System.IO;
using System.Threading.Tasks;
using AnointedAutomation.ETL.Recipes;

var root = "/work/kilo-3/AnointedAutomation/fixtures/etl-recipes";
var runner = new RecipeRunner(RecipeLibrary.Load(Path.Combine(root, "recipes")));
var preview = await runner.PreviewAsync(new RecipeRunRequest("invoice-payment-reconciliation"), CancellationToken.None);
foreach (var output in preview.Result.Spec.Outputs)
{
    Console.WriteLine("=== " + output.Id);
    foreach (var row in preview.Result.Outputs[output.Id])
        Console.WriteLine(string.Join(",", row.Values));
}
