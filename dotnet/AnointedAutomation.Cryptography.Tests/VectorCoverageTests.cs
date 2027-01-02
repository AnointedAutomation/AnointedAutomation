// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// The vector coverage gate: fails the build when a vector file has no test, when a listed file is missing, or
    /// when a manifest entry names a class that does not exist.
    /// </summary>
    public class VectorCoverageTests
    {
        private static readonly string VectorsRoot = System.IO.Path.Combine(AppContext.BaseDirectory, "Vectors");

        /// <summary>
        /// Proves that no vector file is claimed by both lists, so covered and pending stay a partition of the corpus.
        /// </summary>
        [Fact]
        public void VectorManifest_CoveredAndPending_ShareNoName()
        {
            // Arrange
            List<string> shared = new List<string>();

            // Act
            foreach (string relative in VectorManifest.Covered.Keys)
            {
                bool isPending = VectorManifest.Pending.Contains(relative);
                if (isPending)
                {
                    shared.Add(relative);
                }
            }

            // Assert
            Assert.True(shared.Count == 0, "Vector files listed as both covered and pending: " + string.Join(", ", shared));
        }

        /// <summary>
        /// Proves that every covered entry names a real class in this test assembly, so a manifest entry cannot claim
        /// coverage by a test that does not exist.
        /// </summary>
        [Fact]
        public void VectorManifest_EveryCoveredValue_ResolvesToTestClass()
        {
            // Arrange
            List<string> unresolved = new List<string>();

            // Act
            foreach (KeyValuePair<string, string> entry in VectorManifest.Covered)
            {
                Type? type = Type.GetType(entry.Value);
                if (type == null || !type.IsClass || type.Assembly != typeof(VectorCoverageTests).Assembly)
                {
                    unresolved.Add(entry.Key + " -> " + entry.Value);
                }
            }

            // Assert
            Assert.True(unresolved.Count == 0, "Covered vector files whose test class does not resolve to a class in this test assembly: " + string.Join(", ", unresolved));
        }

        /// <summary>
        /// Proves that every file named in the manifest exists on disk, so a rename or a delete cannot silently leave
        /// a manifest entry pointing at nothing.
        /// </summary>
        [Fact]
        public void VectorManifest_EveryListedFile_ExistsOnDisk()
        {
            // Arrange
            List<string> listed = new List<string>();
            List<string> missing = new List<string>();
            listed.AddRange(VectorManifest.Covered.Keys);
            listed.AddRange(VectorManifest.Pending);

            // Act
            foreach (string relative in listed)
            {
                bool notFound = !File.Exists(Resolve(relative));
                if (notFound)
                {
                    missing.Add(relative);
                }
            }

            // Assert
            Assert.True(missing.Count == 0, "Vector files named in VectorManifest but missing on disk: " + string.Join(", ", missing));
        }

        /// <summary>
        /// Proves that every committed vector file is listed in the manifest, either as covered or as pending, so a
        /// file that arrives without a test cannot sit in the corpus unnoticed.
        /// </summary>
        [Fact]
        public void VectorManifest_EveryVectorFileIsListed_ExactlyOnceInCoveredOrPending()
        {
            // Arrange
            List<string> files = EnumerateVectorFiles();
            List<string> unlisted = new List<string>();

            // Act
            foreach (string file in files)
            {
                bool unlistedFile = !VectorManifest.Covered.ContainsKey(file) && !VectorManifest.Pending.Contains(file);
                if (unlistedFile)
                {
                    unlisted.Add(file);
                }
            }

            // Assert
            Assert.True(files.Count > 0, "No vector files were found under " + VectorsRoot + ".");
            Assert.True(unlisted.Count == 0, "Vector files with no entry in VectorManifest.Covered or VectorManifest.Pending: " + string.Join(", ", unlisted));
        }

        private static List<string> EnumerateVectorFiles()
        {
            List<string> files = new List<string>();
            if (!Directory.Exists(VectorsRoot))
            {
                return files;
            }

            foreach (string path in Directory.EnumerateFiles(VectorsRoot, "*.json", SearchOption.AllDirectories))
            {
                files.Add(System.IO.Path.GetRelativePath(VectorsRoot, path).Replace('\\', '/'));
            }

            files.Sort(StringComparer.Ordinal);
            return files;
        }

        private static string Resolve(string relative)
        {
            return System.IO.Path.Combine(VectorsRoot, relative.Replace('/', System.IO.Path.DirectorySeparatorChar));
        }
    }
}
