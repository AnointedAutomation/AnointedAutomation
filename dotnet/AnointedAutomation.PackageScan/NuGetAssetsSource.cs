// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using AnointedAutomation.Logging;

namespace AnointedAutomation.PackageScan
{
    /// <summary>
    /// Lists the packages an <c>obj/project.assets.json</c> restore graph records, with the package folders that
    /// file names under <c>packageFolders</c>. Direct packages come from the declared project dependencies; every
    /// other library in the graph is transitive. A package whose folder is absent is still listed, and the scanner
    /// reports it as unscanned.
    /// </summary>
    public sealed class NuGetAssetsSource : IPackageSource
    {
        private const string AssetsFilePrefix = "The NuGet assets file ";
        private const string LibraryPrefix = "The NuGet library ";

        private readonly string assetsFilePath;

        /// <summary>Opens one restore graph.</summary>
        /// <param name="assetsFilePath">The path of the <c>project.assets.json</c> file to read.</param>
        /// <exception cref="ArgumentException"><paramref name="assetsFilePath"/> is empty.</exception>
        /// <exception cref="FileNotFoundException">The file does not exist.</exception>
        public NuGetAssetsSource(string assetsFilePath)
        {
            if (string.IsNullOrEmpty(assetsFilePath))
            {
                throw new ArgumentException("A NuGet assets source needs the path of project.assets.json.", nameof(assetsFilePath));
            }

            if (!File.Exists(assetsFilePath))
            {
                throw new FileNotFoundException("No project.assets.json at " + assetsFilePath + ".", assetsFilePath);
            }

            this.assetsFilePath = assetsFilePath;
            Name = "project.assets.json";
        }

        /// <summary>A short name for the source, used in messages and logs.</summary>
        public string Name { get; }

        /// <summary>Reads the restore graph and returns every package library, ordered by package folder path.</summary>
        /// <param name="cancellationToken">Cancels the listing.</param>
        /// <returns>The package libraries the graph records, including ones missing on disk.</returns>
        /// <exception cref="OperationCanceledException">The listing was cancelled.</exception>
        /// <exception cref="InvalidDataException">The file is not a usable <c>project.assets.json</c>.</exception>
        public IReadOnlyList<ScannedPackage> ListPackages(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using JsonDocument document = ParseAssetsDocument();
            JsonElement root = document.RootElement;
            IReadOnlyList<string> packageFolders = ReadPackageFolders(root);
            HashSet<string> directNames = ReadDirectNames(root);
            if (!root.TryGetProperty("libraries", out JsonElement libraries) || libraries.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException(AssetsFilePrefix + assetsFilePath + " declares no libraries.");
            }

            List<ScannedPackage> packages = new List<ScannedPackage>();
            foreach (JsonProperty property in libraries.EnumerateObject())
            {
                ScannedPackage? package = ReadLibrary(property, packageFolders, directNames);
                if (package != null)
                {
                    packages.Add(package);
                }
            }

            packages.Sort(CompareByRootPath);
            return packages;
        }

        private static void AddNames(JsonElement element, HashSet<string> directNames)
        {
            directNames.UnionWith(element.EnumerateObject().Select(dependency => dependency.Name));
        }

        private static DependencyKind Classify(HashSet<string> directNames, string name)
        {
            if (directNames.Count == 0)
            {
                return DependencyKind.Unknown;
            }

            return directNames.Contains(name) ? DependencyKind.Direct : DependencyKind.Transitive;
        }

        private static int CompareByRootPath(ScannedPackage left, ScannedPackage right)
        {
            return string.CompareOrdinal(left.RootPath, right.RootPath);
        }

        private JsonDocument ParseAssetsDocument()
        {
            string json = ReadAssetsText();
            try
            {
                return JsonDocument.Parse(json, new JsonDocumentOptions
                {
                    CommentHandling = JsonCommentHandling.Disallow,
                    AllowTrailingCommas = false,
                });
            }
            catch (JsonException ex)
            {
                string message = AssetsFilePrefix + assetsFilePath + " is not valid JSON: " + ex.Message;
                LogMessage.Warning(message, ("assetsFile", assetsFilePath));
                throw new InvalidDataException(message, ex);
            }
        }

        private string ReadAssetsText()
        {
            try
            {
                return File.ReadAllText(assetsFilePath);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                LogMessage.Warning("Could not read the NuGet assets file: " + ex.GetType().Name + ": " + ex.Message,
                    ("assetsFile", assetsFilePath));
                throw new InvalidDataException("Could not read " + assetsFilePath + ": " + ex.Message, ex);
            }
        }

