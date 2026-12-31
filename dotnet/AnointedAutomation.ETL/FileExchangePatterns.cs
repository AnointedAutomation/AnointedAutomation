// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace AnointedAutomation.ETL
{
    /// <summary>Glob matching for exchange paths. <c>**</c> crosses separators, <c>*</c> stays within a segment and <c>?</c> matches one character.</summary>
    public static class FilePatternMatcher
    {
        private static readonly ConcurrentDictionary<string, Regex> Regexes = new ConcurrentDictionary<string, Regex>(StringComparer.Ordinal);

        /// <summary>Returns true when the relative path matches any pattern. A pattern without a separator also matches the file name.</summary>
        /// <param name="relativePath">The path relative to the root, using forward slashes.</param>
        /// <param name="patterns">The glob patterns.</param>
        public static bool IsMatch(string relativePath, IEnumerable<string> patterns)
        {
            if (string.IsNullOrEmpty(relativePath) || patterns == null)
            {
                return false;
            }

            string fileName = Path.GetFileName(relativePath.Replace('\\', '/'));
            foreach (string pattern in patterns)
            {
                if (string.IsNullOrWhiteSpace(pattern))
                {
                    continue;
                }

                Regex regex = GetRegex(pattern);
                if (regex.IsMatch(relativePath))
                {
                    return true;
                }

                if (pattern.IndexOf('/') < 0 && regex.IsMatch(fileName))
                {
                    return true;
                }
            }

            return false;
        }

        private static Regex GetRegex(string pattern)
        {
            return Regexes.GetOrAdd(pattern, BuildRegex);
        }

        private static Regex BuildRegex(string pattern)
        {
            if (string.IsNullOrEmpty(pattern))
            {
                return new Regex("$^", RegexOptions.CultureInvariant);
            }

            StringBuilder builder = new StringBuilder("^");
            int i = 0;
            while (i < pattern.Length)
            {
                if (pattern[i] == '*' && i + 1 < pattern.Length && pattern[i + 1] == '*')
                {
                    i += 2;
                    if (i < pattern.Length && pattern[i] == '/')
                    {
                        builder.Append("(?:.*/)?");
                        i++;
                    }
                    else
                    {
                        builder.Append(".*");
                    }

                    continue;
                }

                if (pattern[i] == '*')
                {
                    builder.Append("[^/]*");
                    i++;
                    continue;
                }

                if (pattern[i] == '?')
                {
                    builder.Append("[^/]");
                    i++;
                    continue;
                }

                builder.Append(Regex.Escape(pattern[i].ToString()));
                i++;
            }

            builder.Append('$');
            return new Regex(builder.ToString(), RegexOptions.CultureInvariant);
        }
    }

    /// <summary>Path traversal and symlink defenses shared by local and remote transports.</summary>
    public static class FileExchangePathSecurity
    {
        /// <summary>Normalizes a relative path and rejects absolute paths, traversal, empty segments and control characters.</summary>
        /// <param name="relativePath">The relative path to normalize.</param>
        /// <returns>The normalized relative path using forward slashes.</returns>
        /// <exception cref="ArgumentException">Thrown when the path is absolute, contains traversal or is otherwise invalid.</exception>
        public static string NormalizeRelativePath(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                throw new ArgumentException("The relative path must not be empty.", nameof(relativePath));
            }

            if (relativePath.IndexOf('\0') >= 0)
            {
                throw new ArgumentException("The relative path contains a null character.", nameof(relativePath));
            }

            string replaced = relativePath.Replace('\\', '/');
            if (replaced.StartsWith("/", StringComparison.Ordinal) || replaced.StartsWith("\\", StringComparison.Ordinal))
            {
                throw new ArgumentException("The relative path must not be absolute.", nameof(relativePath));
            }

            if (replaced.Length > 1 && replaced[1] == ':')
            {
                throw new ArgumentException("The relative path must not contain a drive prefix.", nameof(relativePath));
            }

            List<string> segments = new List<string>();
            string[] parts = replaced.Split('/');
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.Length == 0)
                {
                    continue;
                }

                if (string.Equals(part, ".", StringComparison.Ordinal))
                {
                    continue;
                }

                if (string.Equals(part, "..", StringComparison.Ordinal))
                {
                    throw new ArgumentException("The relative path must not contain '..'.", nameof(relativePath));
                }

                foreach (char c in part)
                {
                    if (char.IsControl(c))
                    {
                        throw new ArgumentException("The relative path contains a control character.", nameof(relativePath));
                    }
                }

                segments.Add(part);
            }

            if (segments.Count == 0)
            {
                throw new ArgumentException("The relative path must contain a file name.", nameof(relativePath));
            }

            return string.Join("/", segments);
        }

        /// <summary>Returns true when fullPath is root or below it. Both paths must be fully qualified and non-empty.</summary>
        public static bool IsInside(string fullPath, string root)
        {
            if (string.IsNullOrWhiteSpace(fullPath) || string.IsNullOrWhiteSpace(root))
            {
                return false;
            }

            string full;
            string rootFull;
            try
            {
                full = Path.GetFullPath(fullPath);
                rootFull = Path.GetFullPath(root);
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                return false;
            }
            catch (PathTooLongException)
            {
                return false;
            }

            string trimmedRoot = Path.TrimEndingDirectorySeparator(rootFull);
            if (string.Equals(full, trimmedRoot, StringComparison.Ordinal))
            {
                return true;
            }

            string prefix = trimmedRoot.EndsWith(Path.DirectorySeparatorChar)
                ? trimmedRoot
                : trimmedRoot + Path.DirectorySeparatorChar;
            return full.StartsWith(prefix, StringComparison.Ordinal);
        }

        /// <summary>Resolves a local path and its existing parent links, returning false when any component is a link or invalid.</summary>
        public static bool ResolveLocalPath(string path, out string resolved)
        {
            resolved = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            string full;
            try
            {
                full = Path.GetFullPath(path);
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                return false;
            }
            catch (PathTooLongException)
            {
                return false;
            }

            string root = Path.GetPathRoot(full) ?? string.Empty;
            if (string.IsNullOrEmpty(root))
            {
                return false;
            }

            string remainder = full.Substring(root.Length);
            string[] parts = remainder.Split(
                new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                StringSplitOptions.RemoveEmptyEntries);
            string current = root;
            for (int i = 0; i < parts.Length; i++)
            {
                string candidate = Path.Combine(current, parts[i]);
                string? linkTarget = TryGetLinkTarget(candidate);
                if (linkTarget != null)
                {
                    resolved = string.Empty;
                    return false;
                }

                current = candidate;
            }

            resolved = current;
            return true;
        }

        /// <summary>Returns true when path is root or below it after resolving every existing component, and rejects symbolic links.</summary>
        public static bool EnsureLocalInsideRoot(string root, string path)
        {
            if (!IsInside(path, root))
            {
                return false;
            }

            return ResolveLocalPath(path, out _);
        }

        /// <summary>Normalizes and validates a remote path below an absolute root.</summary>
        public static string EnsureRemotePath(string root, string relativeOrFullPath)
        {
            if (string.IsNullOrWhiteSpace(root))
            {
                throw new ArgumentException("The remote root must not be empty.", nameof(root));
            }

            string relative = NormalizeRelativePath(relativeOrFullPath);
            string trimmedRoot = root.Replace('\\', '/').TrimEnd('/');
            if (trimmedRoot.Length == 0)
            {
                throw new ArgumentException("The remote root must not be empty.", nameof(root));
            }

            if (!trimmedRoot.StartsWith("/", StringComparison.Ordinal))
            {
                throw new ArgumentException("The remote root must be absolute.", nameof(root));
            }

            return trimmedRoot + "/" + relative;
        }

        /// <summary>Returns true when a remote path is root or below it using slash-separated paths.</summary>
        public static bool IsRemoteInside(string root, string path)
        {
            if (string.IsNullOrWhiteSpace(root) || string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            string trimmedRoot = root.Replace('\\', '/').TrimEnd('/');
            string trimmedPath = path.Replace('\\', '/');
            if (string.Equals(trimmedRoot, trimmedPath, StringComparison.Ordinal))
            {
                return true;
            }

            string prefix = trimmedRoot.EndsWith("/", StringComparison.Ordinal)
                ? trimmedRoot
                : trimmedRoot + "/";
            return trimmedPath.StartsWith(prefix, StringComparison.Ordinal);
        }

        private static string? TryGetLinkTarget(string path)
        {
            try
            {
                FileSystemInfo info = Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path);
                return info.LinkTarget;
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
            catch (NotSupportedException)
            {
                return null;
            }
        }
    }
}