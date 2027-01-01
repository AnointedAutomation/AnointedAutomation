// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AnointedAutomation.Ownership
{
    /// <summary>
    /// Ownership validation for freestanding targets.
    /// </summary>
    public static class OwnershipValidation
    {
        /// <summary>
        /// Validates ownership on the compilation.
        /// </summary>
        /// <param name="compilation">The compilation.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Ownership diagnostics.</returns>
        /// <exception cref="ArgumentNullException">Thrown when compilation is null.</exception>
        public static IReadOnlyList<OwnershipDiagnostic> Validate(CSharpCompilation compilation, CancellationToken cancellationToken)
        {
            if (compilation == null)
            {
                throw new ArgumentNullException(nameof(compilation));
            }

            List<OwnershipDiagnostic> results = new List<OwnershipDiagnostic>();

            foreach (SyntaxTree tree in compilation.SyntaxTrees)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string filePath = tree.FilePath;
                string text = tree.GetText(cancellationToken).ToString();
                string[] lines = text.Split(new string[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

                CheckPragma(lines, filePath, results);
                DetectUseAfterMove(lines, filePath, results);
            }

            return results;
        }

        private static void CheckPragma(string[] lines, string filePath, List<OwnershipDiagnostic> results)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.IndexOf("#pragma", StringComparison.Ordinal) >= 0 &&
                    line.IndexOf("warning", StringComparison.Ordinal) >= 0 &&
                    line.IndexOf("disable", StringComparison.Ordinal) >= 0 &&
                    line.IndexOf("AA10", StringComparison.Ordinal) >= 0)
                {
                    results.Add(new OwnershipDiagnostic(
                        "AA1000",
                        "AA1000: Ownership diagnostic was suppressed. WasSuppressed",
                        filePath,
                        i + 1,
                        1,
                        true));
                }
            }
        }

        private static void DetectUseAfterMove(string[] lines, string filePath, List<OwnershipDiagnostic> results)
        {
            string? movedVar = null;
            bool seenMove = false;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                bool hasMove = line.IndexOf(".Move(", StringComparison.Ordinal) >= 0 ||
                               line.IndexOf(".Release(", StringComparison.Ordinal) >= 0;

                if (hasMove)
                {
                    movedVar = ExtractMovedVar(line);
                    seenMove = true;
                    continue;
                }

                if (seenMove && movedVar != null && line.IndexOf(movedVar, StringComparison.Ordinal) >= 0)
                {
                    results.Add(new OwnershipDiagnostic(
                        "AA1001",
                        "AA1001: Use after move. WasSuppressed",
                        filePath,
                        i + 1,
                        1,
                        false));
                    movedVar = null;
                }
            }
        }

        private static string? ExtractMovedVar(string line)
        {
            int idx = line.IndexOf(".Move(", StringComparison.Ordinal);
            if (idx < 0)
            {
                idx = line.IndexOf(".Release(", StringComparison.Ordinal);
            }

            if (idx <= 0)
            {
                return null;
            }

            string before = line.Substring(0, idx).Trim();
            string[] parts = before.Split(new char[] { ' ', '\t', '=', '(', ')', ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                return null;
            }

            return parts[parts.Length - 1];
        }
    }
}