        private static bool ReadDependencyGroupNames(JsonElement root, HashSet<string> directNames)
        {
            if (!root.TryGetProperty("projectFileDependencyGroups", out JsonElement groups) || groups.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            bool found = false;
            foreach (JsonElement group in groups.EnumerateObject().Select(property => property.Value))
            {
                if (group.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement requirement in group.EnumerateArray())
                {
                    if (requirement.ValueKind != JsonValueKind.String)
                    {
                        continue;
                    }

                    string name = ReadRequirementName(requirement.GetString()!);
                    if (name.Length > 0)
                    {
                        found = true;
                        directNames.Add(name);
                    }
                }
            }

            return found;
        }

        private HashSet<string> ReadDirectNames(JsonElement root)
        {
            HashSet<string> directNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool foundSection = ReadFrameworkNames(root, directNames);
            if (ReadProjectNames(root, directNames))
            {
                foundSection = true;
            }

            if (ReadDependencyGroupNames(root, directNames))
            {
                foundSection = true;
            }

            if (!foundSection)
            {
                throw new InvalidDataException(
                    AssetsFilePrefix + assetsFilePath + " declares no project dependencies to tell direct packages from transitive ones.");
            }

            return directNames;
        }

        private static bool ReadFrameworkNames(JsonElement root, HashSet<string> directNames)
        {
            if (!root.TryGetProperty("project", out JsonElement project) || project.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (!project.TryGetProperty("frameworks", out JsonElement frameworks) || frameworks.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            bool found = false;
            foreach (JsonProperty framework in frameworks.EnumerateObject())
            {
                if (framework.Value.TryGetProperty("dependencies", out JsonElement dependencies)
                    && dependencies.ValueKind == JsonValueKind.Object)
                {
                    found = true;
                    AddNames(dependencies, directNames);
                }
            }

            return found;
        }

        private static string? ReadIntegrity(JsonElement library)
        {
            if (library.TryGetProperty("sha512", out JsonElement sha512) && sha512.ValueKind == JsonValueKind.String)
            {
                string value = sha512.GetString()!;
                if (string.IsNullOrEmpty(value))
                {
                    return null;
                }

                return "sha512-" + value;
            }

            return null;
        }

        private static ScannedPackage? ReadLibrary(JsonProperty property, IReadOnlyList<string> packageFolders, HashSet<string> directNames)
        {
            JsonElement library = property.Value;
            if (library.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException(LibraryPrefix + property.Name + " is not a JSON object.");
            }

            if (!library.TryGetProperty("type", out JsonElement type) || type.ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException(LibraryPrefix + property.Name + " declares no type.");
            }

            if (!string.Equals(type.GetString(), "package", StringComparison.Ordinal))
            {
                return null;
            }

            (string name, string version) = SplitLibraryKey(property.Name);
            string libraryPath = ReadRequiredString(library, "path", property.Name);
            return new ScannedPackage(
                PackageEcosystem.NuGet,
                name,
                version,
                ReadIntegrity(library),
                Classify(directNames, name),
                ResolvePackageDirectory(packageFolders, libraryPath));
        }

        private IReadOnlyList<string> ReadPackageFolders(JsonElement root)
        {
            if (!root.TryGetProperty("packageFolders", out JsonElement folders) || folders.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException(AssetsFilePrefix + assetsFilePath + " declares no packageFolders.");
            }

            List<string> paths = folders.EnumerateObject()
                .Select(property => property.Name)
                .Where(name => !string.IsNullOrEmpty(name))
                .ToList();
            if (paths.Count == 0)
            {
                throw new InvalidDataException(AssetsFilePrefix + assetsFilePath + " names no package folder.");
            }

            paths.Sort(StringComparer.Ordinal);
            return paths;
        }

        private static bool ReadProjectNames(JsonElement root, HashSet<string> directNames)
        {
            if (!root.TryGetProperty("project", out JsonElement project) || project.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (!project.TryGetProperty("dependencies", out JsonElement dependencies) || dependencies.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            AddNames(dependencies, directNames);
            return true;
        }

        private static string ReadRequiredString(JsonElement library, string property, string libraryKey)
        {
            if (!library.TryGetProperty(property, out JsonElement value) || value.ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException(LibraryPrefix + libraryKey + " has no " + property + ".");
            }

            string text = value.GetString()!;
            if (string.IsNullOrEmpty(text))
            {
                throw new InvalidDataException(LibraryPrefix + libraryKey + " has an empty " + property + ".");
            }

            return text;
        }

        private static string ReadRequirementName(string requirement)
        {
            int end = requirement.IndexOfAny(new[] { ' ', '<', '=', '>', '(' });
            return end < 0 ? requirement : requirement.Substring(0, end);
        }

        private static string ResolvePackageDirectory(IReadOnlyList<string> packageFolders, string libraryPath)
        {
            foreach (string folder in packageFolders)
            {
                string candidate = Path.Join(folder, libraryPath.Replace('/', Path.DirectorySeparatorChar));
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }
            }

            return Path.Join(packageFolders[0], libraryPath.Replace('/', Path.DirectorySeparatorChar));
        }

        private static (string Name, string Version) SplitLibraryKey(string key)
        {
            int index = key.LastIndexOf('/');
            if (index <= 0 || index == key.Length - 1)
            {
                throw new InvalidDataException("The NuGet library key " + key + " is not in Name/Version form.");
            }

            return (key.Substring(0, index), key.Substring(index + 1));
        }
    }
}
