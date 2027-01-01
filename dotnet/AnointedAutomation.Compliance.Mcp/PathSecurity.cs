// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Compliance.Mcp
{
    /// <summary>
    /// Normalizes and validates local paths against approved roots. Rejects traversal, ambiguity and reparse-point escapes before any file access.
    /// </summary>
    internal static class PathSecurity
    {
        /// <summary>
        /// Checks whether a path contains any reparse point from the approved root down to the target.
        /// </summary>
        /// <param name="root">The approved root.</param>
        /// <param name="target">The target path.</param>
        /// <returns>True if a reparse point is found.</returns>
        public static bool ContainsReparsePoint(string root, string target)
        {
            string normalizedRoot = NormalizeDirectory(root);
            string normalizedTarget = Path.GetFullPath(target);
            if (!IsUnderRoot(normalizedRoot, normalizedTarget))
            {
                return true;
            }

            if (IsReparsePoint(normalizedRoot))
            {
                return true;
            }

            string relative = normalizedTarget.Length == normalizedRoot.Length
                ? string.Empty
                : normalizedTarget.Substring(normalizedRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (relative.Length == 0)
            {
                return false;
            }

            string current = normalizedRoot;
            string[] parts = relative.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string part in parts)
            {
                current = Path.Combine(current, part);
                if (Path.Exists(current) && IsReparsePoint(current))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Normalizes a directory path to a full path without a trailing separator (except a root).
        /// </summary>
        /// <param name="path">The path.</param>
        /// <returns>The normalized path.</returns>
        public static string NormalizeDirectory(string path)
        {
            string full = Path.GetFullPath(path);
            return TrimTrailingSeparators(full);
        }

        /// <summary>
        /// Resolves a requested directory under an approved root.
        /// </summary>
        /// <param name="requestedPath">The caller-supplied path.</param>
        /// <param name="allowedRoots">Approved roots.</param>
        /// <param name="mustExist">Whether the path must exist.</param>
        /// <param name="resolved">The resolved full path.</param>
        /// <param name="error">The refusal reason.</param>
        /// <returns>True when approved.</returns>
        public static bool TryResolveDirectory(string? requestedPath, IReadOnlyList<string> allowedRoots, bool mustExist, out string resolved, out string error)
        {
            resolved = string.Empty;
            if (!TryNormalizeAbsolutePath(requestedPath, "A path is required.", "The path is not valid.", "The path must be absolute.", out string full, out error))
            {
                return false;
            }

            if (!TryFindRoot(full, allowedRoots, out string root))
            {
                error = "The path is outside the approved workspace roots.";
                return false;
            }

            if (ContainsReparsePoint(root, full))
            {
                error = "The path traverses a reparse point or symlink.";
                return false;
            }

            if (mustExist && !TryCanonicalizeExistingDirectory(full, allowedRoots, out full, out error))
            {
                return false;
            }

            resolved = NormalizeDirectory(full);
            return true;
        }

        /// <summary>
        /// Resolves an output artifact path under an approved root. The file may not exist yet; its parent must exist and be safe.
        /// </summary>
        /// <param name="requestedPath">The requested output path.</param>
        /// <param name="allowedRoots">Approved roots.</param>
        /// <param name="resolved">Resolved path.</param>
        /// <param name="error">Refusal reason.</param>
        /// <returns>True when approved.</returns>
        public static bool TryResolveOutputFile(string? requestedPath, IReadOnlyList<string> allowedRoots, out string resolved, out string error)
        {
            resolved = string.Empty;
            if (!TryNormalizeAbsolutePath(requestedPath, "An output path is required.", "The output path is not valid.", "The output path must be absolute.", out string full, out error))
            {
                return false;
            }

            if (!TryGetOutputParent(full, allowedRoots, out string parent, out string root, out error))
            {
                return false;
            }

            string fileName = Path.GetFileName(full);
            if (string.IsNullOrWhiteSpace(fileName))
            {
                error = "The output path must name a file.";
                return false;
            }

            string combined = Path.Combine(parent, fileName);
            if (!TryFindRoot(combined, allowedRoots, out root) || !string.Equals(root, NormalizeDirectory(root), StringComparison.Ordinal))
            {
                // root check below is authoritative; this keeps static analysis calm.
            }
            if (!TryFindRoot(combined, allowedRoots, out _))
            {
                error = "The output path resolves outside the approved workspace roots.";
                return false;
            }
            if (ContainsReparsePoint(root, combined))
            {
                error = "The output path traverses a reparse point or symlink.";
                return false;
            }

            resolved = combined;
            return true;
        }

        private static bool IsAbsolutePath(string requestedPath, string fullPath)
        {
            if (!Path.IsPathRooted(requestedPath))
            {
                return false;
            }

            if (requestedPath.StartsWith("\\", StringComparison.Ordinal) && !requestedPath.StartsWith("\\\\", StringComparison.Ordinal))
            {
                return false;
            }

            return string.Equals(Path.GetFullPath(requestedPath), fullPath, StringComparison.Ordinal);
        }

        private static bool IsReparsePoint(string path)
        {
            try
            {
                FileAttributes attributes = File.GetAttributes(path);
                return (attributes & FileAttributes.ReparsePoint) != 0;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
            {
                LogMessage.Warning("ComplianceMcp: failed to inspect reparse point state; denying path.", ex, ("path", path));
                return true;
            }
        }

        private static bool IsUnderRoot(string root, string candidate)
        {
            string normalizedRoot = TrimTrailingSeparators(Path.GetFullPath(root));
            string normalizedCandidate = TrimTrailingSeparators(Path.GetFullPath(candidate));
            if (string.Equals(normalizedRoot, normalizedCandidate, StringComparison.Ordinal))
            {
                return true;
            }

            string prefix = normalizedRoot.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? normalizedRoot
                : normalizedRoot + Path.DirectorySeparatorChar;
            return normalizedCandidate.StartsWith(prefix, StringComparison.Ordinal);
        }

        private static string TrimTrailingSeparators(string path)
        {
            string full = Path.GetFullPath(path);
            if (string.Equals(Path.GetPathRoot(full), full, StringComparison.Ordinal))
            {
                return full;
            }
            return full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        private static bool TryCanonicalizeExisting(string path, out string canonical)
        {
            canonical = string.Empty;
            try
            {
                FileSystemInfo info = Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path);
                if (!info.Exists)
                {
                    return false;
                }
                string? target = info.LinkTarget;
                if (!string.IsNullOrEmpty(target))
                {
                    return false;
                }
                canonical = info.FullName;
                return !string.IsNullOrWhiteSpace(canonical);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
            {
                LogMessage.Warning("ComplianceMcp: failed to canonicalize path; denying path.", ex, ("path", path));
                return false;
            }
        }

        private static bool TryCanonicalizeExistingDirectory(string full, IReadOnlyList<string> allowedRoots, out string canonical, out string error)
        {
            canonical = full;
            error = string.Empty;
            if (!Directory.Exists(full))
            {
                error = "The directory does not exist.";
                return false;
            }
            if (!TryCanonicalizeExisting(full, out string resolved))
            {
                error = "The path could not be resolved safely.";
                return false;
            }
            if (!TryFindRoot(resolved, allowedRoots, out string root))
            {
                error = "The path resolves outside the approved workspace roots.";
                return false;
            }
            if (ContainsReparsePoint(root, resolved))
            {
                error = "The path traverses a reparse point or symlink.";
                return false;
            }
            canonical = resolved;
            return true;
        }

        private static bool TryFindRoot(string fullPath, IReadOnlyList<string> allowedRoots, out string root)
        {
            root = string.Empty;
            List<string> ordered = new List<string>(allowedRoots);
            ordered.Sort((a, b) => b.Length.CompareTo(a.Length));
            for (int i = 0; i < ordered.Count; i++)
            {
                string allowed = ordered[i];
                if (IsUnderRoot(allowed, fullPath))
                {
                    root = allowed;
                    return true;
                }
            }
            return false;
        }

        private static bool TryGetOutputParent(string full, IReadOnlyList<string> allowedRoots, out string parent, out string root, out string error)
        {
            parent = string.Empty;
            root = string.Empty;
            error = string.Empty;
            string? parentPath = Path.GetDirectoryName(full);
            if (string.IsNullOrWhiteSpace(parentPath))
            {
                error = "The output path has no parent directory.";
                return false;
            }
            if (!TryFindRoot(full, allowedRoots, out root))
            {
                error = "The output path is outside the approved workspace roots.";
                return false;
            }
            if (ContainsReparsePoint(root, parentPath) || (File.Exists(full) && IsReparsePoint(full)) || (Directory.Exists(full) && IsReparsePoint(full)))
            {
                error = "The output path traverses a reparse point or symlink.";
                return false;
            }
            if (!Directory.Exists(parentPath))
            {
                error = "The output directory does not exist.";
                return false;
            }
            if (!TryCanonicalizeExisting(parentPath, out string canonicalParent))
            {
                error = "The output path could not be resolved safely.";
                return false;
            }
            parent = canonicalParent;
            return true;
        }

        private static bool TryNormalizeAbsolutePath(string? requestedPath, string missingError, string invalidError, string relativeError, out string full, out string error)
        {
            full = string.Empty;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(requestedPath))
            {
                error = missingError;
                return false;
            }

            try
            {
                full = Path.GetFullPath(requestedPath);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException || ex is System.Security.SecurityException)
            {
                LogMessage.Warning("ComplianceMcp: rejected invalid path.", ex);
                error = invalidError;
                return false;
            }

            if (!IsAbsolutePath(requestedPath, full))
            {
                error = relativeError;
                return false;
            }

            return true;
        }
    }
}
