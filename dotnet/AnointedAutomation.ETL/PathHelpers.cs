// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.ETL
{
    /// <summary>Shared path helpers for file exchange transports.</summary>
    internal static class PathHelpers
    {
        /// <summary>Returns the parent directory of a slash-separated path.</summary>
        /// <param name="path">The path.</param>
        /// <returns>The parent path, or "/" when there is no parent.</returns>
        public static string GetParent(string path)
        {
            string trimmed = path.TrimEnd('/');
            int slash = trimmed.LastIndexOf('/');
            return slash <= 0 ? "/" : trimmed.Substring(0, slash);
        }
    }
}