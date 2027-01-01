// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;

namespace AnointedAutomation.ETL
{
    /// <summary>The transport kind for a file exchange endpoint.</summary>
    public enum FileExchangeKind
    {
        /// <summary>The kind was not determined.</summary>
        Unknown = 0,
        /// <summary>A controlled local folder or file drop.</summary>
        LocalDrop = 1,
        /// <summary>SFTP, with host-key pinning or a known-hosts file.</summary>
        Sftp = 2
    }

    /// <summary>The kind of secret an SFTP endpoint resolves from an <see cref="ICredentialProvider"/>.</summary>
    public enum CredentialKind
    {
        /// <summary>The credential kind was not determined.</summary>
        Unknown = 0,
        /// <summary>The resolved secret is a password.</summary>
        Password = 1,
        /// <summary>The resolved secret is an unencrypted private key in PEM/OpenSSH format.</summary>
        PrivateKey = 2
    }

    /// <summary>How an SSH host key is trusted.</summary>
    public enum HostKeyPolicy
    {
        /// <summary>The policy was not determined.</summary>
        Unknown = 0,
        /// <summary>Reject any host key that is not explicitly pinned or present in a known-hosts file.</summary>
        RejectUnknown = 1,
        /// <summary>Require one exact SHA-256 host-key fingerprint.</summary>
        PinnedFingerprint = 2,
        /// <summary>Match the host key against an OpenSSH known-hosts file; missing entries are rejected.</summary>
        KnownHosts = 3
    }

    /// <summary>What to do when the destination already contains a file with the same relative path.</summary>
    public enum OverwritePolicy
    {
        /// <summary>The policy was not determined.</summary>
        Unknown = 0,
        /// <summary>Never replace an existing destination file; a changed source is a failure for review.</summary>
        Never = 1,
        /// <summary>Replace only when the source is newer than the published version.</summary>
        IfNewer = 2,
        /// <summary>Replace the destination file explicitly.</summary>
        Always = 3
    }

    /// <summary>What to do with superseded batch manifests and delivered files.</summary>
    public enum RetentionPolicy
    {
        /// <summary>The policy was not determined.</summary>
        Unknown = 0,
        /// <summary>Keep manifests and delivered files; only clean staging and partial temporary files.</summary>
        None = 1,
        /// <summary>Keep the newest N batch manifests and ready markers; older manifests are pruned.</summary>
        KeepGenerations = 2
    }

    /// <summary>How a source version that differs from the last published version is handled.</summary>
    public enum ReprocessPolicy
    {
        /// <summary>The policy was not determined.</summary>
        Unknown = 0,
        /// <summary>Reprocess when the content differs; skip only identical content.</summary>
        ReprocessChanged = 1,
        /// <summary>Skip any file that is unchanged; different content still follows the overwrite policy.</summary>
        SkipUnchanged = 2
    }

    /// <summary>How duplicate source files are handled.</summary>
    public enum DuplicateFilePolicy
    {
        /// <summary>The policy was not determined.</summary>
        Unknown = 0,
        /// <summary>Fail when duplicate names have different content; skip identical content duplicates.</summary>
        Error = 1,
        /// <summary>Skip identical content duplicates; different content under the same name is a failure.</summary>
        Skip = 2,
        /// <summary>Process every source entry, including duplicates.</summary>
        ProcessEach = 3
    }

    /// <summary>The final status of one source file in an exchange run.</summary>
    public enum FileTransferStatus
    {
        /// <summary>The status was not determined.</summary>
        Unknown = 0,
        /// <summary>The file was discovered but not staged.</summary>
        Discovered = 1,
        /// <summary>The file was staged with a verified checksum.</summary>
        Staged = 2,
        /// <summary>The file was transferred to the destination.</summary>
        Transferred = 3,
        /// <summary>The destination file was re-read and verified.</summary>
        Verified = 4,
        /// <summary>The destination file is published and included in the manifest.</summary>
        Published = 5,
        /// <summary>The file was skipped because identical content was already published.</summary>
        SkippedUnchanged = 6,
        /// <summary>The file was skipped as a duplicate of another source file.</summary>
        SkippedDuplicate = 7,
        /// <summary>The file failed and no final artifact was published for it.</summary>
        Failed = 8,
        /// <summary>The run was cancelled before the file completed.</summary>
        Canceled = 9,
        /// <summary>The file needs operator review and was not published.</summary>
        Quarantined = 10
    }

    /// <summary>The final status of an exchange run.</summary>
    public enum FileExchangeStatus
    {
        /// <summary>The status was not determined.</summary>
        Unknown = 0,
        /// <summary>Every source entry was processed and the manifest and ready marker were published.</summary>
        Completed = 1,
        /// <summary>The run finished with per-entry failures or quarantines; no ready marker was published.</summary>
        CompletedWithErrors = 2,
        /// <summary>The run was cancelled.</summary>
        Canceled = 3,
        /// <summary>The run failed before a complete manifest could be published.</summary>
        Failed = 4
    }

    /// <summary>The relationship of a source or delivered file during reconciliation.</summary>
    public enum ReconciliationStatus
    {
        /// <summary>The relationship was not determined.</summary>
        Unknown = 0,
        /// <summary>The source file is not in the current delivery manifest.</summary>
        Missing = 1,
        /// <summary>The source content differs from the delivered content.</summary>
        Changed = 2,
        /// <summary>The source content matches the delivered content.</summary>
        Unchanged = 3,
        /// <summary>The delivery contains a file that is not in the source.</summary>
        Extra = 4,
        /// <summary>The source or delivery contains duplicate content.</summary>
        Duplicate = 5
    }

