// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Xml;
using System.Xml.Linq;
using AnointedAutomation.Logging;

namespace AnointedAutomation.PackageScan
{
    /// <summary>
    /// Lists the single package one <c>.tgz</c> or <c>.nupkg</c> file holds. The name, version and integrity hash
    /// come from the archive itself: <c>package/package.json</c> for an npm tarball, the <c>.nuspec</c> for a
    /// NuGet package. Listing reads only that one metadata entry under the per-entry and total byte limits; the
    /// entry-count limit and the whole of the package are applied when the scanner reads the contents, where
    /// exceeding a limit makes the package unscanned.
    /// </summary>
    public sealed class ArchiveSource : IPackageSource
    {
        private const string NpmMetadataEntry = "package/package.json";

        private readonly PackageEcosystem ecosystem;
        private readonly string archivePath;
        private readonly ArchiveLimits limits;

        /// <summary>Opens one archive file.</summary>
        /// <param name="archivePath">The <c>.tgz</c> or <c>.nupkg</c> file to scan.</param>
        /// <param name="limits">The archive limits the read runs under.</param>
        /// <exception cref="ArgumentException">The path is empty or has an extension this source does not read.</exception>
        /// <exception cref="FileNotFoundException">The file does not exist.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="limits"/> is <see langword="null"/>.</exception>
        public ArchiveSource(string archivePath, ArchiveLimits limits)
        {
            if (string.IsNullOrEmpty(archivePath))
            {
                throw new ArgumentException("An archive source needs the path of the archive file.", nameof(archivePath));
            }

            if (limits == null)
            {
                throw new ArgumentNullException(nameof(limits), "An archive source needs its archive limits.");
            }

            string extension = Path.GetExtension(archivePath);
            if (string.Equals(extension, ".tgz", StringComparison.OrdinalIgnoreCase))
            {
                ecosystem = PackageEcosystem.Npm;
            }
            else if (string.Equals(extension, ".nupkg", StringComparison.OrdinalIgnoreCase))
            {
                ecosystem = PackageEcosystem.NuGet;
            }
            else
            {
                throw new ArgumentException(
                    "Only .tgz and .nupkg archives can be scanned, not " + extension + ".", nameof(archivePath));
            }

            if (!File.Exists(archivePath))
            {
                throw new FileNotFoundException("No archive at " + archivePath + ".", archivePath);
            }

            this.archivePath = archivePath;
            this.limits = limits;
            Name = Path.GetFileName(archivePath);
        }

        /// <summary>A short name for the source, used in messages and logs.</summary>
        public string Name { get; }

        /// <summary>Reads the metadata entry of the archive and returns the one package it holds.</summary>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>One package, whose root path is the archive file.</returns>
        /// <exception cref="InvalidDataException">The archive is unreadable, unsafe or holds no metadata entry.</exception>
        public IReadOnlyList<ScannedPackage> ListPackages(CancellationToken cancellationToken)
        {
            (string name, string version) = ReadMetadata(cancellationToken);
            ScannedPackage package = new ScannedPackage(
                ecosystem,
                name,
                version,
                ReadIntegrityHash(cancellationToken),
                DependencyKind.Unknown,
                archivePath);
            return new ScannedPackage[] { package };
        }

        private static XElement? FindChild(XElement parent, string localName)
        {
            return parent.Elements().FirstOrDefault(child => string.Equals(child.Name.LocalName, localName, StringComparison.Ordinal));
        }

        private string ReadIntegrityHash(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using FileStream file = new FileStream(archivePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            byte[] hash = ecosystem == PackageEcosystem.Npm ? SHA256.HashData(file) : SHA512.HashData(file);
            string algorithm = ecosystem == PackageEcosystem.Npm ? "sha256" : "sha512";
            return algorithm + "-" + Convert.ToBase64String(hash);
        }

        private (string Name, string Version) ReadMetadata(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (ecosystem == PackageEcosystem.Npm)
            {
                ArchiveEntry? entry = ArchiveReader.ReadFirst(
                    archivePath,
                    path => string.Equals(path, NpmMetadataEntry, StringComparison.Ordinal),
                    limits,
                    cancellationToken);
                if (entry == null)
                {
                    throw new InvalidDataException("The tarball " + archivePath + " holds no " + NpmMetadataEntry + ".");
                }

                return ReadPackageJson(entry);
            }

            ArchiveEntry? nuspec = ArchiveReader.ReadFirst(
                archivePath,
                path => path.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase),
                limits,
                cancellationToken);
            if (nuspec == null)
            {
                throw new InvalidDataException("The package " + archivePath + " holds no .nuspec file.");
            }

            return ReadNuspec(nuspec);
        }

        private static (string Name, string Version) ReadNuspec(ArchiveEntry entry)
        {
            XDocument document;
            try
            {
                document = XDocument.Parse(Encoding.UTF8.GetString(entry.Data));
            }
            catch (XmlException ex)
            {
                LogMessage.Warning("The nuspec inside the archive is not valid XML: " + ex.Message, ("entry", entry.Path));
                throw new InvalidDataException("The nuspec inside the archive is not valid XML: " + ex.Message, ex);
            }

            if (document.Root == null)
            {
                throw new InvalidDataException("The nuspec inside the archive has no root element.");
            }

            XElement? metadata = FindChild(document.Root, "metadata");
            if (metadata == null)
            {
                throw new InvalidDataException("The nuspec inside the archive declares no metadata element.");
            }

            XElement? id = FindChild(metadata, "id");
            XElement? version = FindChild(metadata, "version");
            if (id == null || version == null)
            {
                throw new InvalidDataException("The nuspec inside the archive declares no id and version.");
            }

            string name = id.Value.Trim();
            string versionText = version.Value.Trim();
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(versionText))
            {
                throw new InvalidDataException("The nuspec inside the archive declares an empty id or version.");
            }

            return (name, versionText);
        }

        private static (string Name, string Version) ReadPackageJson(ArchiveEntry entry)
        {
            using JsonDocument document = JsonDocument.Parse(entry.Data, new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Disallow,
                AllowTrailingCommas = false,
            });
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("The package.json inside " + entry.Path + " is not a JSON object.");
            }

            return (ReadRequiredString(root, "name"), ReadRequiredString(root, "version"));
        }

        private static string ReadRequiredString(JsonElement root, string property)
        {
            if (!root.TryGetProperty(property, out JsonElement value) || value.ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException("The package.json inside the archive declares no " + property + ".");
            }

            string text = value.GetString()!;
            if (string.IsNullOrEmpty(text))
            {
                throw new InvalidDataException("The package.json inside the archive declares an empty " + property + ".");
            }

            return text;
        }
    }
}
