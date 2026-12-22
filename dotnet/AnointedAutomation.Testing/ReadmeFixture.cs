// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.Testing
{
    internal static class ReadmeFixture
    {
        internal const string FaithLine = "Jesus is King ✝️";

        internal static string RepositoryRoot()
        {
            string path = AppContext.BaseDirectory;
            while (!File.Exists(Path.Combine(path, "llms.json")))
            {
                DirectoryInfo? parent = Directory.GetParent(path);
                if (parent == null)
                {
                    throw new InvalidOperationException(
                        "No llms.json above " + AppContext.BaseDirectory + ", so the repository root was not found.");
                }

                path = parent.FullName;
            }

            return path;
        }
    }
}