    /// <summary>The atomicity guarantee of a publish operation.</summary>
    public enum Atomicity
    {
        /// <summary>The provider guarantee was not determined.</summary>
        Unknown = 0,
        /// <summary>The local rename is atomic on one volume.</summary>
        RenameAtomic = 1,
        /// <summary>The file was uploaded to a temporary name and renamed by the provider.</summary>
        UploadThenRename = 2,
        /// <summary>The provider has no rename guarantee; delivery is gated by the ready marker.</summary>
        ReadyMarker = 3,
        /// <summary>No atomicity guarantee.</summary>
        None = 4
    }

    /// <summary>Options that bound and shape one file exchange.</summary>
    public sealed class FileExchangeOptions
    {
        private static readonly string[] DefaultExcludes = new string[]
        {
            "*.part",
            "*.tmp",
            "*.trial",
            "manifest.json",
            "manifest-*.json",
            "ready",
            "ready.txt",
            "ready-*",
            ".exchange-state.json",
            "manifests/**",
            "**/.exchange-*"
        };

        /// <summary>Gets or sets the glob patterns for source files to include. Default <c>*</c>.</summary>
        public IReadOnlyList<string> IncludePatterns { get; set; } = new[] { "*" };

        /// <summary>Gets or sets the glob patterns to exclude. Default excludes partial/temporary files, manifests, ready markers and state.</summary>
        public IReadOnlyList<string> ExcludePatterns { get; set; } = DefaultExcludes;

        /// <summary>Gets or sets the maximum size of one source file in bytes. Default 1 GiB.</summary>
        public long MaxFileSizeBytes { get; set; } = 1024L * 1024L * 1024L;

        /// <summary>Gets or sets the maximum total size of one batch in bytes. Default 4 GiB.</summary>
        public long MaxTotalBytes { get; set; } = 4L * 1024L * 1024L * 1024L;

        /// <summary>Gets or sets the maximum number of files processed concurrently. Default 4.</summary>
        public int MaxConcurrentFiles { get; set; } = 4;

        /// <summary>Gets or sets the maximum retry attempts per file after the first attempt. Default 3.</summary>
        public int MaxRetries { get; set; } = 3;

        /// <summary>Gets or sets the initial retry delay. Default 250 ms.</summary>
        public TimeSpan RetryDelay { get; set; } = TimeSpan.FromMilliseconds(250);

        /// <summary>Gets or sets the retry delay multiplier after each failed attempt. Default 2.</summary>
        public double RetryBackoffFactor { get; set; } = 2.0;

        /// <summary>Gets or sets the maximum time for one file transfer including retries. Default 10 minutes.</summary>
        public TimeSpan TransferTimeout { get; set; } = TimeSpan.FromMinutes(10);

