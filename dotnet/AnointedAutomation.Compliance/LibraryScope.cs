// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Tells whether a checkout is a library: it publishes packages and ships no deployment artifact, so it runs no
    /// service of its own and a duty that belongs to the operator of the service consuming it belongs to someone else.
    /// </summary>
    internal static class LibraryScope
    {
        /// <summary>
        /// The names that show a checkout is deployed as a service rather than consumed as a package.
        /// </summary>
        private static readonly string[] HostingArtifacts =
        {
            "Dockerfile", "docker-compose.yml", "docker-compose.yaml", "compose.yml", "compose.yaml", "Procfile",
            "Chart.yaml", "kustomization.yaml", "serverless.yml", "serverless.yaml", "vercel.json", "netlify.toml",
            "fly.toml", "app.yaml", "render.yaml", "railway.json", "railway.toml", "nixpacks.toml", "app.json",
            "heroku.yml", "now.json"
        };

        /// <summary>
        /// The Kubernetes kinds that mean a manifest deploys a service, so a checkout with one is not a library even when
        /// it carries no Dockerfile.
        /// </summary>
        private static readonly Regex KubernetesWorkloadPattern = new Regex(
            @"^\s*kind:\s*(Deployment|StatefulSet|DaemonSet|ReplicaSet|Pod|CronJob|Job)\b",
            RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// The package manifest names that show a checkout ships libraries other organisations run.
        /// </summary>
        private static readonly string[] PackageManifests =
        {
            "package.json", "composer.json", "pyproject.toml", "setup.py", "pom.xml", "build.gradle", "pubspec.yaml",
            "Package.swift", "Cargo.toml", "go.mod"
        };

        /// <summary>
        /// Tells whether a checkout is a library: it publishes packages and ships no deployment artifact.
        /// </summary>
        /// <param name="context">The checkout to inspect.</param>
        /// <param name="files">The files read from the checkout, which a Kubernetes workload is recognised from.</param>
        /// <returns>True when the checkout publishes packages and declares no hosted service.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> or <paramref name="files"/> is null.</exception>
        public static bool IsLibrary(CollectorContext context, IReadOnlyList<ScannedFile> files)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            if (context.FindFiles(HostingArtifacts).Count > 0 || HasKubernetesWorkload(files))
            {
                return false;
            }

            if (context.FindFiles(PackageManifests).Count > 0)
            {
                return true;
            }

            return context.FindFilesWithExtensions(".csproj", ".fsproj", ".vbproj").Count > 0;
        }

        /// <summary>
        /// Tells whether a manifest in the checkout deploys a Kubernetes workload, which is a hosted service even when the
        /// checkout carries no Dockerfile.
        /// </summary>
        /// <param name="files">The files read from the checkout.</param>
        /// <returns>True when a Kubernetes workload manifest is present.</returns>
        private static bool HasKubernetesWorkload(IReadOnlyList<ScannedFile> files)
        {
            foreach (ScannedFile file in files)
            {
                if (!file.Path.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase)
                    && !file.Path.EndsWith(".yml", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (KubernetesWorkloadPattern.CheckedIsMatch(file.Text))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
