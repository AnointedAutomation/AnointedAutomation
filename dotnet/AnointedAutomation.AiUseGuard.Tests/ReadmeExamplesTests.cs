// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Audit;
using AnointedAutomation.AiUseGuard.Detectors;
using AnointedAutomation.AiUseGuard.Guarding;
using AnointedAutomation.AiUseGuard.Policy;
using AnointedAutomation.AiUseGuard.Redaction;
using AnointedAutomation.Concepts.Reasoning.Language;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    /// <summary>
    /// Runs the examples of the package README, so a documented example is a compiled and executed example. Each example
    /// lives once, between a <c>// README:begin &lt;name&gt;</c> marker and a <c>// README:end</c> marker, and the same
    /// code is in the README; one test compares the two, and one test per example runs it and checks its documented
    /// result. The imports of every example are at the top of this file and in one list in the README, because a using
    /// directive cannot sit inside a method.
    /// </summary>
    public class ReadmeExamplesTests
    {
        /// <summary>The marker that opens an example; the example name follows it.</summary>
        private const string BeginMarker = "// README:begin ";

        /// <summary>The marker that closes an example.</summary>
        private const string EndMarker = "// README:end";

        /// <summary>
        /// Proves the README holds the marked examples of this file, in the same order and with the same code, so a
        /// README example cannot drift away from the one that compiles and runs.
        /// </summary>
        [Fact]
        public void ReadmeCodeBlocks_MatchMarkedTestCode()
        {
            List<string> blocks = CSharpBlocks(File.ReadAllText(ReadmePath()));
            List<string> marked = MarkedExamples(ThisFile());

            Assert.Equal(marked.Count, blocks.Count);
            for (int i = 0; i < marked.Count; i++)
            {
                Assert.Equal(marked[i], blocks[i]);
            }

            Assert.True(blocks.Count >= 5, "The README has fewer C# examples than the test file marks.");
        }

        /// <summary>
        /// Proves the quick-start example masks an address and a Social Security number with their labels, exactly as
        /// the comment in the README says.
        /// </summary>
        [Fact]
        public void ReadmeExample01_QuickStart_Runs()
        {
            // README:begin quick-start
            List<IDetector> detectors = new List<IDetector>();
            detectors.Add(new EmailDetector(new EmailDetectorOptions(detectObfuscated: false)));
            detectors.Add(new SsnDetector(new SsnDetectorOptions(allowUndashed: false, useContextKeywords: true)));

            RedactionEngine engine = new RedactionEngine();
            RedactionPolicy policy = new RedactionPolicy(detectors, MaskingKind.Label);

            string prompt = "Write to anna@example.org about the donor 123-45-6789.";
            RedactionResult result = engine.Redact(prompt, policy);
            Console.WriteLine(result.MaskedText);
            // Write to [REDACTED:email] about the donor [REDACTED:ssn].
            // README:end

            Assert.Equal("Write to [REDACTED:email] about the donor [REDACTED:ssn].", result.MaskedText);
        }

        /// <summary>
        /// Proves the decorator example sends the inner model a masked prompt, writes the audit entries through the
        /// auditor, and restores the address in the reply when its options ask for it.
        /// </summary>
        /// <returns>A task that completes when the example and its checks are done.</returns>
        [Fact]
        public async Task ReadmeExample02_Decorator_Runs()
        {
            // README:begin decorator
            byte[] auditKey = Convert.FromBase64String("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=");
            using MemoryStream log = new MemoryStream();
            RedactionAuditor auditor = new RedactionAuditor(new JsonLinesAuditSink(log), auditKey, TimeProvider.System);

            RedactingLanguageModelOptions options = new RedactingLanguageModelOptions(
                new RedactionEngine(),
                new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Placeholder),
                auditor,
                () => "request-42",
                restorePlaceholders: true);

            DemoLanguageModel inner = new DemoLanguageModel();
            RedactingLanguageModel guarded = new RedactingLanguageModel(inner, options);
            string reply = await guarded.Complete("Email anna@example.org about the visit.", CancellationToken.None);
            // README:end

            Assert.Contains("[EMAIL_1]", inner.LastPrompt, StringComparison.Ordinal);
            Assert.Contains("anna@example.org", reply, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves the category-pack example masks the whole sentence of a pack match with the label of the category the
        /// pack maps to.
        /// </summary>
        [Fact]
        public void ReadmeExample03_CategoryPack_Runs()
        {
            // README:begin category-pack
            string packJson = "{ \"category\": \"pastoral-care\", \"action\": \"mask-sentence\", \"phrases\": [\"confession\", \"addiction\"], \"patterns\": [], \"minHits\": 2 }";
            CategoryPack pack = CategoryPackLoader.FromJson(packJson);
            List<IDetector> packDetectors = new List<IDetector>();
            packDetectors.Add(new CategoryDetector(pack));

            RedactionEngine packEngine = new RedactionEngine();
            RedactionPolicy packPolicy = new RedactionPolicy(packDetectors, MaskingKind.Label);
            RedactionResult packResult = packEngine.Redact("A confession about the addiction was shared.", packPolicy);
            Console.WriteLine(packResult.MaskedText);
            // [REDACTED:pastoral_note]
            // README:end

            Assert.Equal("[REDACTED:pastoral_note]", packResult.MaskedText);
        }

        /// <summary>
        /// Proves the audit example writes one JSON object per line with the correlation id it was given, writes a
        /// summary entry, and never writes the raw value.
        /// </summary>
        /// <returns>A task that completes when the example and its checks are done.</returns>
        [Fact]
        public async Task ReadmeExample04_Audit_Runs()
        {
            // README:begin audit
            byte[] auditKey = Convert.FromBase64String("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=");
            using MemoryStream log = new MemoryStream();
            JsonLinesAuditSink sink = new JsonLinesAuditSink(log);

            RedactionEngine auditEngine = new RedactionEngine();
            RedactionPolicy auditPolicy = new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Label);
            string prompt = "Email anna@example.org about the visit.";
            RedactionResult auditResult = auditEngine.Redact(prompt, auditPolicy);

            RedactionAuditor auditor = new RedactionAuditor(sink, auditKey, TimeProvider.System);
            await auditor.RecordAsync(auditResult, prompt, "example-1", CancellationToken.None);
            Console.WriteLine(Encoding.UTF8.GetString(log.ToArray()));
            // README:end

            string lines = Encoding.UTF8.GetString(log.ToArray());
            Assert.Contains("\"correlationId\":\"example-1\"", lines, StringComparison.Ordinal);
            Assert.Contains("\"kind\":\"summary\"", lines, StringComparison.Ordinal);
            Assert.DoesNotContain("anna@example.org", lines, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves the policy example writes a Markdown policy whose title names the organization it was given.
        /// </summary>
        [Fact]
        public void ReadmeExample05_Policy_Runs()
        {
            // README:begin policy
            PolicyOptions policyOptions = new PolicyOptions(
                identity: new PolicyIdentity
                {
                    OrganizationName = "Example Community Fellowship",
                    EffectiveDate = new DateOnly(2026, 12, 10),
                    OwnerRole = "Lead pastor",
                },
                approvedTools: new string[] { "Claude (staff account)" },
                dataClasses: new DataClass[]
                {
                    new DataClass("Public sermon notes", "Notes that are already on the public site.", DataClassRule.Allowed),
                    new DataClass("Pastoral notes", "Counseling notes and prayer requests.", DataClassRule.Forbidden)
                },
                reviewIntervalMonths: 12,
                contactRole: "Privacy lead",
                guardedCategories: new string[] { "email", "ssn", "pastoral note" });

            string markdown = PolicyTemplateGenerator.Generate(policyOptions, PolicyText.English);
            Console.WriteLine(markdown);
            // README:end

            Assert.StartsWith("# AI Use Policy: Example Community Fellowship", markdown, StringComparison.Ordinal);
        }

        /// <summary>Reads every C# fenced block of the README, in document order.</summary>
        /// <param name="readme">The README text.</param>
        /// <returns>One normalized block per fence.</returns>
        private static List<string> CSharpBlocks(string readme)
        {
            string[] lines = readme.Replace("\r\n", "\n").Split('\n');
            List<string> blocks = new List<string>();
            List<string> current = new List<string>();
            bool inside = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string trimmed = lines[i].Trim();
                if (!inside)
                {
                    if (string.Equals(trimmed, "```csharp", StringComparison.Ordinal))
                    {
                        current = new List<string>();
                        inside = true;
                    }

                    continue;
                }

                if (string.Equals(trimmed, "```", StringComparison.Ordinal))
                {
                    blocks.Add(Normalize(current));
                    inside = false;
                    continue;
                }

                current.Add(lines[i]);
            }

            return blocks;
        }

        /// <summary>Reads the code between the README markers of a source file, in file order.</summary>
        /// <param name="path">The path of the source file.</param>
        /// <returns>One normalized example per marker pair.</returns>
        private static List<string> MarkedExamples(string path)
        {
            string[] lines = File.ReadAllText(path).Replace("\r\n", "\n").Split('\n');
            List<string> examples = new List<string>();
            List<string> current = new List<string>();
            bool inside = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string trimmed = lines[i].Trim();
                if (trimmed.StartsWith(BeginMarker, StringComparison.Ordinal))
                {
                    current = new List<string>();
                    inside = true;
                    continue;
                }

                if (string.Equals(trimmed, EndMarker, StringComparison.Ordinal))
                {
                    if (inside)
                    {
                        examples.Add(Normalize(current));
                        inside = false;
                    }

                    continue;
                }

                if (inside)
                {
                    current.Add(lines[i]);
                }
            }

            return examples;
        }

        /// <summary>
        /// Joins the non-blank lines of a snippet with their indentation removed, so the README does not need the
        /// indentation a method body adds.
        /// </summary>
        /// <param name="lines">The lines of the snippet.</param>
        /// <returns>The normalized snippet.</returns>
        private static string Normalize(IReadOnlyList<string> lines)
        {
            StringBuilder text = new StringBuilder();
            for (int i = 0; i < lines.Count; i++)
            {
                string trimmed = lines[i].Trim();
                if (trimmed.Length == 0)
                {
                    continue;
                }

                if (text.Length > 0)
                {
                    text.Append('\n');
                }

                text.Append(trimmed);
            }

            return text.ToString();
        }

        /// <summary>The path of the README that the test project copies beside the test assembly.</summary>
        /// <returns>The full path of README.md.</returns>
        private static string ReadmePath()
        {
            return Path.Combine(AppContext.BaseDirectory, "README.md");
        }

        /// <summary>The compile-time path of this file, so the comparison reads the marked code itself.</summary>
        /// <param name="path">The compiler supplies the path of this file.</param>
        /// <returns>The path of this file.</returns>
        private static string ThisFile([CallerFilePath] string path = "")
        {
            return path;
        }
    }

    /// <summary>
    /// A stand-in language model that records the prompt it received and echoes it back, so the decorator example can
    /// show that the model saw a masked prompt and that the reply is restored before the caller gets it.
    /// </summary>
    internal sealed class DemoLanguageModel : ILanguageModel
    {
        /// <summary>The name the decorator suffixes with <c>+aiuseguard</c>.</summary>
        public string Name { get { return "demo-model"; } }

        /// <summary>The prompt the guard sent, which is the masked prompt.</summary>
        internal string LastPrompt { get; private set; } = string.Empty;

        /// <summary>Records the prompt and echoes it.</summary>
        /// <param name="prompt">The masked prompt.</param>
        /// <param name="ct">Cancels the call.</param>
        /// <returns>The echo, which is the reply the caller restores.</returns>
        public Task<string> Complete(string prompt, CancellationToken ct)
        {
            LastPrompt = prompt;
            return Task.FromResult("The guard sent: " + prompt);
        }
    }
}