        /// <summary>Gets or sets the maximum time to establish an SFTP connection. Default 30 seconds.</summary>
        public TimeSpan ConnectionTimeout { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>Gets or sets the number of consecutive stable observations required before a source file is complete. Default 2.</summary>
        public int StabilityStableChecks { get; set; } = 2;

        /// <summary>Gets or sets the delay between stability observations. Default 250 ms.</summary>
        public TimeSpan StabilityInterval { get; set; } = TimeSpan.FromMilliseconds(250);

        /// <summary>Gets or sets the maximum time to wait for a source file to become stable. Default 30 seconds.</summary>
        public TimeSpan StabilityTimeout { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>Gets or sets whether to wait for a source file to stop changing. Default true.</summary>
        public bool WaitForStability { get; set; } = true;

        /// <summary>Gets or sets the checksum algorithm. Default SHA-256.</summary>
        public ChecksumAlgorithm ChecksumAlgorithm { get; set; } = ChecksumAlgorithm.Sha256;

        /// <summary>Gets or sets whether to verify a published file by re-reading it. Default true.</summary>
        public bool VerifyChecksums { get; set; } = true;

        /// <summary>Gets or sets the overwrite policy for an existing destination file. Default Never.</summary>
        public OverwritePolicy OverwritePolicy { get; set; } = OverwritePolicy.Never;

        /// <summary>Gets or sets the retention policy for batch manifests. Default None.</summary>
        public RetentionPolicy RetentionPolicy { get; set; } = RetentionPolicy.None;

        /// <summary>Gets or sets the number of batch generations to keep when retention is KeepGenerations. Default 10.</summary>
        public int RetainedGenerations { get; set; } = 10;

        /// <summary>Gets or sets how changed source versions are handled. Default ReprocessChanged.</summary>
        public ReprocessPolicy ReprocessPolicy { get; set; } = ReprocessPolicy.ReprocessChanged;

        /// <summary>Gets or sets how duplicate source files are handled. Default Error for different content.</summary>
        public DuplicateFilePolicy DuplicateFilePolicy { get; set; } = DuplicateFilePolicy.Error;

        /// <summary>Gets or sets whether to write the current batch manifest. Default true.</summary>
        public bool WriteManifest { get; set; } = true;

        /// <summary>Gets or sets whether to write the ready marker last. Default true.</summary>
        public bool WriteReadyMarker { get; set; } = true;

        /// <summary>Gets or sets whether to delete files published by a failed batch. Default true.</summary>
        public bool RollbackOnFailure { get; set; } = true;

        /// <summary>Gets or sets whether to clean staging and temporary files after the run. Default true.</summary>
        public bool CleanStagingOnFailure { get; set; } = true;

        /// <summary>Gets or sets whether to move the source after a successful transfer. Default false; moving is never implicit.</summary>
        public bool MoveSource { get; set; }

        /// <summary>Gets or sets whether symbolic links are followed. Default false; links are rejected for safety.</summary>
        public bool AllowSymlinks { get; set; }

        /// <summary>Gets or sets whether hidden files and directories are included. Default false.</summary>
        public bool IncludeHidden { get; set; }

        /// <summary>Gets or sets whether an empty batch publishes a manifest and ready marker. Default true.</summary>
        public bool PublishEmptyBatch { get; set; } = true;

        /// <summary>Gets or sets the manifest file name in the delivery root. Default manifest.json.</summary>
        public string ManifestFileName { get; set; } = "manifest.json";

        /// <summary>Gets or sets the ready marker file name in the delivery root. Default ready.</summary>
        public string ReadyMarkerName { get; set; } = "ready";

        /// <summary>Gets or sets the folder for historical batch manifests. Default manifests.</summary>
        public string ManifestHistoryFolderName { get; set; } = "manifests";

        /// <summary>Gets or sets the state file name in the delivery root. Default .exchange-state.json.</summary>
        public string StateFileName { get; set; } = ".exchange-state.json";

        /// <summary>Gets or sets the state file name for the last completed batch. Default .exchange-last-batch.json.</summary>
        public string LastBatchFileName { get; set; } = ".exchange-last-batch.json";

        /// <summary>Gets or sets the maximum number of errors retained in a result. Default 1000.</summary>
        public int MaxErrors { get; set; } = 1000;

        /// <summary>Validates the options and throws a clear error when required values are missing or invalid.</summary>
        /// <exception cref="ArgumentException">Thrown when a value is invalid or a required value is missing.</exception>
        public void Validate()
        {
            if (MaxFileSizeBytes <= 0)
            {
                throw new ArgumentException("MaxFileSizeBytes must be greater than zero.", nameof(MaxFileSizeBytes));
            }

            if (MaxTotalBytes <= 0)
            {
                throw new ArgumentException("MaxTotalBytes must be greater than zero.", nameof(MaxTotalBytes));
            }

            if (MaxConcurrentFiles < 1)
            {
                throw new ArgumentException("MaxConcurrentFiles must be at least 1.", nameof(MaxConcurrentFiles));
            }

            if (MaxRetries < 0)
            {
                throw new ArgumentException("MaxRetries cannot be negative.", nameof(MaxRetries));
            }

            if (RetryDelay < TimeSpan.Zero)
            {
                throw new ArgumentException("RetryDelay cannot be negative.", nameof(RetryDelay));
            }

            if (RetryBackoffFactor < 1.0)
            {
                throw new ArgumentException("RetryBackoffFactor must be at least 1.", nameof(RetryBackoffFactor));
            }

            if (TransferTimeout <= TimeSpan.Zero)
            {
                throw new ArgumentException("TransferTimeout must be greater than zero.", nameof(TransferTimeout));
            }

            if (ConnectionTimeout <= TimeSpan.Zero)
            {
                throw new ArgumentException("ConnectionTimeout must be greater than zero.", nameof(ConnectionTimeout));
            }

            if (StabilityStableChecks < 1)
            {
                throw new ArgumentException("StabilityStableChecks must be at least 1.", nameof(StabilityStableChecks));
            }

            if (StabilityInterval <= TimeSpan.Zero)
            {
                throw new ArgumentException("StabilityInterval must be greater than zero.", nameof(StabilityInterval));
            }

            if (StabilityTimeout <= TimeSpan.Zero)
            {
                throw new ArgumentException("StabilityTimeout must be greater than zero.", nameof(StabilityTimeout));
            }

            if (RetainedGenerations < 1)
            {
                throw new ArgumentException("RetainedGenerations must be at least 1.", nameof(RetainedGenerations));
            }

            if (MaxErrors < 1)
            {
                throw new ArgumentException("MaxErrors must be at least 1.", nameof(MaxErrors));
            }

            if (string.IsNullOrWhiteSpace(ManifestFileName))
            {
                throw new ArgumentException("ManifestFileName must not be empty.", nameof(ManifestFileName));
            }

            if (string.IsNullOrWhiteSpace(ReadyMarkerName))
            {
                throw new ArgumentException("ReadyMarkerName must not be empty.", nameof(ReadyMarkerName));
            }

            if (string.IsNullOrWhiteSpace(ManifestHistoryFolderName))
            {
                throw new ArgumentException("ManifestHistoryFolderName must not be empty.", nameof(ManifestHistoryFolderName));
            }

            if (string.IsNullOrWhiteSpace(StateFileName))
            {
                throw new ArgumentException("StateFileName must not be empty.", nameof(StateFileName));
            }

            if (string.IsNullOrWhiteSpace(LastBatchFileName))
            {
                throw new ArgumentException("LastBatchFileName must not be empty.", nameof(LastBatchFileName));
            }

            if (MoveSource)
            {
                throw new InvalidOperationException("MoveSource is not supported; source files are never moved or deleted by an exchange.");
            }

            if (AllowSymlinks)
            {
                throw new InvalidOperationException("AllowSymlinks is not supported; symbolic links are rejected for traversal and symlink defense.");
            }

            if (ChecksumAlgorithm == ChecksumAlgorithm.Unknown)
            {
                throw new ArgumentException("ChecksumAlgorithm must be specified.", nameof(ChecksumAlgorithm));
            }
        }
    }

    /// <summary>Checksum algorithms supported by an exchange.</summary>
    public enum ChecksumAlgorithm
    {
        /// <summary>The algorithm was not determined.</summary>
        Unknown = 0,
        /// <summary>SHA-256.</summary>
        Sha256 = 1,
        /// <summary>SHA-512.</summary>
        Sha512 = 2
    }

    /// <summary>One side of a file exchange: a source to read or a destination to publish to.</summary>
    public sealed class FileExchangeEndpoint
    {
        /// <summary>Gets or sets the transport kind. When Unknown, it is inferred from <see cref="Host"/>.</summary>
        public FileExchangeKind Kind { get; set; }

        /// <summary>Gets or sets the root: a local path for <see cref="FileExchangeKind.LocalDrop"/> or an absolute remote path for SFTP.</summary>
        public string Root { get; set; } = string.Empty;

        /// <summary>Gets or sets the SFTP host; required for SFTP.</summary>
        public string? Host { get; set; }

        /// <summary>Gets or sets the SFTP port; 0 means the protocol default 22.</summary>
        public int Port { get; set; }

        /// <summary>Gets or sets the SFTP username; required for SFTP.</summary>
        public string? Username { get; set; }

        /// <summary>Gets or sets the opaque credential reference; required for SFTP and never contains the secret.</summary>
        public CredentialRef? Credentials { get; set; }

        /// <summary>Gets or sets whether the credential is a password or a private key.</summary>
        public CredentialKind CredentialKind { get; set; }

        /// <summary>Gets or sets the known-hosts file path for <see cref="HostKeyPolicy.KnownHosts"/>.</summary>
        public string? KnownHostsPath { get; set; }

        /// <summary>Gets or sets the pinned SHA-256 host-key fingerprint for <see cref="HostKeyPolicy.PinnedFingerprint"/>.</summary>
        public string? HostKeyFingerprint { get; set; }

        /// <summary>Gets or sets the host-key trust policy. Default <see cref="HostKeyPolicy.RejectUnknown"/>.</summary>
        public HostKeyPolicy HostKeyPolicy { get; set; } = HostKeyPolicy.RejectUnknown;

        /// <summary>Gets or sets the effective kind, inferring SFTP when a host is present.</summary>
        public FileExchangeKind EffectiveKind
        {
            get
            {
                if (Kind != FileExchangeKind.Unknown)
                {
                    return Kind;
                }

                return string.IsNullOrWhiteSpace(Host) ? FileExchangeKind.LocalDrop : FileExchangeKind.Sftp;
            }
        }

        /// <summary>Gets the effective port, defaulting SFTP to 22 without accepting an explicit zero port.</summary>
        public int EffectivePort
        {
            get
            {
                return Port == 0 ? 22 : Port;
            }
        }

        /// <summary>Validates the endpoint and throws a clear error when required values are missing or inconsistent.</summary>
        /// <exception cref="ArgumentException">Thrown when a required value is missing or invalid.</exception>
        public void Validate()
        {
            FileExchangeKind kind = EffectiveKind;
            if (string.IsNullOrWhiteSpace(Root))
            {
                throw new ArgumentException("The endpoint root must not be empty.", nameof(Root));
            }

            if (kind == FileExchangeKind.LocalDrop)
            {
                if (!string.IsNullOrWhiteSpace(Host))
                {
                    throw new ArgumentException("A local endpoint must not contain a host.", nameof(Host));
                }

                if (Credentials != null)
                {
                    throw new ArgumentException("A local endpoint must not contain credentials.", nameof(Credentials));
                }
            }
            else if (kind == FileExchangeKind.Sftp)
            {
                if (string.IsNullOrWhiteSpace(Host))
                {
                    throw new ArgumentException("An SFTP endpoint requires a host.", nameof(Host));
                }

                if (string.IsNullOrWhiteSpace(Username))
                {
                    throw new ArgumentException("An SFTP endpoint requires a username.", nameof(Username));
                }

                if (Credentials == null)
                {
                    throw new ArgumentException("An SFTP endpoint requires a credential reference.", nameof(Credentials));
                }

                if (Port < 0 || Port > 65535)
                {
                    throw new ArgumentOutOfRangeException(nameof(Port), "Port must be between 0 and 65535 (0 means 22).");
                }

                if (HostKeyPolicy == HostKeyPolicy.Unknown)
                {
                    throw new ArgumentException("An SFTP endpoint requires a host-key policy.", nameof(HostKeyPolicy));
                }

                if (HostKeyPolicy == HostKeyPolicy.PinnedFingerprint && string.IsNullOrWhiteSpace(HostKeyFingerprint))
                {
                    throw new ArgumentException("A pinned host-key policy requires HostKeyFingerprint.", nameof(HostKeyFingerprint));
                }

                if (HostKeyPolicy == HostKeyPolicy.KnownHosts && string.IsNullOrWhiteSpace(KnownHostsPath))
                {
                    throw new ArgumentException("A known-hosts policy requires KnownHostsPath.", nameof(KnownHostsPath));
                }
            }
            else
            {
                throw new ArgumentException("The endpoint kind must be LocalDrop or Sftp.", nameof(Kind));
            }
        }
    }

    /// <summary>Describes a managed file exchange between a source endpoint and a destination endpoint.</summary>
    public sealed class FileExchangeProfile
    {
        /// <summary>Gets or sets the profile name used in manifests, state and logs.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the source endpoint.</summary>
        public FileExchangeEndpoint Source { get; set; } = new FileExchangeEndpoint();

        /// <summary>Gets or sets the destination endpoint.</summary>
        public FileExchangeEndpoint Destination { get; set; } = new FileExchangeEndpoint();

        /// <summary>Gets or sets the local staging directory. Defaults to a private directory under the system temporary folder.</summary>
        public string? StagingDirectory { get; set; }

        /// <summary>Gets or sets the exchange options.</summary>
        public FileExchangeOptions Options { get; set; } = new FileExchangeOptions();

        /// <summary>Gets or sets the source kind; convenience alias for <see cref="FileExchangeEndpoint.Kind"/>.</summary>
        public FileExchangeKind Kind
        {
            get { return Source.Kind; }
            set { Source.Kind = value; }
        }

        /// <summary>Gets or sets the source root; convenience alias for <see cref="FileExchangeEndpoint.Root"/>.</summary>
        public string SourceRoot
        {
            get { return Source.Root; }
            set { Source.Root = value; }
        }

        /// <summary>Gets or sets the delivery root; convenience alias for <see cref="FileExchangeEndpoint.Root"/>.</summary>
        public string DeliveryRoot
        {
            get { return Destination.Root; }
            set { Destination.Root = value; }
        }

        /// <summary>Gets or sets the destination kind; convenience alias for <see cref="FileExchangeEndpoint.Kind"/>.</summary>
        public FileExchangeKind DestinationKind
        {
            get { return Destination.Kind; }
            set { Destination.Kind = value; }
        }

        /// <summary>Gets or sets the SFTP host for the source; convenience alias.</summary>
        public string? Host
        {
            get { return Source.Host; }
            set { Source.Host = value; }
        }

        /// <summary>Gets or sets the SFTP port for the source; convenience alias.</summary>
        public int Port
        {
            get { return Source.Port; }
            set { Source.Port = value; }
        }

        /// <summary>Gets or sets the SFTP username for the source; convenience alias.</summary>
        public string? Username
        {
            get { return Source.Username; }
            set { Source.Username = value; }
        }

        /// <summary>Gets or sets the source credential reference; convenience alias.</summary>
        public CredentialRef? Credentials
        {
            get { return Source.Credentials; }
            set { Source.Credentials = value; }
        }

        /// <summary>Gets or sets the source credential kind; convenience alias.</summary>
        public CredentialKind CredentialKind
        {
            get { return Source.CredentialKind; }
            set { Source.CredentialKind = value; }
        }

        /// <summary>Gets or sets the source known-hosts path; convenience alias.</summary>
        public string? KnownHostsPath
        {
            get { return Source.KnownHostsPath; }
            set { Source.KnownHostsPath = value; }
        }

        /// <summary>Gets or sets the source pinned host-key fingerprint; convenience alias.</summary>
        public string? HostKeyFingerprint
        {
            get { return Source.HostKeyFingerprint; }
            set { Source.HostKeyFingerprint = value; }
        }

        /// <summary>Gets or sets the source host-key policy; convenience alias.</summary>
        public HostKeyPolicy HostKeyPolicy
        {
            get { return Source.HostKeyPolicy; }
            set { Source.HostKeyPolicy = value; }
        }

        /// <summary>Gets the staging directory, creating the configured default when none is supplied.</summary>
        public string EffectiveStagingDirectory
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(StagingDirectory))
                {
                    return StagingDirectory;
                }

                string folder = Path.Combine(Path.GetTempPath(), "anointed-etl-exchange", SafeFolderName(Name));
                Directory.CreateDirectory(folder);
                return folder;
            }
        }

