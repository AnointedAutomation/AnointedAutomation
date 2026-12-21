// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using AnointedAutomation.GrantKit.Mapping;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers #879: every finding code has a traited test and a README row, and no fixture carries an email
    /// address or a phone number.</summary>
    public class CoverageTests
    {
        /// <summary>Proves the set of finding traits on the test assembly is exactly the set of finding codes, so a
        /// new code cannot ship without a test.</summary>
        [Fact]
        public void EveryFindingCode_HasTraitedTest()
        {
            List<string> codes = FindingCodesSorted();
            List<string> traits = FindingTraitsSorted();

            Assert.Equal(codes, traits);
        }

        /// <summary>Proves every finding code has a row in the coverage table of the test README.</summary>
        [Fact]
        public void EveryFindingCode_InReadmeTable()
        {
            string readme = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "README.md"));
            List<string> codes = FindingCodesSorted();

            for (int i = 0; i < codes.Count; i++)
            {
                Assert.Contains("| " + codes[i] + " |", readme, StringComparison.Ordinal);
            }
        }

        /// <summary>Proves no fixture holds an email address or a ten-digit phone number, so the fixtures stay
        /// invented.</summary>
        [Fact]
        public void Fixtures_ContainNoEmailOrPhone()
        {
            Regex phone = new Regex(
                @"\b\d{10}\b|\b\d{3}[- .]\d{3}[- .]\d{4}\b",
                RegexOptions.CultureInvariant);
            string[] files = Directory.GetFiles(
                Fixtures.FixtureRoot(),
                "*",
                SearchOption.AllDirectories);

            Assert.NotEmpty(files);
            for (int i = 0; i < files.Length; i++)
            {
                string text = File.ReadAllText(files[i]);
                Assert.DoesNotContain("@", text, StringComparison.Ordinal);
                Assert.False(phone.IsMatch(text), "A fixture holds a phone number: " + files[i]);
            }
        }

        private static List<string> FindingCodesSorted()
        {
            FieldInfo[] fields = typeof(FindingCodes).GetFields(BindingFlags.Public | BindingFlags.Static);
            List<string> codes = new List<string>();
            for (int i = 0; i < fields.Length; i++)
            {
                if (!fields[i].IsLiteral)
                {
                    continue;
                }
                object? value = fields[i].GetRawConstantValue();
                if (value == null)
                {
                    continue;
                }
                string? code = value as string;
                if (code != null)
                {
                    codes.Add(code);
                }
            }
            codes.Sort(StringComparer.Ordinal);
            return codes;
        }

        private static List<string> FindingTraitsSorted()
        {
            Type[] types = typeof(CoverageTests).Assembly.GetTypes();
            HashSet<string> traits = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < types.Length; i++)
            {
                MethodInfo[] methods = types[i].GetMethods(
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
                for (int m = 0; m < methods.Length; m++)
                {
                    IList<CustomAttributeData> attributes = CustomAttributeData.GetCustomAttributes(methods[m]);
                    for (int a = 0; a < attributes.Count; a++)
                    {
                        CustomAttributeData attribute = attributes[a];
                        if (attribute.AttributeType != typeof(TraitAttribute))
                        {
                            continue;
                        }
                        if (attribute.ConstructorArguments.Count != 2)
                        {
                            continue;
                        }
                        object? name = attribute.ConstructorArguments[0].Value;
                        object? value = attribute.ConstructorArguments[1].Value;
                        string? nameText = name as string;
                        string? valueText = value as string;
                        if (nameText != null
                            && valueText != null
                            && string.Equals(nameText, "finding", StringComparison.Ordinal))
                        {
                            traits.Add(valueText);
                        }
                    }
                }
            }
            List<string> sorted = new List<string>(traits);
            sorted.Sort(StringComparer.Ordinal);
            return sorted;
        }
    }
}
