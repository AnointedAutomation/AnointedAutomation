// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.PackageScan
{
    /// <summary>One installed package a source listed: what it is, where it sits on disk and how it was reached.</summary>
    public sealed class ScannedPackage
    {
        /// <summary>Creates a listed package.</summary>
        /// <param name="ecosystem">The registry the package came from.</param>
        /// <param name="name">The package name, for example <c>@scope/name</c> or <c>Newtonsoft.Json</c>.</param>
        /// <param name="version">The exact resolved version string the lock data declares.</param>
        /// <param name="integrity">The integrity hash the lock data declares, or <see langword="null"/> when it declares none.</param>
        /// <param name="dependencyKind">Whether the project declares the package directly.</param>
        /// <param name="rootPath">The package folder, or the archive file, the contents are read from.</param>
        /// <exception cref="ArgumentException"><paramref name="name"/>, <paramref name="version"/> or <paramref name="rootPath"/> is empty.</exception>
        public ScannedPackage(
            PackageEcosystem ecosystem,
            string name,
            string version,
            string? integrity,
            DependencyKind dependencyKind,
            string rootPath)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException("A scanned package needs a non-empty name.", nameof(name));
            }

            if (string.IsNullOrEmpty(version))
            {
                throw new ArgumentException("A scanned package needs a non-empty version.", nameof(version));
            }

            if (string.IsNullOrEmpty(rootPath))
            {
                throw new ArgumentException("A scanned package needs a non-empty root path.", nameof(rootPath));
            }

            Ecosystem = ecosystem;
            Name = name;
            Version = version;
            Integrity = integrity;
            DependencyKind = dependencyKind;
            RootPath = rootPath;
        }

        /// <summary>Whether the project declares the package directly.</summary>
        public DependencyKind DependencyKind { get; }

        /// <summary>The registry the package came from.</summary>
        public PackageEcosystem Ecosystem { get; }

        /// <summary>The integrity hash in <c>algorithm-base64</c> form, or <see langword="null"/> when the source declares none.</summary>
        public string? Integrity { get; }

        /// <summary>The package name as its lock data spells it.</summary>
        public string Name { get; }

        /// <summary>The package folder, or the <c>.tgz</c>/<c>.nupkg</c> file, the contents are read from.</summary>
        public string RootPath { get; }

        /// <summary>The exact resolved version.</summary>
        public string Version { get; }
    }
}
