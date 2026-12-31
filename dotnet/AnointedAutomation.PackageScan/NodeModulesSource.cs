// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using AnointedAutomation.Logging;

namespace AnointedAutomation.PackageScan
{
    /// <summary>
    /// Lists the packages a <c>package-lock.json</c> (lockfileVersion 2 or 3) names together with the installed
    /// <c>node_modules</c> tree it points at, including nested copies of the same name and scoped names.
    /// A package the lock file lists whose folder is missing is still listed; the scanner reports it as unscanned.
    /// Entries marked <c>link</c> are workspace links to folders in the repository itself and carry no installed copy.
    /// </summary>
    public sealed class NodeModulesSource : IPackageSource
    {
        private const string LockEntryPrefix = "The npm lock entry ";
        private const string NodeModulesSegment = "node_modules/";

        private readonly string lockFilePath;
        private readonly string rootDirectory;

        /// <summary>Opens the lock file of one project directory.</summary>
        /// <param name="rootDirectory">The directory that holds <c>package-lock.json</c> and <c>node_modules</c>.</param>
        /// <exception cref="ArgumentException"><paramref name="rootDirectory"/> is empty.</exception>
        /// <exception cref="FileNotFoundException">The lock file does not exist.</exception>
        public NodeModulesSource(string rootDirectory)
        {
            if (string.IsNullOrEmpty(rootDirectory))
            {
                throw new ArgumentException("A node modules source needs the project directory.", nameof(rootDirectory));
            }

            lockFilePath = Path.Combine(rootDirectory, "package-lock.json");
            if (!File.Exists(lockFilePath))
            {
                throw new FileNotFoundException("No package-lock.json in " + rootDirectory + ".", lockFilePath);
            }

            this.rootDirectory = rootDirectory;
            Name = "package-lock.json";
        }

        /// <summary>A short name for the source, used in messages and logs.</summary>
        public string Name { get; }

