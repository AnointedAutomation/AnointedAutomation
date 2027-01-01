// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.DocFill.Cli.Tests
{
    /// <summary>
    /// Covers the calls, the cache and the call limit.
    /// </summary>
    public class DocFillerTests
    {
        private const string Source = "class C\n{\n    int A() => 1;\n\n    int B() => 2;\n}\n";

        /// <summary>
        /// Proves a second run over the same code is answered from the cache.
        /// </summary>
        [Fact]
        public async Task Generate_CachedItems_MakeZeroCalls()
        {
            string folder = DocItems.TemporaryFolder();
            try
            {
                string cache = Path.Combine(folder, "cache.json");
                await Fill(Source, cache, new FakeStructuredLanguageModel());
                FakeStructuredLanguageModel second = new FakeStructuredLanguageModel();

                DocFillResult result = await Fill(Source, cache, second);

                Assert.Empty(second.Prompts);
                Assert.Equal(2, Assert.Single(result.Proposals).Value.Count);
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        /// <summary>
        /// Proves only the member whose code changed is asked about again.
        /// </summary>
        [Fact]
        public async Task Generate_ChangedBody_ReAsksOnlyThatMember()
        {
            string folder = DocItems.TemporaryFolder();
            try
            {
                string cache = Path.Combine(folder, "cache.json");
                await Fill(Source, cache, new FakeStructuredLanguageModel());
                FakeStructuredLanguageModel second = new FakeStructuredLanguageModel();

                await Fill(Source.Replace("=> 2", "=> 3", StringComparison.Ordinal), cache, second);

                string prompt = Assert.Single(second.Prompts);
                Assert.Contains("docId: M:C.B", prompt, StringComparison.Ordinal);
                Assert.DoesNotContain("docId: M:C.A", prompt, StringComparison.Ordinal);
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        /// <summary>
        /// Proves a model that never answers ends the wait and fails only that file.
        /// </summary>
        [Fact]
        public async Task Generate_ModelNeverAnswers_FailsTheFile()
        {
            string folder = DocItems.TemporaryFolder();
            try
            {
                TaskCompletionSource<string> never = new TaskCompletionSource<string>();
                DocFillConfig config = DocItems.Config(Path.Combine(folder, "cache.json"));
                DocFiller filler = new DocFiller(
                    new FakeStructuredLanguageModel(prompt => never.Task),
                    DocCache.Load(config.CachePath),
                    new DocFillConfig
                    {
                        CachePath = config.CachePath,
                        MaxAttempts = 1,
                        MaxCallsPerRun = 1,
                        MaxInputCharsPerCall = 60000,
                        MaxTokens = 1,
                        Model = "fake",
                        PreviewPath = config.PreviewPath,
                        RetryBaseDelayMilliseconds = 1,
                        TimeoutSeconds = 1
                    });
                DocFillPlan plan = await filler.Plan(Work(Source));

                DocFillResult result = await filler.Generate(plan, CancellationToken.None);

                Assert.Equal("C.cs", Assert.Single(result.FailedFiles));
                Assert.Empty(result.Proposals);
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        /// <summary>
        /// Proves more planned calls than allowed exits 3 before the first call.
        /// </summary>
        [Fact]
        public async Task Plan_OverMaxCalls_Returns3AndMakesNoCall()
        {
            Dictionary<string, string> sources = new Dictionary<string, string>
            {
                ["First.cs"] = "public class First { }",
                ["Second.cs"] = "public class Second { }"
            };
            using (TempProject project = await TempProject.Create(sources, 1))
            {
                FakeStructuredLanguageModel model = new FakeStructuredLanguageModel();

                int code = await DocFillCli.Run(
                    new[] { "fill", project.ProjectPath, "--config", project.ConfigPath, "--apply" },
                    new StringWriter(),
                    TextReader.Null,
                    name => "key",
                    options => model,
                    CancellationToken.None);

                Assert.Equal(3, code);
                Assert.Empty(model.Prompts);
                Assert.Equal(sources["First.cs"], await File.ReadAllTextAsync(project.Source("First.cs")));
            }
        }

        /// <summary>
        /// Plans and generates for one source.
        /// </summary>
        /// <param name="source">The C# source.</param>
        /// <param name="cachePath">The cache file.</param>
        /// <param name="model">The model to ask.</param>
        /// <returns>The result.</returns>
        private static async Task<DocFillResult> Fill(string source, string cachePath, FakeStructuredLanguageModel model)
        {
            DocFiller filler = new DocFiller(model, DocCache.Load(cachePath), DocItems.Config(cachePath));
            DocFillPlan plan = await filler.Plan(Work(source));
            return await filler.Generate(plan, CancellationToken.None);
        }

        /// <summary>
        /// Gets the work of one file whose methods need a summary and returns.
        /// </summary>
        /// <param name="source">The C# source.</param>
        /// <returns>The work.</returns>
        private static IReadOnlyList<DocFileWork> Work(string source)
        {
            return new[] { new DocFileWork("C.cs", DocItems.Methods(source, "C.cs", new[] { "summary", "returns" })) };
        }
    }
}
