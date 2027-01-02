// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{

    /// <summary>Reads the fixtures the tests of #918, #922 and #879 share.</summary>
    internal static class Fixtures
    {

        internal static string Bank()
        {
            return File.ReadAllText(Path.Combine(FixtureRoot(), "bank", "answers.json"));
        }

        internal static InMemoryAnswerBankStore BankStore()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            using (JsonDocument document = JsonDocument.Parse(Bank()))
            {
                JsonElement root = document.RootElement;
                JsonElement answers = root.GetProperty("answers");
                foreach (JsonElement answer in answers.EnumerateArray())
                {
                    List<string> tags = new List<string>();
                    foreach (JsonElement tag in answer.GetProperty("tags").EnumerateArray())
                    {
                        tags.Add(RequiredString(tag));
                    }

                    List<AnswerVersion> versions = new List<AnswerVersion>();
                    foreach (JsonElement version in answer.GetProperty("versions").EnumerateArray())
                    {
                        string createdAt = RequiredString(version.GetProperty("createdAt"));
                        DateTimeOffset created = DateTimeOffset.Parse(
                            createdAt,
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.RoundtripKind);
                        string? usedForNote;
                        JsonElement note = version.GetProperty("usedForNote");
                        if (note.ValueKind == JsonValueKind.Null)
                        {
                            usedForNote = null;
                        }
                        else
                        {
                            usedForNote = RequiredString(note);
                        }

                        versions.Add(new AnswerVersion(
                            version.GetProperty("version").GetInt32(),
                            RequiredString(version.GetProperty("text")),
                            RequiredString(version.GetProperty("authorLabel")),
                            created,
                            usedForNote));
                    }

                    store.Save(new Answer(
                        RequiredString(answer.GetProperty("id")),
                        RequiredString(answer.GetProperty("title")),
                        tags,
                        versions,
                        answer.GetProperty("latestVersion").GetInt32(),
                        answer.GetProperty("retired").GetBoolean()));
                }
            }

            return store;
        }

        internal static string FixtureRoot()
        {
            return Path.Combine(AppContext.BaseDirectory, "Fixtures");
        }

        internal static string Golden(string fileName)
        {
            return File.ReadAllText(Path.Combine(FixtureRoot(), "golden", fileName));
        }

        internal static string Profile(string organization)
        {
            return File.ReadAllText(Path.Combine(FixtureRoot(), "profiles", organization + ".json"));
        }
        internal static string ProgramData()
        {
            return File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "program-data",
                "two-programs.json"));
        }

        internal static string ProgramData(string organization)
        {
            return File.ReadAllText(Path.Combine(FixtureRoot(), "program-data", organization + ".json"));
        }

        internal static string Template()
        {
            return File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "templates",
                "mapper-template.json"));
        }

        internal static string Template(string fileName)
        {
            return File.ReadAllText(Path.Combine(FixtureRoot(), "templates", fileName));
        }

        private static string RequiredString(JsonElement element)
        {
            if (element.ValueKind != JsonValueKind.String)
            {
                throw new InvalidOperationException("The fixture value is not text.");
            }

            string? text = element.GetString();
            if (text == null)
            {
                throw new InvalidOperationException("The fixture text is null.");
            }

            return text;
        }
    }
}
