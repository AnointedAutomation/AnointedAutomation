// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// One fixture case: the folder name and the JSON input it declares. The npm package reads the same folders by
    /// relative URL, so one reviewed input feeds both stacks.
    /// </summary>
    internal sealed class FixtureInput
    {
        /// <summary>Creates a parsed case.</summary>
        /// <param name="caseName">The folder name of the case.</param>
        /// <param name="root">The parsed <c>input.json</c>.</param>
        internal FixtureInput(string caseName, JsonObject root)
        {
            CaseName = caseName;
            Root = root;
        }

        /// <summary>The folder name of the case.</summary>
        internal string CaseName { get; }

        /// <summary>The parsed <c>input.json</c>.</summary>
        internal JsonObject Root { get; }
    }

    /// <summary>
    /// Reads the shared fixture folders. Every case is one folder under <c>Fixtures</c> that holds an
    /// <c>input.json</c> and the exact files the implementation must produce, so a reviewed edit is the only way an
    /// expected file can change: there is no regenerate script.
    /// </summary>
    internal static class FixtureLoader
    {
        /// <summary>The one case whose input is a fixed loop in the test rather than a stored file.</summary>
        internal const string GeneratedCase = "statement-2000-gifts";

        /// <summary>Lists every case folder, ordered ordinally, so a deleted case cannot pass silently.</summary>
        /// <returns>The case names.</returns>
        /// <exception cref="InvalidOperationException">The fixture folder is not where the checkout keeps it.</exception>
        internal static IReadOnlyList<string> CaseNames()
        {
            string directory = FixturesDirectory();
            string[] folders = Directory.GetDirectories(directory);
            List<string> names = new List<string>(folders.Length);
            for (int i = 0; i < folders.Length; i++)
            {
                names.Add(Path.GetFileName(folders[i]));
            }

            names.Sort(StringComparer.Ordinal);
            return names;
        }

        /// <summary>Loads one case's input.</summary>
        /// <param name="caseName">The case folder name.</param>
        /// <returns>The parsed input.</returns>
        /// <exception cref="InvalidOperationException">The case has no input file or it holds no JSON.</exception>
        internal static FixtureInput Load(string caseName)
        {
            string path = Path.Combine(FixturesDirectory(), caseName, "input.json");
            if (!File.Exists(path))
            {
                throw new InvalidOperationException("The fixture case " + caseName + " has no input.json: " + path);
            }

            JsonNode? node = JsonNode.Parse(File.ReadAllText(path));
            if (node == null)
            {
                throw new InvalidOperationException("The fixture case " + caseName + " holds no JSON.");
            }

            return new FixtureInput(caseName, node.AsObject());
        }

        /// <summary>Reads one expected file of a case, exactly as it is committed.</summary>
        /// <param name="caseName">The case folder name.</param>
        /// <param name="fileName">The expected file name, such as <c>receipt.json</c>.</param>
        /// <returns>The file text.</returns>
        /// <exception cref="InvalidOperationException">The file is missing.</exception>
        internal static string Expected(string caseName, string fileName)
        {
            string path = Path.Combine(FixturesDirectory(), caseName, fileName);
            if (!File.Exists(path))
            {
                throw new InvalidOperationException("The fixture case " + caseName + " has no expected file " + fileName + ".");
            }

            return File.ReadAllText(path);
        }

        /// <summary>Lists the expected files a case stores, ordered ordinally.</summary>
        /// <param name="caseName">The case folder name.</param>
        /// <returns>The file names, without the input.</returns>
        internal static IReadOnlyList<string> ExpectedFileNames(string caseName)
        {
            string[] files = Directory.GetFiles(Path.Combine(FixturesDirectory(), caseName));
            List<string> names = new List<string>(files.Length);
            for (int i = 0; i < files.Length; i++)
            {
                string name = Path.GetFileName(files[i]);
                if (string.Equals(name, "input.json", StringComparison.Ordinal))
                {
                    continue;
                }

                names.Add(name);
            }

            names.Sort(StringComparer.Ordinal);
            return names;
        }

        /// <summary>Finds the fixture folder from the test output folder.</summary>
        /// <returns>The path of the <c>Fixtures</c> folder.</returns>
        /// <exception cref="InvalidOperationException">The checkout root was not found, or the folder is missing.</exception>
        internal static string FixturesDirectory()
        {
            DirectoryInfo? current = new DirectoryInfo(AppContext.BaseDirectory);
            while (current != null)
            {
                if (File.Exists(Path.Combine(current.FullName, "dotnet", "AnointedAutomation.sln")))
                {
                    string candidate = Path.Combine(
                        current.FullName,
                        "dotnet",
                        "AnointedAutomation.DonationReceipts.Tests",
                        "Fixtures");
                    if (!Directory.Exists(candidate))
                    {
                        throw new InvalidOperationException("The receipt fixtures are missing: " + candidate);
                    }

                    return candidate;
                }

                current = current.Parent;
            }

            throw new InvalidOperationException("Could not find dotnet/AnointedAutomation.sln above " + AppContext.BaseDirectory + ".");
        }
    }
}
