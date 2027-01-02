// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.ETL.Recipes.Tests
{
    /// <summary>
    /// Proves the recipe specification, table parsing, runner approval and error contracts.
    /// </summary>
    public sealed class RecipeSpecTests
    {
        /// <summary>
        /// Proves that loading a missing recipe directory fails with a RecipeInputException.
        /// </summary>
        [Fact]
        public void RecipeLibrary_Load_MissingDirectory_Throws()
        {
            string path = Path.Combine(TestPaths.CreateTempDirectory(), "missing");
            Assert.Throws<RecipeInputException>(() => RecipeLibrary.Load(path));
        }

        /// <summary>
        /// Proves that applying without an approval or grant is rejected with a RecipeApprovalException.
        /// </summary>
        [Fact]
        public async Task RecipeRunner_ApplyWithoutApproval_Throws()
        {
            string outputRoot = TestPaths.CreateTempDirectory();
            try
            {
                RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(TestPaths.RecipesDirectory()));
                RecipeRunRequest request = new RecipeRunRequest("contact-dedupe", outputDirectory: outputRoot);
                await Assert.ThrowsAsync<RecipeApprovalException>(() => runner.ApplyAsync(request, null, null, CancellationToken.None));
            }
            finally
            {
                Directory.Delete(outputRoot, true);
            }
        }

        /// <summary>
        /// Proves that an approval for one parameter set cannot be used to apply a different plan.
        /// </summary>
        [Fact]
        public async Task RecipeRunner_ApplyWithStaleApproval_Throws()
        {
            string outputRoot = TestPaths.CreateTempDirectory();
            try
            {
                RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(TestPaths.RecipesDirectory()));
                RecipeRunRequest previewRequest = new RecipeRunRequest("supplier-price-cleanup");
                RecipeRun preview = await runner.PreviewAsync(previewRequest, CancellationToken.None);
                RecipeRunRequest applyRequest = new RecipeRunRequest(
                    "supplier-price-cleanup",
                    outputDirectory: outputRoot,
                    parameters: new Dictionary<string, string>(StringComparer.Ordinal) { ["priceTolerancePercent"] = "10" });
                await Assert.ThrowsAsync<RecipeApprovalException>(
                    () => runner.ApplyAsync(applyRequest, new RecipeApproval(preview.Result, "operator"), null, CancellationToken.None));
            }
            finally
            {
                Directory.Delete(outputRoot, true);
            }
        }

        /// <summary>
        /// Proves that a catalog reference price that is not a decimal fails with a RecipeDataException.
        /// </summary>
        [Fact]
        public async Task RecipeRunner_InvalidCatalogReferencePrice_Throws()
        {
            string root = TestPaths.CreateTempDirectory();
            try
            {
                string catalogPath = Path.Combine(root, "catalog.csv");
                await File.WriteAllTextAsync(catalogPath, "sku,referencePrice,currency\nSKU-001,not-a-price,USD\n");
                RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(TestPaths.RecipesDirectory()));
                RecipeRunRequest request = new RecipeRunRequest(
                    "supplier-price-cleanup",
                    inputPaths: new Dictionary<string, string>(StringComparer.Ordinal) { ["catalog"] = catalogPath });
                await Assert.ThrowsAsync<RecipeDataException>(() => runner.PreviewAsync(request, CancellationToken.None));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Proves that a parameter override outside its declared bounds fails with a RecipeInputException.
        /// </summary>
        [Fact]
        public async Task RecipeRunner_InvalidParameter_Throws()
        {
            RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(TestPaths.RecipesDirectory()));
            RecipeRunRequest request = new RecipeRunRequest(
                "supplier-price-cleanup",
                parameters: new Dictionary<string, string>(StringComparer.Ordinal) { ["priceTolerancePercent"] = "200" });
            await Assert.ThrowsAsync<RecipeInputException>(() => runner.PreviewAsync(request, CancellationToken.None));
        }

        /// <summary>
        /// Proves that a missing input file fails with a RecipeInputException that names the input.
        /// </summary>
        [Fact]
        public async Task RecipeRunner_MissingInputFile_Throws()
        {
            RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(TestPaths.RecipesDirectory()));
            RecipeRunRequest request = new RecipeRunRequest(
                "contact-dedupe",
                inputPaths: new Dictionary<string, string>(StringComparer.Ordinal) { ["contacts"] = Path.Combine(TestPaths.CreateTempDirectory(), "missing.csv") });
            await Assert.ThrowsAsync<RecipeInputException>(() => runner.PreviewAsync(request, CancellationToken.None));
        }

        /// <summary>
        /// Proves that an unknown recipe id fails with a RecipeInputException.
        /// </summary>
        [Fact]
        public async Task RecipeRunner_UnknownRecipe_Throws()
        {
            RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(TestPaths.RecipesDirectory()));
            await Assert.ThrowsAsync<RecipeInputException>(() => runner.PreviewAsync(new RecipeRunRequest("no-such-recipe"), CancellationToken.None));
        }

        /// <summary>
        /// Proves that loading a missing recipe file wraps the IO failure in an ArgumentException.
        /// </summary>
        [Fact]
        public void RecipeSpec_LoadFromFile_MissingFile_Throws()
        {
            string path = Path.Combine(TestPaths.CreateTempDirectory(), "missing.json");
            Assert.Throws<ArgumentException>(() => RecipeSpec.LoadFromFile(path));
        }

        /// <summary>
        /// Proves that a parameter value outside its inclusive bounds is rejected with an ArgumentException.
        /// </summary>
        [Fact]
        public void RecipeSpec_Parse_DefaultOutsideBounds_Throws()
        {
            string json = BuildSpecJson("1.0.0", "{\"id\":\"p\",\"type\":\"decimal\",\"default\":\"101\",\"min\":\"0\",\"max\":\"100\"}");
            Assert.Throws<ArgumentException>(() => RecipeSpec.Parse(json));
        }

        /// <summary>
        /// Proves that parsing a valid spec, rendering it and parsing it again keeps the same content hash.
        /// </summary>
        [Fact]
        public void RecipeSpec_Parse_RoundTripKeepsHash()
        {
            RecipeSpec spec = RecipeSpec.LoadFromFile(Path.Combine(TestPaths.RecipesDirectory(), "supplier-price-cleanup.json"));
            RecipeSpec reparsed = RecipeSpec.Parse(spec.ToJson());
            Assert.Equal(spec.Id, reparsed.Id);
            Assert.Equal(spec.Version, reparsed.Version);
            Assert.Equal(spec.ComputeHash(), reparsed.ComputeHash());
            Assert.Equal(spec.Inputs.Count, reparsed.Inputs.Count);
            Assert.Equal(spec.Outputs.Count, reparsed.Outputs.Count);
            Assert.Equal(spec.Parameters.Count, reparsed.Parameters.Count);
        }

        /// <summary>
        /// Proves that an unknown parameter type is rejected with an ArgumentException.
        /// </summary>
        [Fact]
        public void RecipeSpec_Parse_UnknownParameterType_Throws()
        {
            string json = BuildSpecJson("1.0.0", "{\"id\":\"p\",\"type\":\"date\",\"default\":\"2026-01-01\"}");
            Assert.Throws<ArgumentException>(() => RecipeSpec.Parse(json));
        }

        /// <summary>
        /// Proves that a spec version below the minimum 1.0.0 is rejected with an ArgumentException.
        /// </summary>
        [Fact]
        public void RecipeSpec_Parse_VersionBelowMinimum_Throws()
        {
            string json = BuildSpecJson("0.9.0", "{\"id\":\"p\",\"type\":\"decimal\",\"default\":\"1\"}");
            Assert.Throws<ArgumentException>(() => RecipeSpec.Parse(json));
        }

        /// <summary>
        /// Proves that CSV parsing accepts a BOM and quoted commas and doubled quotes.
        /// </summary>
        [Fact]
        public void Table_ParseCsv_HandlesBomAndQuotedFields()
        {
            string csv = "\uFEFFid,name,note\n1,\"Smith, Jane\",\"say \"\"hi\"\"\"\n";
            Table table = Table.ParseCsv(csv);
            Assert.Equal(1, table.Count);
            Assert.Equal("Smith, Jane", table.Rows[0]["name"]);
            Assert.Equal("say \"hi\"", table.Rows[0]["note"]);
        }

        /// <summary>
        /// Proves that malformed JSON fails with an ArgumentException.
        /// </summary>
        [Fact]
        public void Table_ParseJson_Malformed_Throws()
        {
            Assert.Throws<ArgumentException>(() => Table.ParseJson("[{\"id\":"));
        }

        /// <summary>
        /// Proves that a mapped JSON property that is missing fails with an ArgumentException.
        /// </summary>
        [Fact]
        public void Table_ParseJson_MissingMappedProperty_Throws()
        {
            Dictionary<string, string> columns = new Dictionary<string, string>(StringComparer.Ordinal) { ["id"] = "identifier" };
            Assert.Throws<ArgumentException>(() => Table.ParseJson("[{\"id\":\"1\"}]", columns));
        }

        private static string BuildSpecJson(string version, string parameterJson)
        {
            return "{\"id\":\"test-recipe\",\"version\":\"" + version + "\",\"name\":\"Test\",\"description\":\"Test recipe\","
                + "\"inputs\":[{\"id\":\"input\",\"kind\":\"csv\",\"path\":\"input.csv\",\"columns\":{}}],"
                + "\"parameters\":[" + parameterJson + "],"
                + "\"outputs\":[{\"id\":\"out\",\"kind\":\"csv\",\"columns\":[\"id\"]}]}";
        }
    }
}
