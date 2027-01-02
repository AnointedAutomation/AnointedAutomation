// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Computes the changed .cs files between a base ref and HEAD, plus untracked files, so a gate can scope itself
    /// to the diff instead of scanning the whole solution.
    /// </summary>
    internal static class DiffSet
    {
        /// <summary>
        /// Computes the changed .cs files, by asking git for the files that differ from the base ref using the merge
        /// base, together with untracked files.
        /// </summary>
        /// <param name="baseRef">The base ref.</param>
        /// <param name="git">The command that returns git stdout for an argument list.</param>
        /// <returns>The changed .cs files, repo-relative with forward slashes, sorted.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="baseRef"/> or <paramref name="git"/> is null.</exception>
        /// <exception cref="InvalidOperationException">git did not return any output.</exception>
        public static IReadOnlyList<string> Compute(string baseRef, Func<string[], string> git)
        {
            if (baseRef == null)
            {
                throw new ArgumentNullException(nameof(baseRef));
            }

            if (git == null)
            {
                throw new ArgumentNullException(nameof(git));
            }

            string output = git(new string[] { "diff", "--name-only", "--diff-filter=d", baseRef + "...HEAD" });
            string untracked = git(new string[] { "ls-files", "--others", "--exclude-standard" });
            if (output == null || untracked == null)
            {
                throw new InvalidOperationException("git did not return any output.");
            }

            List<string> files = new List<string>();
            foreach (string line in (output + "\n" + untracked).Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.Length == 0 || !trimmed.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                files.Add(trimmed.Replace('\\', '/'));
            }

            return files.Distinct().OrderBy(file => file, StringComparer.Ordinal).ToList();
        }
    }
}