        /// <summary>Normalizes endpoint defaults and validates the profile.</summary>
        /// <exception cref="ArgumentException">Thrown when a required value is missing or invalid.</exception>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new ArgumentException("The profile name must not be empty.", nameof(Name));
            }

            Source.Validate();
            Destination.Validate();
            Options.Validate();

            if (Source.EffectiveKind == FileExchangeKind.Sftp && Destination.EffectiveKind == FileExchangeKind.Sftp)
            {
                if (Destination.Host == null)
                {
                    Destination.Host = Source.Host;
                }

                if (Destination.Port == 0)
                {
                    Destination.Port = Source.Port;
                }

                if (Destination.Username == null)
                {
                    Destination.Username = Source.Username;
                }

                if (Destination.Credentials == null)
                {
                    Destination.Credentials = Source.Credentials;
                }

                if (Destination.CredentialKind == CredentialKind.Unknown)
                {
                    Destination.CredentialKind = Source.CredentialKind;
                }

                if (Destination.HostKeyPolicy == HostKeyPolicy.Unknown)
                {
                    Destination.HostKeyPolicy = Source.HostKeyPolicy;
                }

                if (Destination.HostKeyFingerprint == null)
                {
                    Destination.HostKeyFingerprint = Source.HostKeyFingerprint;
                }

                if (Destination.KnownHostsPath == null)
                {
                    Destination.KnownHostsPath = Source.KnownHostsPath;
                }
            }

            if (Source.EffectiveKind == FileExchangeKind.Sftp && Destination.EffectiveKind == FileExchangeKind.LocalDrop
                && string.IsNullOrWhiteSpace(Destination.Host) && Destination.Credentials != null)
            {
                throw new ArgumentException("A local destination must not contain SFTP credentials.", nameof(Destination));
            }
        }

        private static string SafeFolderName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "exchange";
            }

            StringBuilder builder = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                builder.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.' ? c : '_');
            }

            string result = builder.ToString().Trim('.');
            return string.IsNullOrEmpty(result) ? "exchange" : result;
        }
    }

    /// <summary>A file discovered on a transport.</summary>
    public sealed class FileEntry
    {
        /// <summary>Creates a file entry.</summary>
        /// <param name="fullPath">The full local or remote path.</param>
        /// <param name="relativePath">The path relative to the transport root, using forward slashes.</param>
        /// <param name="sizeBytes">The file size in bytes.</param>
        /// <param name="lastWriteTimeUtc">The last write time in UTC.</param>
        /// <param name="isSymbolicLink">Whether the entry is a symbolic link.</param>
        public FileEntry(string fullPath, string relativePath, long sizeBytes, DateTimeOffset lastWriteTimeUtc, bool isSymbolicLink)
        {
            if (string.IsNullOrWhiteSpace(fullPath))
            {
                throw new ArgumentException("The full path must not be empty.", nameof(fullPath));
            }

            if (string.IsNullOrWhiteSpace(relativePath))
            {
                throw new ArgumentException("The relative path must not be empty.", nameof(relativePath));
            }

            if (sizeBytes < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sizeBytes), "The size cannot be negative.");
            }

            FullPath = fullPath;
            RelativePath = relativePath.Replace('\\', '/');
            SizeBytes = sizeBytes;
            LastWriteTimeUtc = lastWriteTimeUtc;
            IsSymbolicLink = isSymbolicLink;
        }

        /// <summary>Gets the full local or remote path.</summary>
        public string FullPath { get; }

        /// <summary>Gets the path relative to the transport root, using forward slashes.</summary>
        public string RelativePath { get; }

        /// <summary>Gets the size in bytes.</summary>
        public long SizeBytes { get; }

        /// <summary>Gets the last write time in UTC.</summary>
        public DateTimeOffset LastWriteTimeUtc { get; }

        /// <summary>Gets whether the entry is a symbolic link.</summary>
        public bool IsSymbolicLink { get; }
    }

    /// <summary>A per-file outcome and receipt.</summary>
    public sealed class FileExchangeReceipt
    {
        /// <summary>Creates a receipt.</summary>
        public FileExchangeReceipt()
        {
        }

        /// <summary>Gets or sets the source path relative to the source root, using forward slashes.</summary>
        public string RelativePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the full source path.</summary>
        public string SourcePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the full destination path.</summary>
        public string DestinationPath { get; set; } = string.Empty;

        /// <summary>Gets or sets the staging path used for the verified copy.</summary>
        public string StagingPath { get; set; } = string.Empty;

        /// <summary>Gets or sets the source size in bytes.</summary>
        public long SizeBytes { get; set; }

        /// <summary>Gets or sets the checksum algorithm name.</summary>
        public string ChecksumAlgorithm { get; set; } = string.Empty;

        /// <summary>Gets or sets the source and published SHA-256/SHA-512 checksum.</summary>
        public string Checksum { get; set; } = string.Empty;

        /// <summary>Gets or sets the stable source identity: relative path, size and last write time.</summary>
        public string SourceIdentity { get; set; } = string.Empty;

        /// <summary>Gets or sets the source last write time in UTC.</summary>
        public DateTimeOffset SourceLastWriteTimeUtc { get; set; }

        /// <summary>Gets or sets the final transfer status.</summary>
        public FileTransferStatus Status { get; set; }

        /// <summary>Gets or sets the number of attempts, including the first.</summary>
        public int Attempts { get; set; }

        /// <summary>Gets or sets the stable error code, or empty when the file succeeded.</summary>
        public string ErrorCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the redacted error message, or empty when the file succeeded.</summary>
        public string ErrorMessage { get; set; } = string.Empty;

        /// <summary>Gets or sets when the file completed in UTC.</summary>
        public DateTimeOffset CompletedAtUtc { get; set; }
    }

    /// <summary>A stable, redacted error from an exchange operation.</summary>
    public sealed class FileExchangeError
    {
        /// <summary>Creates an error.</summary>
        /// <param name="code">The stable error code.</param>
        /// <param name="message">The redacted message; must not be empty.</param>
        /// <param name="relativePath">The relative path involved, or empty for a run-level error.</param>
        /// <param name="operation">The operation that failed, or empty.</param>
        public FileExchangeError(string code, string message, string relativePath, string operation)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("The error code must not be empty.", nameof(code));
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("The error message must not be empty.", nameof(message));
            }

            Code = code;
            Message = message;
            RelativePath = relativePath ?? string.Empty;
            Operation = operation ?? string.Empty;
        }

        /// <summary>Gets the stable error code.</summary>
        public string Code { get; }

        /// <summary>Gets the redacted error message.</summary>
        public string Message { get; }

        /// <summary>Gets the relative path involved, or empty for a run-level error.</summary>
        public string RelativePath { get; }

        /// <summary>Gets the operation that failed, or empty.</summary>
        public string Operation { get; }
    }

    /// <summary>The result of a discovery pass.</summary>
    public sealed class FileExchangeDiscovery
    {
        /// <summary>Creates a discovery result.</summary>
        public FileExchangeDiscovery()
        {
        }

        /// <summary>Gets or sets the discovered files in deterministic relative-path order.</summary>
        public IReadOnlyList<FileEntry> Entries { get; set; } = new List<FileEntry>();

        /// <summary>Gets or sets run-level or per-entry discovery errors.</summary>
        public IReadOnlyList<FileExchangeError> Errors { get; set; } = new List<FileExchangeError>();

        /// <summary>Gets a value indicating whether discovery completed without errors.</summary>
        public bool IsComplete
        {
            get { return Errors.Count == 0; }
        }
    }

    /// <summary>The result of an exchange run. Counts are exact and sum with the receipts.</summary>
    public sealed class FileExchangeResult
    {
        /// <summary>Creates a result.</summary>
        public FileExchangeResult()
        {
        }

        /// <summary>Gets or sets the batch identifier.</summary>
        public string BatchId { get; set; } = string.Empty;

        /// <summary>Gets or sets the profile name.</summary>
        public string ProfileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the final run status.</summary>
        public FileExchangeStatus Status { get; set; }

        /// <summary>Gets or sets when the run started in UTC.</summary>
        public DateTimeOffset StartedAtUtc { get; set; }

        /// <summary>Gets or sets when the run completed in UTC.</summary>
        public DateTimeOffset CompletedAtUtc { get; set; }

        /// <summary>Gets or sets the run duration.</summary>
        public TimeSpan Duration { get; set; }

        /// <summary>Gets or sets the number of source entries discovered.</summary>
        public long DiscoveredCount { get; set; }

        /// <summary>Gets or sets the number of files staged.</summary>
        public long StagedCount { get; set; }

        /// <summary>Gets or sets the number of files transferred.</summary>
        public long TransferredCount { get; set; }

        /// <summary>Gets or sets the number of files re-read and verified.</summary>
        public long VerifiedCount { get; set; }

        /// <summary>Gets or sets the number of files published in the current manifest.</summary>
        public long PublishedCount { get; set; }

        /// <summary>Gets or sets the number of files skipped as unchanged.</summary>
        public long SkippedUnchangedCount { get; set; }

        /// <summary>Gets or sets the number of files skipped as duplicates.</summary>
        public long SkippedDuplicateCount { get; set; }

        /// <summary>Gets or sets the number of failed files.</summary>
        public long FailedCount { get; set; }

        /// <summary>Gets or sets the number of cancelled files.</summary>
        public long CanceledCount { get; set; }

        /// <summary>Gets or sets the number of quarantined files.</summary>
        public long QuarantinedCount { get; set; }

        /// <summary>Gets or sets the per-file receipts, one for every discovered entry.</summary>
        public IReadOnlyList<FileExchangeReceipt> Receipts { get; set; } = new List<FileExchangeReceipt>();

        /// <summary>Gets or sets the run-level and per-entry errors.</summary>
        public List<FileExchangeError> Errors { get; set; } = new List<FileExchangeError>();

        /// <summary>Gets or sets the current manifest path, or empty when none was published.</summary>
        public string ManifestPath { get; set; } = string.Empty;

        /// <summary>Gets or sets the ready marker path, or empty when none was published.</summary>
        public string ReadyMarkerPath { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether any final destination output is visible while the batch is incomplete.</summary>
        public bool PartialOutputVisible { get; set; }

        /// <summary>Gets or sets a value indicating whether this was a dry run that wrote nothing.</summary>
        public bool WasDryRun { get; set; }

        /// <summary>Gets the total accounted entries: published, skipped, failed and cancelled receipts.</summary>
        public long AccountedCount
        {
            get
            {
                long count = 0;
                for (int i = 0; i < Receipts.Count; i++)
                {
                    if (Receipts[i].Status != FileTransferStatus.Unknown)
                    {
                        count++;
                    }
                }

                return count;
            }
        }
    }

    /// <summary>A manifest of a completed batch.</summary>
    public sealed class FileExchangeManifest
    {
        /// <summary>The manifest schema version.</summary>
        public const string SupportedManifestVersion = "1.0";

        /// <summary>Gets or sets the manifest version.</summary>
        public string ManifestVersion { get; set; } = SupportedManifestVersion;

        /// <summary>Gets or sets the batch identifier.</summary>
        public string BatchId { get; set; } = string.Empty;

        /// <summary>Gets or sets the profile name.</summary>
        public string ProfileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the source kind name.</summary>
        public string SourceKind { get; set; } = string.Empty;

        /// <summary>Gets or sets the destination kind name.</summary>
        public string DestinationKind { get; set; } = string.Empty;

        /// <summary>Gets or sets when the batch started in UTC.</summary>
        public DateTimeOffset StartedAtUtc { get; set; }

        /// <summary>Gets or sets when the batch completed in UTC.</summary>
        public DateTimeOffset CompletedAtUtc { get; set; }

        /// <summary>Gets or sets the checksum algorithm name.</summary>
        public string ChecksumAlgorithm { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of entries.</summary>
        public long FileCount { get; set; }

        /// <summary>Gets or sets the total delivered bytes.</summary>
        public long TotalBytes { get; set; }

        /// <summary>Gets or sets the entries in deterministic relative-path order.</summary>
        public IReadOnlyList<ManifestEntry> Entries { get; set; } = new List<ManifestEntry>();

        /// <summary>Gets or sets the run status name.</summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>Gets or sets the run error count.</summary>
        public long ErrorCount { get; set; }
    }

    /// <summary>One file in an exchange manifest.</summary>
    public sealed class ManifestEntry
    {
        /// <summary>Gets or sets the relative path.</summary>
        public string RelativePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the full source path.</summary>
        public string SourcePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the full destination path.</summary>
        public string DestinationPath { get; set; } = string.Empty;

        /// <summary>Gets or sets the stable source identity.</summary>
        public string SourceIdentity { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public long SizeBytes { get; set; }

        /// <summary>Gets or sets the checksum algorithm name.</summary>
        public string ChecksumAlgorithm { get; set; } = string.Empty;

        /// <summary>Gets or sets the checksum.</summary>
        public string Checksum { get; set; } = string.Empty;

        /// <summary>Gets or sets the source last write time in UTC.</summary>
        public DateTimeOffset SourceLastWriteTimeUtc { get; set; }

        /// <summary>Gets or sets the transfer status name.</summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of attempts.</summary>
        public int Attempts { get; set; }

        /// <summary>Gets or sets the redacted error code, or empty.</summary>
        public string ErrorCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the redacted error message, or empty.</summary>
        public string ErrorMessage { get; set; } = string.Empty;
    }

    /// <summary>The ready marker written last for a completed batch.</summary>
    public sealed class FileExchangeReadyMarker
    {
        /// <summary>The marker schema version.</summary>
        public const string SupportedMarkerVersion = "1.0";

        /// <summary>Gets or sets the marker version.</summary>
        public string MarkerVersion { get; set; } = SupportedMarkerVersion;

        /// <summary>Gets or sets the batch identifier.</summary>
        public string BatchId { get; set; } = string.Empty;

        /// <summary>Gets or sets the manifest file name.</summary>
        public string ManifestName { get; set; } = string.Empty;

        /// <summary>Gets or sets the SHA-256 of the manifest bytes.</summary>
        public string ManifestChecksum { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of delivered files.</summary>
        public long FileCount { get; set; }

        /// <summary>Gets or sets the total delivered bytes.</summary>
        public long TotalBytes { get; set; }

        /// <summary>Gets or sets when the batch completed in UTC.</summary>
        public DateTimeOffset CompletedAtUtc { get; set; }

        /// <summary>Gets or sets a value indicating whether the batch is complete.</summary>
        public bool Complete { get; set; }
    }

    /// <summary>The last successfully published version of each relative path.</summary>
    public sealed class FileExchangeState
    {
        /// <summary>The state schema version.</summary>
        public const string SupportedStateVersion = "1.0";

        /// <summary>Gets or sets the state schema version.</summary>
        public string StateVersion { get; set; } = SupportedStateVersion;

        /// <summary>Gets or sets the profile name.</summary>
        public string ProfileName { get; set; } = string.Empty;

        /// <summary>Gets or sets when the state was last updated in UTC.</summary>
        public DateTimeOffset UpdatedAtUtc { get; set; }

        /// <summary>Gets or sets the last published version by relative path.</summary>
        public IReadOnlyDictionary<string, FileExchangeStateEntry> Files { get; set; } = new Dictionary<string, FileExchangeStateEntry>(StringComparer.Ordinal);
    }

    /// <summary>The last published version of one relative path.</summary>
    public sealed class FileExchangeStateEntry
    {
        /// <summary>Gets or sets the relative path.</summary>
        public string RelativePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public long SizeBytes { get; set; }

        /// <summary>Gets or sets the checksum algorithm name.</summary>
        public string ChecksumAlgorithm { get; set; } = string.Empty;

        /// <summary>Gets or sets the checksum.</summary>
        public string Checksum { get; set; } = string.Empty;

        /// <summary>Gets or sets the source last write time in UTC.</summary>
        public DateTimeOffset SourceLastWriteTimeUtc { get; set; }

        /// <summary>Gets or sets the batch that published this version.</summary>
        public string BatchId { get; set; } = string.Empty;

        /// <summary>Gets or sets when this version was published in UTC.</summary>
        public DateTimeOffset PublishedAtUtc { get; set; }
    }

    /// <summary>A reconciliation result with no writes.</summary>
    public sealed class FileExchangeReconciliation
    {
        /// <summary>Creates a reconciliation result.</summary>
        public FileExchangeReconciliation()
        {
        }

        /// <summary>Gets or sets the source entry count.</summary>
        public long SourceCount { get; set; }

        /// <summary>Gets or sets the delivered entry count in the current manifest.</summary>
        public long DeliveredCount { get; set; }

        /// <summary>Gets or sets the number of source files missing from delivery.</summary>
        public long MissingCount { get; set; }

        /// <summary>Gets or sets the number of source files whose content changed.</summary>
        public long ChangedCount { get; set; }

        /// <summary>Gets or sets the number of source files already delivered unchanged.</summary>
        public long UnchangedCount { get; set; }

        /// <summary>Gets or sets the number of delivered files not present in the source.</summary>
        public long ExtraCount { get; set; }

        /// <summary>Gets or sets the number of duplicate source contents.</summary>
        public long DuplicateCount { get; set; }

        /// <summary>Gets or sets the reconciliation items in deterministic order.</summary>
        public IReadOnlyList<FileExchangeReconciliationItem> Items { get; set; } = new List<FileExchangeReconciliationItem>();
    }

    /// <summary>One reconciliation item.</summary>
    public sealed class FileExchangeReconciliationItem
    {
        /// <summary>Gets or sets the relative path.</summary>
        public string RelativePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the relationship.</summary>
        public ReconciliationStatus Status { get; set; }

        /// <summary>Gets or sets the source size, or zero when unknown.</summary>
        public long SourceSizeBytes { get; set; }

        /// <summary>Gets or sets the delivered size, or zero when unknown.</summary>
        public long DeliveredSizeBytes { get; set; }

        /// <summary>Gets or sets the source checksum, or empty when unknown.</summary>
        public string SourceChecksum { get; set; } = string.Empty;

        /// <summary>Gets or sets the delivered checksum, or empty when unknown.</summary>
        public string DeliveredChecksum { get; set; } = string.Empty;
    }

    /// <summary>The result of verifying a published manifest and ready marker.</summary>
    public sealed class FileExchangeVerification
    {
        /// <summary>Creates a verification result.</summary>
        public FileExchangeVerification()
        {
        }

        /// <summary>Gets or sets a value indicating whether the manifest, ready marker and every delivered file match.</summary>
        public bool IsValid { get; set; }

        /// <summary>Gets or sets the number of entries checked.</summary>
        public long VerifiedCount { get; set; }

        /// <summary>Gets or sets the number of entries expected by the manifest.</summary>
        public long ExpectedCount { get; set; }

        /// <summary>Gets or sets the number of missing or corrupt files.</summary>
        public long InvalidCount { get; set; }

        /// <summary>Gets or sets the manifest checksum from the ready marker, or empty.</summary>
        public string ManifestChecksum { get; set; } = string.Empty;

        /// <summary>Gets or sets the computed manifest checksum, or empty.</summary>
        public string ComputedManifestChecksum { get; set; } = string.Empty;

        /// <summary>Gets or sets the verification errors.</summary>
        public List<FileExchangeError> Errors { get; set; } = new List<FileExchangeError>();
    }
}