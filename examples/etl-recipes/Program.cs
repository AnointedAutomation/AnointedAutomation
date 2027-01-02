// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL.Recipes;

namespace EtlRecipesExample
{
    /// <summary>
    /// Runs every built-in recipe over the synthetic fixtures with preview, exact approval and verified apply,
    /// then compares the written files with the expected outputs and rechecks that a repeat preview gives the same
    /// plan fingerprint.
    /// </summary>
    internal static class Program
    {
        private static readonly string[] RecipeIds =
        {
            "supplier-price-cleanup",
            "contact-dedupe",
            "invoice-payment-reconciliation",
            "monthly-sales-inventory-rollup"
        };

        private static void CompareOutputs(string fixturesDirectory, string outputDirectory, string recipeId, RecipeRun applied)
        {
            foreach (RecipeOutput output in applied.Result.Spec.Outputs)
            {
                string writtenPath = Path.Combine(outputDirectory, recipeId, output.Id + "." + output.Kind);
                string expectedPath = Path.Combine(fixturesDirectory, "expected", recipeId, output.Id + "." + output.Kind);
                if (!File.Exists(writtenPath))
                {
                    throw new InvalidOperationException("The output file was not written: " + writtenPath);
                }

                if (!File.Exists(expectedPath))
                {
                    throw new InvalidOperationException("The expected output file is missing: " + expectedPath);
                }

                string written = File.ReadAllText(writtenPath);
                string expected = File.ReadAllText(expectedPath);
                if (!string.Equals(written, expected, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("The output for '" + recipeId + "/" + output.Id + "' differs from the expected file.");
                }
            }
        }

        private static async Task<int> Main(string[] args)
        {
            if (args.Length != 2)
            {
                await Console.Error.WriteLineAsync("Usage: EtlRecipesExample <fixtures-directory> <output-directory>");
                return 2;
            }

            string fixturesDirectory = Path.GetFullPath(args[0]);
            string outputDirectory = Path.GetFullPath(args[1]);
            string recipesDirectory = Path.Combine(fixturesDirectory, "recipes");
            RecipeLibrary library = RecipeLibrary.Load(recipesDirectory);
            RecipeRunner runner = new RecipeRunner(library);
            for (int index = 0; index < RecipeIds.Length; index++)
            {
                string recipeId = RecipeIds[index];
                RecipeRunRequest request = new RecipeRunRequest(recipeId, outputDirectory: Path.Combine(outputDirectory, recipeId));
                RecipeRun preview = await runner.PreviewAsync(request, CancellationToken.None);
                RecipeApproval approval = new RecipeApproval(preview.Result, "example-operator");
                RecipeRun applied = await runner.ApplyAsync(request, approval, null, CancellationToken.None);
                if (!applied.Verified)
                {
                    throw new InvalidOperationException("The applied run for '" + recipeId + "' was not verified: " + string.Join("; ", applied.VerificationIssues));
                }

                CompareOutputs(fixturesDirectory, outputDirectory, recipeId, applied);
                RecipeRun repeated = await runner.PreviewAsync(request, CancellationToken.None);
                if (!string.Equals(preview.Result.PlanFingerprint, repeated.Result.PlanFingerprint, StringComparison.Ordinal)
                    || !string.Equals(preview.Result.CreateManifest().ManifestHash, repeated.Result.CreateManifest().ManifestHash, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("The repeat preview for '" + recipeId + "' produced a different plan or manifest.");
                }

                await Console.Out.WriteLineAsync(recipeId + ": " + applied.Result.Spec.Outputs.Count + " output(s) match expected; manifest " + applied.Manifest.ManifestHash);
            }

            return 0;
        }
    }
}