        /// <summary>Reads the lock file and returns every installed package, ordered by lock path.</summary>
        /// <param name="cancellationToken">Cancels the listing.</param>
        /// <returns>The packages the lock file lists, including ones missing on disk.</returns>
        /// <exception cref="OperationCanceledException">The listing was cancelled.</exception>
        /// <exception cref="InvalidDataException">The lock file is not a supported npm lock file.</exception>
        /// <exception cref="NotSupportedException">The lock file version is older than lockfileVersion 2.</exception>
        public IReadOnlyList<ScannedPackage> ListPackages(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string json;
            try
            {
                json = File.ReadAllText(lockFilePath);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                LogMessage.Warning("Could not read the npm lock file: " + ex.GetType().Name + ": " + ex.Message,
                    ("lockFile", lockFilePath));
                throw new InvalidDataException("Could not read " + lockFilePath + ": " + ex.Message, ex);
            }

            using JsonDocument document = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Disallow,
                AllowTrailingCommas = false,
            });
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("The npm lock file " + lockFilePath + " is not a JSON object.");
            }

            int lockfileVersion = ReadLockfileVersion(root);
            List<ScannedPackage> packages = new List<ScannedPackage>();
            if (root.TryGetProperty("packages", out JsonElement packagesElement) && packagesElement.ValueKind == JsonValueKind.Object)
            {
                ReadPackagesSection(packagesElement, packages);
            }
            else if (lockfileVersion == 2 && root.TryGetProperty("dependencies", out JsonElement dependenciesElement) && dependenciesElement.ValueKind == JsonValueKind.Object)
            {
                ReadLegacyDependencies(dependenciesElement, string.Empty, packages, atRoot: true);
            }
            else
            {
                throw new InvalidDataException(
                    "The npm lock file " + lockFilePath + " has no packages section to read for lockfileVersion " + lockfileVersion + ".");
            }

            packages.Sort(CompareByRootPath);
            return packages;
        }

        private static void AddDeclaredNames(JsonElement rootEntry, HashSet<string> directNames)
        {
            string[] sections = { "dependencies", "devDependencies", "optionalDependencies", "peerDependencies" };
            foreach (string section in sections)
            {
                if (!rootEntry.TryGetProperty(section, out JsonElement element) || element.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                foreach (JsonProperty property in element.EnumerateObject())
                {
                    directNames.Add(property.Name);
                }
            }
        }

        private static int CompareByRootPath(ScannedPackage left, ScannedPackage right)
        {
            return string.CompareOrdinal(left.RootPath, right.RootPath);
        }

        private static string DeriveNameFromLockPath(string lockPath)
        {
            int index = lockPath.LastIndexOf(NodeModulesSegment, StringComparison.Ordinal);
            if (index < 0)
            {
                throw new InvalidDataException(LockEntryPrefix + lockPath + " is not under a node_modules folder.");
            }

            string name = lockPath.Substring(index + NodeModulesSegment.Length);
            if (string.IsNullOrEmpty(name))
            {
                throw new InvalidDataException(LockEntryPrefix + lockPath + " names no package.");
            }

            return name;
        }

        private static string? ReadIntegrity(JsonElement entry)
        {
            if (entry.TryGetProperty("integrity", out JsonElement integrity) && integrity.ValueKind == JsonValueKind.String)
            {
                return integrity.GetString();
            }

            return null;
        }

        private void ReadLegacyDependencies(JsonElement dependencies, string parentPath, List<ScannedPackage> packages, bool atRoot)
        {
            foreach (JsonProperty property in dependencies.EnumerateObject())
            {
                string name = property.Name;
                JsonElement entry = property.Value;
                if (entry.ValueKind != JsonValueKind.Object)
                {
                    throw new InvalidDataException("The npm lock dependency " + name + " is not a JSON object.");
                }

                string lockPath = parentPath.Length == 0
                    ? NodeModulesSegment + name
                    : parentPath + NodeModulesSegment + name;
                if (entry.TryGetProperty("link", out JsonElement link) && link.ValueKind == JsonValueKind.True)
                {
                    continue;
                }

                string version = ReadRequiredString(entry, "version", lockPath);
                DependencyKind dependencyKind = atRoot ? DependencyKind.Direct : DependencyKind.Transitive;
                packages.Add(new ScannedPackage(
                    PackageEcosystem.Npm,
                    name,
                    version,
                    ReadIntegrity(entry),
                    dependencyKind,
                    ToRootPath(lockPath)));

                if (entry.TryGetProperty("dependencies", out JsonElement nested) && nested.ValueKind == JsonValueKind.Object)
                {
                    ReadLegacyDependencies(nested, lockPath, packages, atRoot: false);
                }
            }
        }

        private static int ReadLockfileVersion(JsonElement root)
        {
            if (!root.TryGetProperty("lockfileVersion", out JsonElement version) || version.ValueKind != JsonValueKind.Number)
            {
                throw new InvalidDataException("The npm lock file declares no numeric lockfileVersion.");
            }

            int lockfileVersion = version.GetInt32();
            if (lockfileVersion < 2)
            {
                throw new NotSupportedException(
                    "lockfileVersion " + lockfileVersion + " is not supported; regenerate the lock file with npm 7 or newer.");
            }

            return lockfileVersion;
        }

        private void ReadPackagesSection(JsonElement packagesElement, List<ScannedPackage> packages)
        {
            HashSet<string> directNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool rootDeclared = packagesElement.TryGetProperty(string.Empty, out JsonElement rootEntry);
            if (rootDeclared)
            {
                AddDeclaredNames(rootEntry, directNames);
            }

            foreach (JsonProperty property in packagesElement.EnumerateObject())
            {
                string lockPath = property.Name;
                if (lockPath.Length == 0)
                {
                    continue;
                }

                JsonElement entry = property.Value;
                if (entry.ValueKind != JsonValueKind.Object)
                {
                    throw new InvalidDataException(LockEntryPrefix + lockPath + " is not a JSON object.");
                }

                if (entry.TryGetProperty("link", out JsonElement link) && link.ValueKind == JsonValueKind.True)
                {
                    continue;
                }

                string name = DeriveNameFromLockPath(lockPath);
                string version = ReadRequiredString(entry, "version", lockPath);
                DependencyKind dependencyKind = DependencyKind.Unknown;
                if (rootDeclared)
                {
                    dependencyKind = directNames.Contains(name) ? DependencyKind.Direct : DependencyKind.Transitive;
                }

                packages.Add(new ScannedPackage(
                    PackageEcosystem.Npm,
                    name,
                    version,
                    ReadIntegrity(entry),
                    dependencyKind,
                    ToRootPath(lockPath)));
            }
        }

        private static string ReadRequiredString(JsonElement entry, string property, string lockPath)
        {
            if (!entry.TryGetProperty(property, out JsonElement value) || value.ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException(LockEntryPrefix + lockPath + " has no " + property + ".");
            }

            string text = value.GetString()!;
            if (string.IsNullOrEmpty(text))
            {
                throw new InvalidDataException(LockEntryPrefix + lockPath + " has an empty " + property + ".");
            }

            return text;
        }

        private string ToRootPath(string lockPath)
        {
            return Path.Join(rootDirectory, lockPath.Replace('/', Path.DirectorySeparatorChar));
        }
    }
}
