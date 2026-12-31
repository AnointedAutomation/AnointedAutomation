// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>Coordinates discovery, staged transfer, verification, manifests, ready markers, state and rollback for file exchanges.</summary>
    public sealed class FileExchangeService : IFileExchange
    {
        private const int HashBufferSize = 81920;
        private const long MaxControlBytes = 64L * 1024L * 1024L;

        private readonly FileExchangeProfile _profile;
        private readonly ICredentialProvider? _credentials;
        private readonly ISftpConnectionFactory? _sftpFactory;

        /// <summary>Creates a service.</summary>
        /// <param name="profile">The exchange profile.</param>
        /// <param name="credentials">The credential provider for SFTP endpoints; required when either endpoint is SFTP.</param>
        /// <param name="sftpFactory">The SFTP session factory; defaults to the SSH.NET implementation.</param>
        public FileExchangeService(
            FileExchangeProfile profile,
            ICredentialProvider? credentials = null,
            ISftpConnectionFactory? sftpFactory = null)
        {
            _profile = profile ?? throw new ArgumentNullException(nameof(profile));
            _credentials = credentials;
            _sftpFactory = sftpFactory;
            _profile.Validate();
        }

        /// <summary>Gets the exchange profile.</summary>
        public FileExchangeProfile Profile
        {
            get { return _profile; }
        }

        /// <summary>Discovers source files without writing anything.</summary>
        /// <param name="request">The optional request overrides.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The discovery result.</returns>
        public async Task<FileExchangeDiscovery> DiscoverAsync(FileExchangeRequest? request, CancellationToken cancellationToken)
        {
            Validate();
            FileExchangeRequest effective = request ?? new FileExchangeRequest();
            using IFileTransport source = CreateTransport(_profile.Source);
            IReadOnlyList<FileEntry> entries = await source.ListAsync(
                _profile.Source.Root,
                effective.IncludePatterns ?? _profile.Options.IncludePatterns,
                effective.ExcludePatterns ?? _profile.Options.ExcludePatterns,
                cancellationToken).ConfigureAwait(false);
            return new FileExchangeDiscovery { Entries = entries };
        }

        /// <summary>Transfers files, publishes a manifest and ready marker, and returns exact accounting.</summary>
        /// <param name="request">The optional request overrides.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The exchange result.</returns>
        public async Task<FileExchangeResult> TransferAsync(FileExchangeRequest? request, CancellationToken cancellationToken)
        {
            Validate();
            FileExchangeRequest effective = request ?? new FileExchangeRequest();
            if (effective.DryRun)
            {
                return await DryRunAsync(effective, cancellationToken).ConfigureAwait(false);
            }

            string batchId = string.IsNullOrWhiteSpace(effective.BatchId) ? Guid.NewGuid().ToString("N") : effective.BatchId;
            DateTimeOffset started = DateTimeOffset.UtcNow;
            FileExchangeResult result = new FileExchangeResult
            {
                BatchId = batchId,
                ProfileName = _profile.Name,
                StartedAtUtc = started
            };

            string stagingRoot = _profile.EffectiveStagingDirectory;
            string stagingBatch = Path.Combine(stagingRoot, batchId);
            Directory.CreateDirectory(stagingBatch);
            Directory.CreateDirectory(Path.Combine(stagingBatch, "backups"));
            Directory.CreateDirectory(Path.Combine(stagingBatch, "controls"));

            ProcessingContext context = CreateContext(batchId, stagingBatch, effective.ReprocessAll);
            IReadOnlyList<FileEntry> entries;
            try
            {
                using (IFileTransport source = CreateTransport(_profile.Source))
                using (IFileTransport destination = CreateTransport(_profile.Destination))
                {
                    context.Source = source;
                    context.Destination = destination;
                    entries = await source.ListAsync(
                        _profile.Source.Root,
                        effective.IncludePatterns ?? _profile.Options.IncludePatterns,
                        effective.ExcludePatterns ?? _profile.Options.ExcludePatterns,
                        cancellationToken).ConfigureAwait(false);
                    result.DiscoveredCount = entries.Count;

                    int index = 0;
                    try
                    {
                        for (; index < entries.Count; index++)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            FileExchangeReceipt receipt = await ProcessEntryAsync(context, entries[index], cancellationToken).ConfigureAwait(false);
                            context.Receipts.Add(receipt);
                            if (receipt.Status == FileTransferStatus.Failed)
                            {
                                result.Errors.Add(new FileExchangeError(
                                    receipt.ErrorCode,
                                    receipt.ErrorMessage,
                                    receipt.RelativePath,
                                    "transfer"));
                            }
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        for (; index < entries.Count; index++)
                        {
                            FileEntry entry = entries[index];
                            context.Receipts.Add(new FileExchangeReceipt
                            {
                                RelativePath = entry.RelativePath,
                                SourcePath = entry.FullPath,
                                SourceLastWriteTimeUtc = entry.LastWriteTimeUtc,
                                ChecksumAlgorithm = ChecksumAlgorithmName.FromEnum(_profile.Options.ChecksumAlgorithm),
                                Status = FileTransferStatus.Canceled,
                                Attempts = 0
                            });
                        }

                        result.Status = FileExchangeStatus.Canceled;
                        await RollbackAsync(context).ConfigureAwait(false);
                        await RestoreControlBackupsAsync(context).ConfigureAwait(false);
                        result.PartialOutputVisible = context.PartialOutputVisible;
                        CleanupStaging(stagingBatch, _profile.Options.CleanStagingOnFailure);
                        CompleteResult(result, context, started);
                        return result;
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add(new FileExchangeError(
                            FileExchangeErrors.IoError,
                            Redact(ex.Message),
                            string.Empty,
                            "discovery-or-processing"));
                        result.Status = FileExchangeStatus.Failed;
                        await RollbackAsync(context).ConfigureAwait(false);
                        await RestoreControlBackupsAsync(context).ConfigureAwait(false);
                        result.PartialOutputVisible = context.PartialOutputVisible;
                        CleanupStaging(stagingBatch, _profile.Options.CleanStagingOnFailure);
                        CompleteResult(result, context, started);
                        return result;
                    }

                    long failed = context.Receipts.Count(r => r.Status == FileTransferStatus.Failed);
                    if (failed > 0)
                    {
                        result.Status = FileExchangeStatus.CompletedWithErrors;
                        await RollbackAsync(context).ConfigureAwait(false);
                        await RestoreControlBackupsAsync(context).ConfigureAwait(false);
                        result.PartialOutputVisible = context.PartialOutputVisible;
                        CleanupStaging(stagingBatch, _profile.Options.CleanStagingOnFailure);
                        CompleteResult(result, context, started);
                        return result;
                    }

                    try
                    {
                        await FinalizeAsync(context, result, cancellationToken).ConfigureAwait(false);
                        result.Status = FileExchangeStatus.Completed;
                        TryDeleteDirectory(stagingBatch);
                    }
                    catch (OperationCanceledException)
                    {
                        result.Status = FileExchangeStatus.Canceled;
                        await RollbackAsync(context).ConfigureAwait(false);
                        await RestoreControlBackupsAsync(context).ConfigureAwait(false);
                        await DeleteReadyMarkerAsync(context).ConfigureAwait(false);
                        result.PartialOutputVisible = context.PartialOutputVisible;
                        CleanupStaging(stagingBatch, _profile.Options.CleanStagingOnFailure);
                        CompleteResult(result, context, started);
                        return result;
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add(new FileExchangeError(
                            FileExchangeErrors.ManifestInvalid,
                            Redact(ex.Message),
                            string.Empty,
                            "finalize"));
                        result.Status = FileExchangeStatus.CompletedWithErrors;
                        await RollbackAsync(context).ConfigureAwait(false);
                        await RestoreControlBackupsAsync(context).ConfigureAwait(false);
                        result.PartialOutputVisible = context.PartialOutputVisible;
                        CleanupStaging(stagingBatch, _profile.Options.CleanStagingOnFailure);
                        CompleteResult(result, context, started);
                        return result;
                    }
                }
            }
            finally
            {
                if (result.Status != FileExchangeStatus.Completed &&
                    _profile.Options.CleanStagingOnFailure &&
                    Directory.Exists(stagingBatch))
                {
                    TryDeleteDirectory(stagingBatch);
                }
            }

            return result;
        }

        /// <summary>Reconciles the source with the current delivery without writing.</summary>
        /// <param name="request">The optional request overrides.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The reconciliation result.</returns>
        public async Task<FileExchangeReconciliation> ReconcileAsync(FileExchangeRequest? request, CancellationToken cancellationToken)
        {
            Validate();
            FileExchangeRequest effective = request ?? new FileExchangeRequest();
            using IFileTransport source = CreateTransport(_profile.Source);
            using IFileTransport destination = CreateTransport(_profile.Destination);
            IReadOnlyList<FileEntry> entries = await source.ListAsync(
                _profile.Source.Root,
                effective.IncludePatterns ?? _profile.Options.IncludePatterns,
                effective.ExcludePatterns ?? _profile.Options.ExcludePatterns,
                cancellationToken).ConfigureAwait(false);

            Dictionary<string, (long Size, string Checksum)> delivered = await LoadDeliveredAsync(destination, cancellationToken).ConfigureAwait(false);
            var reconciliation = new FileExchangeReconciliation();
            var items = new List<FileExchangeReconciliationItem>();
            Dictionary<string, SourceHash> sourceHashes = new Dictionary<string, SourceHash>(StringComparer.Ordinal);
            Dictionary<string, List<string>> checksumPaths = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (FileEntry entry in entries)
            {
                SourceHash hash = await HashSourceAsync(source, entry, _profile.Options.MaxFileSizeBytes, cancellationToken).ConfigureAwait(false);
                sourceHashes[entry.RelativePath] = hash;
                if (!checksumPaths.TryGetValue(hash.Checksum, out List<string>? paths))
                {
                    paths = new List<string>();
                    checksumPaths[hash.Checksum] = paths;
                }

                paths.Add(entry.RelativePath);
            }

            foreach (FileEntry entry in entries)
            {
                SourceHash hash = sourceHashes[entry.RelativePath];
                bool duplicate = checksumPaths[hash.Checksum].Count > 1;
                if (!delivered.TryGetValue(entry.RelativePath, out (long Size, string Checksum) current))
                {
                    reconciliation.MissingCount++;
                    items.Add(new FileExchangeReconciliationItem
                    {
                        RelativePath = entry.RelativePath,
                        Status = duplicate ? ReconciliationStatus.Duplicate : ReconciliationStatus.Missing,
                        SourceSizeBytes = hash.Size,
                        SourceChecksum = hash.Checksum
                    });
                }
                else if (!string.Equals(current.Checksum, hash.Checksum, StringComparison.Ordinal))
                {
                    reconciliation.ChangedCount++;
                    items.Add(new FileExchangeReconciliationItem
                    {
                        RelativePath = entry.RelativePath,
                        Status = ReconciliationStatus.Changed,
                        SourceSizeBytes = hash.Size,
                        DeliveredSizeBytes = current.Size,
                        SourceChecksum = hash.Checksum,
                        DeliveredChecksum = current.Checksum
                    });
                }
                else
                {
                    reconciliation.UnchangedCount++;
                    items.Add(new FileExchangeReconciliationItem
                    {
                        RelativePath = entry.RelativePath,
                        Status = duplicate ? ReconciliationStatus.Duplicate : ReconciliationStatus.Unchanged,
                        SourceSizeBytes = hash.Size,
                        DeliveredSizeBytes = current.Size,
                        SourceChecksum = hash.Checksum,
                        DeliveredChecksum = current.Checksum
                    });
                }
            }

            foreach (KeyValuePair<string, (long Size, string Checksum)> deliveredEntry in delivered)
            {
                bool exists = entries.Any(e => string.Equals(e.RelativePath, deliveredEntry.Key, StringComparison.Ordinal));
                if (!exists)
                {
                    reconciliation.ExtraCount++;
                    items.Add(new FileExchangeReconciliationItem
                    {
                        RelativePath = deliveredEntry.Key,
                        Status = ReconciliationStatus.Extra,
                        DeliveredSizeBytes = deliveredEntry.Value.Size,
                        DeliveredChecksum = deliveredEntry.Value.Checksum
                    });
                }
            }

            reconciliation.DuplicateCount = checksumPaths.Values.Count(v => v.Count > 1);
            reconciliation.SourceCount = entries.Count;
            reconciliation.DeliveredCount = delivered.Count;
            reconciliation.Items = items;
            return reconciliation;
        }

        /// <summary>Verifies the current manifest, ready marker and delivered files without writing.</summary>
        /// <param name="request">The optional request overrides; unused by verification.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The verification result.</returns>
        public async Task<FileExchangeVerification> VerifyAsync(FileExchangeRequest? request, CancellationToken cancellationToken)
        {
            Validate();
            using IFileTransport destination = CreateTransport(_profile.Destination);
            string root = _profile.Destination.Root;
            string manifestPath = CombineRoot(root, _profile.Options.ManifestFileName, _profile.Destination.EffectiveKind);
            string readyPath = CombineRoot(root, _profile.Options.ReadyMarkerName, _profile.Destination.EffectiveKind);

            FileExchangeVerification verification = new FileExchangeVerification();
            if (!await destination.ExistsAsync(readyPath, cancellationToken).ConfigureAwait(false))
            {
                verification.Errors.Add(new FileExchangeError(
                    FileExchangeErrors.ReadyMarkerMissing,
                    "The ready marker was not found: " + readyPath,
                    string.Empty,
                    "verify"));
                return verification;
            }

            byte[] readyBytes = await ReadAllBytesAsync(destination, readyPath, MaxControlBytes, cancellationToken).ConfigureAwait(false);
            FileExchangeReadyMarker ready;
            try
            {
                ready = FileExchangeJson.Deserialize<FileExchangeReadyMarker>(Encoding.UTF8.GetString(readyBytes), "The ready marker");
            }
            catch (FileExchangeException ex)
            {
                verification.Errors.Add(new FileExchangeError(ex.Code, ex.Message, string.Empty, "verify"));
                return verification;
            }

            if (!await destination.ExistsAsync(manifestPath, cancellationToken).ConfigureAwait(false))
            {
                verification.Errors.Add(new FileExchangeError(
                    FileExchangeErrors.ManifestInvalid,
                    "The manifest was not found: " + manifestPath,
                    string.Empty,
                    "verify"));
                return verification;
            }

            byte[] manifestBytes = await ReadAllBytesAsync(destination, manifestPath, MaxControlBytes, cancellationToken).ConfigureAwait(false);
            string manifestChecksum = ChecksumAlgorithmName.Compute(manifestBytes, "sha256");
            verification.ManifestChecksum = ready.ManifestChecksum;
            verification.ComputedManifestChecksum = manifestChecksum;
            if (!string.Equals(ready.ManifestChecksum, manifestChecksum, StringComparison.Ordinal))
            {
                verification.Errors.Add(new FileExchangeError(
                    FileExchangeErrors.ManifestInvalid,
                    "The ready marker manifest checksum does not match the manifest.",
                    string.Empty,
                    "verify"));
                return verification;
            }

            FileExchangeManifest manifest;
            try
            {
                manifest = FileExchangeJson.Deserialize<FileExchangeManifest>(Encoding.UTF8.GetString(manifestBytes), "The manifest");
            }
            catch (FileExchangeException ex)
            {
                verification.Errors.Add(new FileExchangeError(ex.Code, ex.Message, string.Empty, "verify"));
                return verification;
            }

            verification.ExpectedCount = manifest.FileCount;
            if (!string.Equals(ready.BatchId, manifest.BatchId, StringComparison.Ordinal))
            {
                verification.Errors.Add(new FileExchangeError(
                    FileExchangeErrors.ManifestInvalid,
                    "The ready marker and manifest batch ids differ.",
                    string.Empty,
                    "verify"));
            }

            if (ready.FileCount != manifest.FileCount || ready.TotalBytes != manifest.TotalBytes)
            {
                verification.Errors.Add(new FileExchangeError(
                    FileExchangeErrors.ManifestInvalid,
                    "The ready marker counts do not match the manifest counts.",
                    string.Empty,
                    "verify"));
            }

            foreach (ManifestEntry entry in manifest.Entries)
            {
                if (!string.Equals(entry.Status, nameof(FileTransferStatus.Published), StringComparison.Ordinal))
                {
                    continue;
                }

                string destinationPath = CombineRoot(root, entry.RelativePath, _profile.Destination.EffectiveKind);
                FileEntry? actual = await destination.StatAsync(destinationPath, cancellationToken).ConfigureAwait(false);
                if (actual == null)
                {
                    verification.InvalidCount++;
                    verification.Errors.Add(new FileExchangeError(
                        FileExchangeErrors.SourceNotFound,
                        "The delivered file is missing: " + entry.RelativePath,
                        entry.RelativePath,
                        "verify"));
                    continue;
                }

                if (actual.SizeBytes != entry.SizeBytes)
                {
                    verification.InvalidCount++;
                    verification.Errors.Add(new FileExchangeError(
                        FileExchangeErrors.ChecksumMismatch,
                        "The delivered size does not match the manifest: " + entry.RelativePath,
                        entry.RelativePath,
                        "verify"));
                    continue;
                }

                string actualChecksum = await HashDestinationAsync(destination, destinationPath, actual.SizeBytes, entry.ChecksumAlgorithm, cancellationToken).ConfigureAwait(false);
                if (!string.Equals(actualChecksum, entry.Checksum, StringComparison.Ordinal))
                {
                    verification.InvalidCount++;
                    verification.Errors.Add(new FileExchangeError(
                        FileExchangeErrors.ChecksumMismatch,
                        "The delivered checksum does not match the manifest: " + entry.RelativePath,
                        entry.RelativePath,
                        "verify"));
                    continue;
                }

                verification.VerifiedCount++;
            }

            verification.IsValid = verification.Errors.Count == 0 &&
                ready.Complete &&
                verification.VerifiedCount == manifest.FileCount;
            return verification;
        }

        /// <summary>Runs a no-write dry run and reports which entries would be skipped or published.</summary>
        private async Task<FileExchangeResult> DryRunAsync(FileExchangeRequest request, CancellationToken cancellationToken)
        {
            DateTimeOffset started = DateTimeOffset.UtcNow;
            string batchId = string.IsNullOrWhiteSpace(request.BatchId) ? Guid.NewGuid().ToString("N") : request.BatchId;
            var result = new FileExchangeResult
            {
                BatchId = batchId,
                ProfileName = _profile.Name,
                Status = FileExchangeStatus.Completed,
                WasDryRun = true,
                StartedAtUtc = started
            };

            using IFileTransport source = CreateTransport(_profile.Source);
            using IFileTransport destination = CreateTransport(_profile.Destination);
            IReadOnlyList<FileEntry> entries = await source.ListAsync(
                _profile.Source.Root,
                request.IncludePatterns ?? _profile.Options.IncludePatterns,
                request.ExcludePatterns ?? _profile.Options.ExcludePatterns,
                cancellationToken).ConfigureAwait(false);
            result.DiscoveredCount = entries.Count;

            Dictionary<string, FileExchangeStateEntry> stateFiles = await LoadStateFilesAsync(destination, cancellationToken).ConfigureAwait(false);
            var receipts = new List<FileExchangeReceipt>();
            var checksumOwners = new Dictionary<string, string>(StringComparer.Ordinal);
            var pathOwners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (FileEntry entry in entries)
            {
                try
                {
                    FileEntry current = await WaitUntilCompleteAsync(source, entry, _profile.Options, cancellationToken).ConfigureAwait(false);
                    SourceHash hash = await HashSourceAsync(source, current, _profile.Options.MaxFileSizeBytes, cancellationToken).ConfigureAwait(false);
                    string destinationPath = CombineRoot(_profile.Destination.Root, current.RelativePath, _profile.Destination.EffectiveKind);
                    FileEntry? existing = await destination.StatAsync(destinationPath, cancellationToken).ConfigureAwait(false);
                    FileExchangeReceipt receipt = new FileExchangeReceipt
                    {
                        RelativePath = current.RelativePath,
                        SourcePath = current.FullPath,
                        DestinationPath = destinationPath,
                        SourceLastWriteTimeUtc = current.LastWriteTimeUtc,
                        SizeBytes = hash.Size,
                        ChecksumAlgorithm = ChecksumAlgorithmName.FromEnum(_profile.Options.ChecksumAlgorithm),
                        Checksum = hash.Checksum,
                        SourceIdentity = BuildIdentity(current),
                        Status = FileTransferStatus.Discovered,
                        Attempts = 0
                    };

                    string? existingChecksum = null;
                    if (existing != null)
                    {
                        existingChecksum = await TryHashDestinationAsync(
                            destination,
                            destinationPath,
                            existing.SizeBytes,
                            ChecksumAlgorithmName.FromEnum(_profile.Options.ChecksumAlgorithm),
                            cancellationToken).ConfigureAwait(false);
                    }

                    if (pathOwners.TryGetValue(current.RelativePath, out string? ownerChecksum))
                    {
                        if (string.Equals(ownerChecksum, hash.Checksum, StringComparison.Ordinal))
                        {
                            receipt.Status = FileTransferStatus.SkippedDuplicate;
                        }
                        else
                        {
                            receipt.Status = FileTransferStatus.Failed;
                            receipt.ErrorCode = FileExchangeErrors.DuplicateName;
                            receipt.ErrorMessage = "A duplicate source name has different content: " + current.RelativePath;
                        }
                    }
                    else if (_profile.Options.DuplicateFilePolicy != DuplicateFilePolicy.ProcessEach &&
                             checksumOwners.TryGetValue(hash.Checksum, out string? contentOwner) &&
                             !string.Equals(contentOwner, current.RelativePath, StringComparison.Ordinal))
                    {
                        receipt.Status = FileTransferStatus.SkippedDuplicate;
                    }
                    else if (!request.ReprocessAll && existing != null &&
                             stateFiles.TryGetValue(current.RelativePath, out FileExchangeStateEntry? prior) &&
                             prior.Checksum == hash.Checksum &&
                             prior.SizeBytes == hash.Size)
                    {
                        receipt.Status = FileTransferStatus.SkippedUnchanged;
                    }
                    else if (existing != null)
                    {
                        if (string.Equals(existingChecksum, hash.Checksum, StringComparison.Ordinal))
                        {
                            receipt.Status = FileTransferStatus.SkippedUnchanged;
                        }
                        else if (_profile.Options.OverwritePolicy == OverwritePolicy.Never)
                        {
                            receipt.Status = FileTransferStatus.Failed;
                            receipt.ErrorCode = FileExchangeErrors.DestinationExists;
                            receipt.ErrorMessage = "The destination already exists with different content and overwrite is Never: " + current.RelativePath;
                        }
                        else if (_profile.Options.OverwritePolicy == OverwritePolicy.IfNewer &&
                                 current.LastWriteTimeUtc <= existing.LastWriteTimeUtc)
                        {
                            receipt.Status = FileTransferStatus.SkippedUnchanged;
                        }
                        else
                        {
                            receipt.Status = FileTransferStatus.Discovered;
                        }
                    }

                    pathOwners[current.RelativePath] = hash.Checksum;
                    if (receipt.Status != FileTransferStatus.SkippedDuplicate)
                    {
                        checksumOwners[hash.Checksum] = current.RelativePath;
                    }

                    receipts.Add(receipt);
                }
                catch (Exception ex)
                {
                    FileExchangeReceipt receipt = new FileExchangeReceipt
                    {
                        RelativePath = entry.RelativePath,
                        SourcePath = entry.FullPath,
                        ChecksumAlgorithm = ChecksumAlgorithmName.FromEnum(_profile.Options.ChecksumAlgorithm),
                        Status = FileTransferStatus.Failed,
                        Attempts = 0,
                        ErrorCode = ex is FileExchangeException fileException ? fileException.Code : FileExchangeErrors.IoError,
                        ErrorMessage = Redact(ex.Message)
                    };
                    receipts.Add(receipt);
                    result.Errors.Add(new FileExchangeError(receipt.ErrorCode, receipt.ErrorMessage, entry.RelativePath, "dry-run"));
                }
            }

            result.Receipts = receipts;
            result.PublishedCount = 0;
            result.SkippedUnchangedCount = receipts.Count(r => r.Status == FileTransferStatus.SkippedUnchanged);
            result.SkippedDuplicateCount = receipts.Count(r => r.Status == FileTransferStatus.SkippedDuplicate);
            result.FailedCount = receipts.Count(r => r.Status == FileTransferStatus.Failed);
            result.Status = result.FailedCount > 0 ? FileExchangeStatus.CompletedWithErrors : FileExchangeStatus.Completed;
            CompleteResult(result, null, started);
            return result;
        }

        private ProcessingContext CreateContext(string batchId, string stagingBatch, bool reprocessAll)
        {
            return new ProcessingContext
            {
                BatchId = batchId,
                StagingBatch = stagingBatch,
                Options = _profile.Options,
                ReprocessAll = reprocessAll,
                Receipts = new List<FileExchangeReceipt>(),
                Errors = new List<FileExchangeError>(),
                PathOwners = new Dictionary<string, FileExchangeReceipt>(StringComparer.OrdinalIgnoreCase),
                ChecksumOwners = new Dictionary<string, FileExchangeReceipt>(StringComparer.Ordinal),
                Attempted = new Dictionary<string, DestinationBackup>(StringComparer.Ordinal),
                StagedOnce = new HashSet<string>(StringComparer.Ordinal),
                StateFiles = new Dictionary<string, FileExchangeStateEntry>(StringComparer.Ordinal),
                ControlBackups = new Dictionary<string, string?>(StringComparer.Ordinal),
                PartialOutputVisible = false
            };
        }

        private async Task<FileExchangeReceipt> ProcessEntryAsync(ProcessingContext context, FileEntry entry, CancellationToken cancellationToken)
        {
            FileExchangeOptions options = context.Options;
            string destinationPath = CombineRoot(_profile.Destination.Root, entry.RelativePath, _profile.Destination.EffectiveKind);
            FileExchangeReceipt receipt = new FileExchangeReceipt
            {
                RelativePath = entry.RelativePath,
                SourcePath = entry.FullPath,
                DestinationPath = destinationPath,
                ChecksumAlgorithm = ChecksumAlgorithmName.FromEnum(options.ChecksumAlgorithm),
                Status = FileTransferStatus.Unknown,
                Attempts = 0
            };

            int maxAttempts = options.MaxRetries + 1;
            Exception? lastError = null;
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                receipt.Attempts = attempt;
                using (var fileCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                {
                    fileCts.CancelAfter(options.TransferTimeout);
                    try
                    {
                        FileEntry current = await WaitUntilCompleteAsync(context.Source, entry, options, fileCts.Token).ConfigureAwait(false);
                        if (current.IsSymbolicLink)
                        {
                            throw new FileExchangeException(FileExchangeErrors.SymbolicLink, "A symbolic link was found: " + current.FullPath);
                        }

                        if (current.SizeBytes > options.MaxFileSizeBytes)
                        {
                            throw new FileExchangeException(FileExchangeErrors.FileTooLarge, "The source file exceeds MaxFileSizeBytes: " + current.RelativePath);
                        }

                        SourceHash sourceHash = await HashSourceAsync(context.Source, current, options.MaxFileSizeBytes, fileCts.Token).ConfigureAwait(false);
                        if (sourceHash.Size != current.SizeBytes)
                        {
                            throw new FileExchangeException(
                                FileExchangeErrors.SourceChangedDuringTransfer,
                                "The source changed size while it was being read: " + current.RelativePath);
                        }

                        receipt.SizeBytes = sourceHash.Size;
                        receipt.Checksum = sourceHash.Checksum;
                        receipt.SourceLastWriteTimeUtc = current.LastWriteTimeUtc;
                        receipt.SourceIdentity = BuildIdentity(current);

                        string pathKey = current.RelativePath;
if (context.PathOwners.TryGetValue(pathKey, out FileExchangeReceipt? nameOwner))
        {
            if (nameOwner != null &&
                string.Equals(nameOwner.Checksum, sourceHash.Checksum, StringComparison.Ordinal) && IsTerminalSuccess(nameOwner.Status))
                            {
                                receipt.Status = FileTransferStatus.SkippedDuplicate;
                                return receipt;
                            }

                            return FailReceipt(receipt, new FileExchangeException(
                                FileExchangeErrors.DuplicateName,
                                "A duplicate source name has different content: " + current.RelativePath));
                        }

                        if (options.DuplicateFilePolicy != DuplicateFilePolicy.ProcessEach &&
                            context.ChecksumOwners.TryGetValue(sourceHash.Checksum, out FileExchangeReceipt? contentOwner) &&
                            contentOwner != null &&
                            !ReferenceEquals(contentOwner, receipt) &&
                            IsTerminalSuccess(contentOwner.Status) &&
                            !string.Equals(contentOwner.RelativePath, current.RelativePath, StringComparison.Ordinal))
                        {
                            receipt.Status = FileTransferStatus.SkippedDuplicate;
                            return receipt;
                        }

                        bool priorMatches = context.StateFiles.TryGetValue(pathKey, out FileExchangeStateEntry? prior) &&
                            prior != null &&
                            string.Equals(prior.Checksum, sourceHash.Checksum, StringComparison.Ordinal) &&
                            prior.SizeBytes == sourceHash.Size;

                        if (!context.ReprocessAll && priorMatches)
                        {
                            FileEntry? priorExisting = await context.Destination.StatAsync(destinationPath, cancellationToken).ConfigureAwait(false);
                            if (priorExisting != null)
                            {
                                receipt.Status = FileTransferStatus.SkippedUnchanged;
                                return receipt;
                            }
                        }

                        FileEntry? existing = await context.Destination.StatAsync(destinationPath, cancellationToken).ConfigureAwait(false);
                        bool overwrite;
                        if (existing == null)
                        {
                            overwrite = false;
                        }
                        else
                        {
                            string? existingChecksum = await TryHashDestinationAsync(
                                context.Destination,
                                destinationPath,
                                existing.SizeBytes,
                                ChecksumAlgorithmName.FromEnum(options.ChecksumAlgorithm),
                                cancellationToken).ConfigureAwait(false);
                            if (string.Equals(existingChecksum, sourceHash.Checksum, StringComparison.Ordinal))
                            {
                                receipt.Status = FileTransferStatus.SkippedUnchanged;
                                context.StateFiles[pathKey] = new FileExchangeStateEntry
                                {
                                    RelativePath = pathKey,
                                    SizeBytes = sourceHash.Size,
                                    ChecksumAlgorithm = receipt.ChecksumAlgorithm,
                                    Checksum = sourceHash.Checksum,
                                    SourceLastWriteTimeUtc = current.LastWriteTimeUtc,
                                    BatchId = context.BatchId,
                                    PublishedAtUtc = DateTimeOffset.UtcNow
                                };
                                return receipt;
                            }

                            switch (options.OverwritePolicy)
                            {
                                case OverwritePolicy.Never:
                                    return FailReceipt(receipt, new FileExchangeException(
                                        FileExchangeErrors.DestinationExists,
                                        "The destination already exists with different content and overwrite is Never: " + current.RelativePath));
                                case OverwritePolicy.IfNewer:
                                    if (current.LastWriteTimeUtc <= existing.LastWriteTimeUtc)
                                    {
                                        receipt.Status = FileTransferStatus.SkippedUnchanged;
                                        return receipt;
                                    }

                                    overwrite = true;
                                    break;
                                case OverwritePolicy.Always:
                                    overwrite = true;
                                    break;
                                default:
                                    throw new FileExchangeException(
                                        FileExchangeErrors.InvalidConfiguration,
                                        "The overwrite policy is not valid for " + current.RelativePath);
                            }
                        }

                        string stagedPath = Path.Combine(context.StagingBatch, current.RelativePath);
                        Directory.CreateDirectory(Path.GetDirectoryName(stagedPath)!);
                        StagedFile staged = await StageAsync(context.Source, current, stagedPath, options.MaxFileSizeBytes, fileCts.Token).ConfigureAwait(false);
                        context.StagedOnce.Add(pathKey);

                        string? backup = null;
                        if (existing != null)
                        {
                            backup = Path.Combine(context.StagingBatch, "backups", SafeName(current.RelativePath) + "." + Guid.NewGuid().ToString("N") + ".bak");
                            await CopyDestinationToLocalAsync(context.Destination, destinationPath, backup, existing.SizeBytes, fileCts.Token).ConfigureAwait(false);
                        }

                        context.Attempted[destinationPath] = new DestinationBackup
                        {
                            DestinationPath = destinationPath,
                            BackupPath = backup,
                            SizeBytes = staged.Size,
                            Checksum = staged.Checksum,
                            ChecksumAlgorithm = receipt.ChecksumAlgorithm
                        };

                        await context.Destination.UploadAsync(
                            staged.Path,
                            destinationPath,
                            staged.Size,
                            staged.Checksum,
                            receipt.ChecksumAlgorithm,
                            overwrite,
                            fileCts.Token).ConfigureAwait(false);

                        receipt.Status = FileTransferStatus.Published;
                        receipt.StagingPath = staged.Path;
                        receipt.CompletedAtUtc = DateTimeOffset.UtcNow;
                        context.StateFiles[pathKey] = new FileExchangeStateEntry
                        {
                            RelativePath = pathKey,
                            SizeBytes = staged.Size,
                            ChecksumAlgorithm = receipt.ChecksumAlgorithm,
                            Checksum = staged.Checksum,
                            SourceLastWriteTimeUtc = current.LastWriteTimeUtc,
                            BatchId = context.BatchId,
                            PublishedAtUtc = DateTimeOffset.UtcNow
                        };
                        context.PathOwners[pathKey] = receipt;
                        context.ChecksumOwners[staged.Checksum] = receipt;
                        return receipt;
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (OperationCanceledException)
                    {
                        lastError = new FileExchangeException(FileExchangeErrors.IoError, "The per-file transfer timed out.");
                        if (attempt < maxAttempts)
                        {
                            await DelayRetry(options, attempt, cancellationToken).ConfigureAwait(false);
                            continue;
                        }

                        return FailReceipt(receipt, lastError);
                    }
                    catch (Exception ex)
                    {
                        lastError = ex;
                        if (attempt < maxAttempts && IsTransient(ex))
                        {
                            await DelayRetry(options, attempt, cancellationToken).ConfigureAwait(false);
                            continue;
                        }

                        return FailReceipt(receipt, lastError);
                    }
                }
            }

            return FailReceipt(receipt, lastError ?? new FileExchangeException(FileExchangeErrors.IoError, "The file transfer did not complete."));
        }

        private async Task FinalizeAsync(ProcessingContext context, FileExchangeResult result, CancellationToken cancellationToken)
        {
            FileExchangeOptions options = context.Options;
            string root = _profile.Destination.Root;
            DateTimeOffset completed = DateTimeOffset.UtcNow;
            result.CompletedAtUtc = completed;

            await BackupControlFiles(context, root, options);
            FileExchangeManifest manifest = BuildManifest(context, result, completed);
            string manifestJson = FileExchangeJson.Serialize(manifest);
            byte[] manifestBytes = Encoding.UTF8.GetBytes(manifestJson);
            string manifestPath = CombineRoot(root, options.ManifestFileName, _profile.Destination.EffectiveKind);
            string historyPath = CombineRoot(root, options.ManifestHistoryFolderName + "/" + context.BatchId + ".json", _profile.Destination.EffectiveKind);
            string statePath = CombineRoot(root, options.StateFileName, _profile.Destination.EffectiveKind);
            string readyPath = CombineRoot(root, options.ReadyMarkerName, _profile.Destination.EffectiveKind);

            try
            {
                string historyDirectory = Path.GetDirectoryName(historyPath)!;
                await context.Destination.CreateDirectoryAsync(historyDirectory, cancellationToken).ConfigureAwait(false);
                await context.Destination.WriteBytesAsync(historyPath, manifestBytes, true, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogMessage.Warning("Could not write the batch manifest history for " + context.BatchId + ".", ex);
            }

            FileExchangeState state = new FileExchangeState
            {
                StateVersion = FileExchangeState.SupportedStateVersion,
                ProfileName = _profile.Name,
                UpdatedAtUtc = completed,
                Files = new Dictionary<string, FileExchangeStateEntry>(context.StateFiles, StringComparer.Ordinal)
            };
            byte[] stateBytes = Encoding.UTF8.GetBytes(FileExchangeJson.Serialize(state));
            await context.Destination.WriteBytesAsync(statePath, stateBytes, true, cancellationToken).ConfigureAwait(false);
            await context.Destination.WriteBytesAsync(manifestPath, manifestBytes, true, cancellationToken).ConfigureAwait(false);

            string manifestChecksum = ChecksumAlgorithmName.Compute(manifestBytes, "sha256");
            FileExchangeReadyMarker ready = new FileExchangeReadyMarker
            {
                MarkerVersion = FileExchangeReadyMarker.SupportedMarkerVersion,
                BatchId = context.BatchId,
                ManifestName = options.ManifestFileName,
                ManifestChecksum = manifestChecksum,
                FileCount = manifest.FileCount,
                TotalBytes = manifest.TotalBytes,
                CompletedAtUtc = completed,
                Complete = true
            };
            byte[] readyBytes = Encoding.UTF8.GetBytes(FileExchangeJson.Serialize(ready));
            await context.Destination.WriteBytesAsync(readyPath, readyBytes, true, cancellationToken).ConfigureAwait(false);

            result.ManifestPath = manifestPath;
            result.ReadyMarkerPath = readyPath;
            await ApplyRetentionAsync(context, root, manifest, cancellationToken).ConfigureAwait(false);
        }

        private FileExchangeManifest BuildManifest(ProcessingContext context, FileExchangeResult result, DateTimeOffset completed)
        {
            List<ManifestEntry> entries = context.Receipts
                .OrderBy(r => r.RelativePath, StringComparer.Ordinal)
                .Select(r => new ManifestEntry
                {
                    RelativePath = r.RelativePath,
                    SourcePath = r.SourcePath,
                    DestinationPath = r.DestinationPath,
                    SourceIdentity = r.SourceIdentity,
                    SizeBytes = r.SizeBytes,
                    ChecksumAlgorithm = r.ChecksumAlgorithm,
                    Checksum = r.Checksum,
                    SourceLastWriteTimeUtc = r.SourceLastWriteTimeUtc,
                    Status = r.Status.ToString(),
                    Attempts = r.Attempts,
                    ErrorCode = r.ErrorCode,
                    ErrorMessage = r.ErrorMessage
                })
                .ToList();

            long fileCount = context.Receipts.Count(r => r.Status == FileTransferStatus.Published);
            long totalBytes = context.Receipts.Where(r => r.Status == FileTransferStatus.Published).Sum(r => r.SizeBytes);
            return new FileExchangeManifest
            {
                ManifestVersion = FileExchangeManifest.SupportedManifestVersion,
                BatchId = context.BatchId,
                ProfileName = _profile.Name,
                SourceKind = _profile.Source.EffectiveKind.ToString(),
                DestinationKind = _profile.Destination.EffectiveKind.ToString(),
                StartedAtUtc = result.StartedAtUtc,
                CompletedAtUtc = completed,
                ChecksumAlgorithm = ChecksumAlgorithmName.FromEnum(_profile.Options.ChecksumAlgorithm),
                FileCount = fileCount,
                TotalBytes = totalBytes,
                Entries = entries,
                Status = result.Status.ToString(),
                ErrorCount = result.Errors.Count
            };
        }

        private async Task ApplyRetentionAsync(ProcessingContext context, string root, FileExchangeManifest manifest, CancellationToken cancellationToken)
        {
            FileExchangeOptions options = context.Options;
            if (options.RetentionPolicy != RetentionPolicy.KeepGenerations)
            {
                return;
            }

            string historyDirectory = CombineRoot(root, options.ManifestHistoryFolderName, _profile.Destination.EffectiveKind);
            if (!await context.Destination.ExistsAsync(historyDirectory, cancellationToken).ConfigureAwait(false))
            {
                return;
            }

            IReadOnlyList<FileEntry> manifests = await context.Destination.ListAsync(
                historyDirectory,
                new[] { "*.json" },
                Array.Empty<string>(),
                cancellationToken).ConfigureAwait(false);
            if (manifests.Count <= options.RetainedGenerations)
            {
                return;
            }

            List<FileEntry> keep = manifests
                .OrderByDescending(e => e.LastWriteTimeUtc)
                .Take(options.RetainedGenerations)
                .ToList();
            var keepSet = new HashSet<string>(keep.Select(e => e.FullPath), StringComparer.Ordinal);
            foreach (FileEntry entry in manifests)
            {
                if (keepSet.Contains(entry.FullPath))
                {
                    continue;
                }

                try
                {
                    await context.Destination.DeleteAsync(entry.FullPath, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    LogMessage.Warning("Could not prune old manifest " + entry.FullPath + ".", ex);
                }
            }
        }

        private async Task BackupControlFiles(ProcessingContext context, string root, FileExchangeOptions options)
        {
            string[] names = new string[] { options.ManifestFileName, options.ReadyMarkerName, options.StateFileName };
            foreach (string name in names)
            {
                string path = CombineRoot(root, name, _profile.Destination.EffectiveKind);
                if (!await context.Destination.ExistsAsync(path, CancellationToken.None).ConfigureAwait(false))
                {
                    context.ControlBackups[path] = null;
                    continue;
                }

                string backup = Path.Combine(context.StagingBatch, "controls", SafeName(name) + "." + Guid.NewGuid().ToString("N") + ".bak");
                await CopyDestinationToLocalAsync(context.Destination, path, backup, MaxControlBytes, CancellationToken.None).ConfigureAwait(false);
                context.ControlBackups[path] = backup;
            }
        }

        private async Task RestoreControlBackupsAsync(ProcessingContext context)
        {
            foreach (KeyValuePair<string, string?> entry in context.ControlBackups)
            {
                try
                {
                    if (entry.Value == null)
                    {
                        if (await context.Destination.ExistsAsync(entry.Key, CancellationToken.None).ConfigureAwait(false))
                        {
                            await context.Destination.DeleteAsync(entry.Key, CancellationToken.None).ConfigureAwait(false);
                        }
                    }
                    else
                    {
                        byte[] bytes = await ReadAllBytesAsync(context.Destination, entry.Value, MaxControlBytes, CancellationToken.None).ConfigureAwait(false);
                        await context.Destination.WriteBytesAsync(entry.Key, bytes, true, CancellationToken.None).ConfigureAwait(false);
                    }
                }
                catch (Exception ex)
                {
                    context.PartialOutputVisible = true;
                    context.Errors.Add(new FileExchangeError(
                        FileExchangeErrors.IoError,
                        Redact(ex.Message) + " while restoring " + entry.Key,
                        string.Empty,
                        "restore-control"));
                }
            }
        }

        private async Task DeleteReadyMarkerAsync(ProcessingContext context)
        {
            string path = CombineRoot(_profile.Destination.Root, context.Options.ReadyMarkerName, _profile.Destination.EffectiveKind);
            try
            {
                if (await context.Destination.ExistsAsync(path, CancellationToken.None).ConfigureAwait(false))
                {
                    await context.Destination.DeleteAsync(path, CancellationToken.None).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                context.PartialOutputVisible = true;
                context.Errors.Add(new FileExchangeError(
                    FileExchangeErrors.IoError,
                    Redact(ex.Message) + " while deleting the ready marker",
                    string.Empty,
                    "delete-ready"));
            }
        }

        private async Task RollbackAsync(ProcessingContext context)
        {
            foreach (KeyValuePair<string, DestinationBackup> entry in context.Attempted)
            {
                DestinationBackup backup = entry.Value;
                try
                {
                    using var rollbackCts = new CancellationTokenSource(TimeSpan.FromMinutes(2));
                    if (backup.BackupPath == null)
                    {
                        await context.Destination.DeleteAsync(backup.DestinationPath, rollbackCts.Token).ConfigureAwait(false);
                    }
                    else
                    {
                        await context.Destination.UploadAsync(
                            backup.BackupPath,
                            backup.DestinationPath,
                            backup.SizeBytes,
                            backup.Checksum,
                            backup.ChecksumAlgorithm,
                            true,
                            rollbackCts.Token).ConfigureAwait(false);
                    }
                }
                catch (Exception ex)
                {
                    context.PartialOutputVisible = true;
                    context.Errors.Add(new FileExchangeError(
                        FileExchangeErrors.IoError,
                        Redact(ex.Message) + " while rolling back " + backup.DestinationPath,
                        string.Empty,
                        "rollback"));
                }
            }
        }

        private async Task<StagedFile> StageAsync(
            IFileTransport source,
            FileEntry entry,
            string stagedPath,
            long maxBytes,
            CancellationToken cancellationToken)
        {
            string directory = Path.GetDirectoryName(stagedPath)!;
            Directory.CreateDirectory(directory);
            string temporary = stagedPath + "." + Guid.NewGuid().ToString("N") + ".part";
            try
            {
                SourceHash hash;
                using (Stream sourceStream = await source.OpenReadAsync(entry.FullPath, maxBytes, cancellationToken).ConfigureAwait(false))
                using (FileStream destination = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None, HashBufferSize, FileOptions.SequentialScan))
                {
                    hash = await CopyAndHashAsync(sourceStream, destination, ChecksumAlgorithmName.FromEnum(_profile.Options.ChecksumAlgorithm), maxBytes, cancellationToken).ConfigureAwait(false);
                    if (hash.Size != entry.SizeBytes)
                    {
                        throw new FileExchangeException(
                            FileExchangeErrors.SourceChangedDuringTransfer,
                            "The source changed size while it was being staged: " + entry.RelativePath);
                    }

                    destination.Flush();
                }

                FileEntry? after = await source.StatAsync(entry.FullPath, cancellationToken).ConfigureAwait(false);
                if (after == null || after.SizeBytes != entry.SizeBytes || after.LastWriteTimeUtc != entry.LastWriteTimeUtc)
                {
                    throw new FileExchangeException(
                        FileExchangeErrors.SourceChangedDuringTransfer,
                        "The source changed while it was being staged: " + entry.RelativePath);
                }

                using (Stream verify = await source.OpenReadAsync(entry.FullPath, maxBytes, cancellationToken).ConfigureAwait(false))
                {
                    SourceHash verifyHash = await HashAndCountAsync(verify, ChecksumAlgorithmName.FromEnum(_profile.Options.ChecksumAlgorithm), maxBytes, cancellationToken).ConfigureAwait(false);
                    if (!string.Equals(verifyHash.Checksum, hash.Checksum, StringComparison.Ordinal) || verifyHash.Size != hash.Size)
                    {
                        throw new FileExchangeException(
                            FileExchangeErrors.SourceChangedDuringTransfer,
                            "The source changed while it was being staged: " + entry.RelativePath);
                    }
                }

                File.Move(temporary, stagedPath, overwrite: true);
                return new StagedFile(stagedPath, hash.Size, hash.Checksum);
            }
            catch
            {
                TryDeleteFile(temporary);
                throw;
            }
        }

        private async Task<SourceHash> HashSourceAsync(IFileTransport source, FileEntry entry, long maxBytes, CancellationToken cancellationToken)
        {
            await using Stream stream = await source.OpenReadAsync(entry.FullPath, maxBytes, cancellationToken).ConfigureAwait(false);
            SourceHash hash = await HashAndCountAsync(stream, ChecksumAlgorithmName.FromEnum(_profile.Options.ChecksumAlgorithm), maxBytes, cancellationToken).ConfigureAwait(false);
            if (hash.Size != entry.SizeBytes)
            {
                throw new FileExchangeException(
                    FileExchangeErrors.SourceChangedDuringTransfer,
                    "The source changed size while it was being read: " + entry.RelativePath);
            }

            return hash;
        }

        private async Task<SourceHash> HashAndCountAsync(Stream stream, string algorithm, long maxBytes, CancellationToken cancellationToken)
        {
            using (HashAlgorithm hash = ChecksumAlgorithmName.Create(algorithm))
            {
                byte[] buffer = new byte[HashBufferSize];
                long total = 0;
                int read;
                while ((read = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0)
                {
                    total += read;
                    if (total > maxBytes)
                    {
                        throw new FileExchangeException(FileExchangeErrors.FileTooLarge, "The file exceeded MaxFileSizeBytes while being read.");
                    }

                    hash.TransformBlock(buffer, 0, read, null, 0);
                }

                hash.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                return new SourceHash(total, Convert.ToHexString(hash.Hash ?? Array.Empty<byte>()).ToLowerInvariant());
            }
        }

        private async Task<SourceHash> CopyAndHashAsync(Stream source, Stream destination, string algorithm, long maxBytes, CancellationToken cancellationToken)
        {
            using (HashAlgorithm hash = ChecksumAlgorithmName.Create(algorithm))
            {
                byte[] buffer = new byte[HashBufferSize];
                long total = 0;
                int read;
                while ((read = await source.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0)
                {
                    total += read;
                    if (total > maxBytes)
                    {
                        throw new FileExchangeException(FileExchangeErrors.FileTooLarge, "The file exceeded MaxFileSizeBytes while being staged.");
                    }

                    await destination.WriteAsync(buffer, 0, read, cancellationToken).ConfigureAwait(false);
                    hash.TransformBlock(buffer, 0, read, null, 0);
                }

                hash.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                destination.Flush();
                return new SourceHash(total, Convert.ToHexString(hash.Hash ?? Array.Empty<byte>()).ToLowerInvariant());
            }
        }

        private async Task<FileEntry> WaitUntilCompleteAsync(IFileTransport source, FileEntry entry, FileExchangeOptions options, CancellationToken cancellationToken)
        {
            DateTimeOffset started = DateTimeOffset.UtcNow;
            FileEntry? previous = null;
            int stable = 0;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                FileEntry? current = await source.StatAsync(entry.FullPath, cancellationToken).ConfigureAwait(false);
                if (current == null)
                {
                    throw new FileExchangeException(FileExchangeErrors.SourceNotFound, "The source file disappeared: " + entry.FullPath);
                }

                if (current.IsSymbolicLink)
                {
                    throw new FileExchangeException(FileExchangeErrors.SymbolicLink, "A symbolic link was found: " + current.FullPath);
                }

                if (!options.WaitForStability)
                {
                    return current;
                }

                if (previous != null &&
                    current.SizeBytes == previous.SizeBytes &&
                    current.LastWriteTimeUtc == previous.LastWriteTimeUtc)
                {
                    stable++;
                }
                else
                {
                    stable = 0;
                }

                if (stable >= options.StabilityStableChecks)
                {
                    return current;
                }

                if (DateTimeOffset.UtcNow - started > options.StabilityTimeout)
                {
                    throw new FileExchangeException(FileExchangeErrors.FileNotStable, "The source file did not become stable: " + entry.FullPath);
                }

                previous = current;
                await Task.Delay(options.StabilityInterval, cancellationToken).ConfigureAwait(false);
            }
        }

        private async Task<string?> TryHashDestinationAsync(
            IFileTransport destination,
            string path,
            long expectedSize,
            string algorithm,
            CancellationToken cancellationToken)
        {
            FileEntry? entry = await destination.StatAsync(path, cancellationToken).ConfigureAwait(false);
            if (entry == null)
            {
                return null;
            }

            if (entry.SizeBytes != expectedSize)
            {
                return null;
            }

            try
            {
                await using Stream stream = await destination.OpenReadAsync(path, expectedSize, cancellationToken).ConfigureAwait(false);
                SourceHash hash = await HashAndCountAsync(stream, algorithm, expectedSize, cancellationToken).ConfigureAwait(false);
                return hash.Checksum;
            }
            catch (FileExchangeException ex) when (ex.Code == FileExchangeErrors.SourceNotFound)
            {
                return null;
            }
        }

        private async Task<string> HashDestinationAsync(
            IFileTransport destination,
            string path,
            long expectedSize,
            string algorithm,
            CancellationToken cancellationToken)
        {
            await using Stream stream = await destination.OpenReadAsync(path, expectedSize, cancellationToken).ConfigureAwait(false);
            SourceHash hash = await HashAndCountAsync(stream, algorithm, expectedSize, cancellationToken).ConfigureAwait(false);
            if (hash.Size != expectedSize)
            {
                throw new FileExchangeException(FileExchangeErrors.ChecksumMismatch, "The delivered file size changed while it was being read: " + path);
            }

            return hash.Checksum;
        }

        private async Task CopyDestinationToLocalAsync(
            IFileTransport destination,
            string destinationPath,
            string localPath,
            long expectedSize,
            CancellationToken cancellationToken)
        {
            string directory = Path.GetDirectoryName(localPath)!;
            Directory.CreateDirectory(directory);
            string temporary = localPath + "." + Guid.NewGuid().ToString("N") + ".part";
            try
            {
                await using Stream source = await destination.OpenReadAsync(destinationPath, expectedSize, cancellationToken).ConfigureAwait(false);
                long total = 0;
                using (FileStream target = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None, HashBufferSize, FileOptions.SequentialScan))
                {
                    byte[] buffer = new byte[HashBufferSize];
                    int read;
                    while ((read = await source.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0)
                    {
                        total += read;
                        if (total > expectedSize)
                        {
                            throw new FileExchangeException(
                                FileExchangeErrors.SourceChangedDuringTransfer,
                                "The destination changed while it was being backed up: " + destinationPath);
                        }

                        await target.WriteAsync(buffer, 0, read, cancellationToken).ConfigureAwait(false);
                    }

                    target.Flush();
                }

                if (total != expectedSize)
                {
                    throw new FileExchangeException(
                        FileExchangeErrors.ChecksumMismatch,
                        "The backup size does not match the destination: " + destinationPath);
                }

                File.Move(temporary, localPath, overwrite: true);
            }
            catch
            {
                TryDeleteFile(temporary);
                throw;
            }
        }

        private async Task<byte[]> ReadAllBytesAsync(IFileTransport transport, string path, long maxBytes, CancellationToken cancellationToken)
        {
            await using Stream stream = await transport.OpenReadAsync(path, maxBytes, cancellationToken).ConfigureAwait(false);
            using (MemoryStream memory = new MemoryStream())
            {
                await stream.CopyToAsync(memory, HashBufferSize, cancellationToken).ConfigureAwait(false);
                if (memory.Length > maxBytes)
                {
                    throw new FileExchangeException(FileExchangeErrors.FileTooLarge, "The file exceeded the control-file size limit: " + path);
                }

                return memory.ToArray();
            }
        }

        private async Task<Dictionary<string, FileExchangeStateEntry>> LoadStateFilesAsync(IFileTransport destination, CancellationToken cancellationToken)
        {
            string path = CombineRoot(_profile.Destination.Root, _profile.Options.StateFileName, _profile.Destination.EffectiveKind);
            if (!await destination.ExistsAsync(path, cancellationToken).ConfigureAwait(false))
            {
                return new Dictionary<string, FileExchangeStateEntry>(StringComparer.Ordinal);
            }

            try
            {
                byte[] bytes = await ReadAllBytesAsync(destination, path, MaxControlBytes, cancellationToken).ConfigureAwait(false);
                FileExchangeState state = FileExchangeJson.Deserialize<FileExchangeState>(Encoding.UTF8.GetString(bytes), "The exchange state");
                if (!string.Equals(state.ProfileName, _profile.Name, StringComparison.Ordinal))
                {
                    return new Dictionary<string, FileExchangeStateEntry>(StringComparer.Ordinal);
                }

                Dictionary<string, FileExchangeStateEntry> files = new Dictionary<string, FileExchangeStateEntry>(StringComparer.Ordinal);
                if (state.Files != null)
                {
                    foreach (KeyValuePair<string, FileExchangeStateEntry> entry in state.Files)
                    {
                        if (entry.Value != null && !string.IsNullOrWhiteSpace(entry.Key))
                        {
                            files[entry.Key] = entry.Value;
                        }
                    }
                }

                return files;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogMessage.Warning("The exchange state could not be read and will be rebuilt; the destination content will still be checked.", ex);
                return new Dictionary<string, FileExchangeStateEntry>(StringComparer.Ordinal);
            }
        }

        private async Task<Dictionary<string, (long Size, string Checksum)>> LoadDeliveredAsync(IFileTransport destination, CancellationToken cancellationToken)
        {
            string root = _profile.Destination.Root;
            string manifestPath = CombineRoot(root, _profile.Options.ManifestFileName, _profile.Destination.EffectiveKind);
            if (await destination.ExistsAsync(manifestPath, cancellationToken).ConfigureAwait(false))
            {
                try
                {
                    byte[] bytes = await ReadAllBytesAsync(destination, manifestPath, MaxControlBytes, cancellationToken).ConfigureAwait(false);
                    FileExchangeManifest manifest = FileExchangeJson.Deserialize<FileExchangeManifest>(Encoding.UTF8.GetString(bytes), "The manifest");
                    var delivered = new Dictionary<string, (long Size, string Checksum)>(StringComparer.Ordinal);
                    foreach (ManifestEntry entry in manifest.Entries)
                    {
                        if (string.Equals(entry.Status, nameof(FileTransferStatus.Published), StringComparison.Ordinal))
                        {
                            delivered[entry.RelativePath] = (entry.SizeBytes, entry.Checksum);
                        }
                    }

                    return delivered;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    LogMessage.Warning("The current manifest could not be read; reconciliation will use the state file.", ex);
                }
            }

            string statePath = CombineRoot(root, _profile.Options.StateFileName, _profile.Destination.EffectiveKind);
            if (await destination.ExistsAsync(statePath, cancellationToken).ConfigureAwait(false))
            {
                try
                {
                    byte[] bytes = await ReadAllBytesAsync(destination, statePath, MaxControlBytes, cancellationToken).ConfigureAwait(false);
                    FileExchangeState state = FileExchangeJson.Deserialize<FileExchangeState>(Encoding.UTF8.GetString(bytes), "The exchange state");
                    var delivered = new Dictionary<string, (long Size, string Checksum)>(StringComparer.Ordinal);
                    if (state.Files != null)
                    {
                        foreach (KeyValuePair<string, FileExchangeStateEntry> entry in state.Files)
                        {
                            delivered[entry.Key] = (entry.Value.SizeBytes, entry.Value.Checksum);
                        }
                    }

                    return delivered;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    LogMessage.Warning("The exchange state could not be read for reconciliation.", ex);
                }
            }

            return new Dictionary<string, (long Size, string Checksum)>(StringComparer.Ordinal);
        }

        private void CompleteResult(FileExchangeResult result, ProcessingContext? context, DateTimeOffset started)
        {
            result.CompletedAtUtc = DateTimeOffset.UtcNow;
            result.Duration = result.CompletedAtUtc - started;
            List<FileExchangeReceipt> receipts = context?.Receipts ?? new List<FileExchangeReceipt>();
            result.Receipts = receipts.OrderBy(r => r.RelativePath, StringComparer.Ordinal).ToList();
            result.StagedCount = context?.StagedOnce.Count ?? 0;
            result.TransferredCount = result.PublishedCount;
            result.VerifiedCount = result.PublishedCount;
            result.PublishedCount = result.Receipts.Count(r => r.Status == FileTransferStatus.Published);
            result.SkippedUnchangedCount = result.Receipts.Count(r => r.Status == FileTransferStatus.SkippedUnchanged);
            result.SkippedDuplicateCount = result.Receipts.Count(r => r.Status == FileTransferStatus.SkippedDuplicate);
            result.FailedCount = result.Receipts.Count(r => r.Status == FileTransferStatus.Failed);
            result.CanceledCount = result.Receipts.Count(r => r.Status == FileTransferStatus.Canceled);
            result.QuarantinedCount = result.Receipts.Count(r => r.Status == FileTransferStatus.Quarantined);
            result.Errors = result.Errors.Concat(context?.Errors ?? Enumerable.Empty<FileExchangeError>()).ToList();
        }

        private void CleanupStaging(string stagingBatch, bool clean)
        {
            if (clean)
            {
                TryDeleteDirectory(stagingBatch);
            }
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                LogMessage.Warning("A file could not be deleted: " + path, ex);
            }
        }

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                LogMessage.Warning("Staging could not be deleted: " + path, ex);
            }
        }

        private static string CombineRoot(string root, string relative, FileExchangeKind kind)
        {
            if (string.IsNullOrWhiteSpace(root))
            {
                throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "The root must not be empty.");
            }

            if (kind == FileExchangeKind.Sftp)
            {
                string trimmed = root.Replace('\\', '/').TrimEnd('/');
                return trimmed + "/" + relative.Replace('\\', '/').TrimStart('/');
            }

            return Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
        }

        private static string BuildIdentity(FileEntry entry)
        {
            return string.Concat(
                entry.RelativePath,
                "|",
                entry.SizeBytes.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "|",
                entry.LastWriteTimeUtc.UtcDateTime.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
        }

        private static bool IsTerminalSuccess(FileTransferStatus status)
        {
            return status == FileTransferStatus.Published || status == FileTransferStatus.SkippedUnchanged || status == FileTransferStatus.SkippedDuplicate;
        }

        private static bool IsTransient(Exception exception)
        {
            if (exception is FileExchangeException exchange)
            {
                return exchange.Code == FileExchangeErrors.IoError ||
                    exchange.Code == FileExchangeErrors.TransportError ||
                    exchange.Code == FileExchangeErrors.SftpError ||
                    exchange.Code == FileExchangeErrors.SourceChangedDuringTransfer ||
                    exchange.Code == FileExchangeErrors.ChecksumMismatch ||
                    exchange.Code == FileExchangeErrors.FileNotStable ||
                    exchange.Code == FileExchangeErrors.SourceNotFound;
            }

            return exception is IOException or TimeoutException;
        }

        private static async Task DelayRetry(FileExchangeOptions options, int attempt, CancellationToken cancellationToken)
        {
            double factor = Math.Pow(options.RetryBackoffFactor, attempt - 1);
            double milliseconds = options.RetryDelay.TotalMilliseconds * factor;
            if (double.IsNaN(milliseconds) || double.IsInfinity(milliseconds) || milliseconds > 60000)
            {
                milliseconds = 60000;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(milliseconds), cancellationToken).ConfigureAwait(false);
        }

        private FileExchangeReceipt FailReceipt(FileExchangeReceipt receipt, Exception error)
        {
            receipt.Status = FileTransferStatus.Failed;
            receipt.CompletedAtUtc = DateTimeOffset.UtcNow;
            if (error is FileExchangeException exchange)
            {
                receipt.ErrorCode = exchange.Code;
                receipt.ErrorMessage = Redact(exchange.Message);
            }
            else
            {
                receipt.ErrorCode = FileExchangeErrors.IoError;
                receipt.ErrorMessage = Redact(error.Message);
            }

            return receipt;
        }

        private static string Redact(string message)
        {
            return MessageRedactor.Redact(message);
        }

        private static string SafeName(string relativePath)
        {
            var builder = new StringBuilder(Math.Min(200, relativePath.Length + 1));
            foreach (char c in relativePath)
            {
                if (c == '/' || c == '\\' || char.IsControl(c))
                {
                    builder.Append('_');
                }
                else if (char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.' || c == ' ')
                {
                    builder.Append(c);
                }
                else
                {
                    builder.Append('_');
                }
            }

            string result = builder.ToString().Trim();
            return string.IsNullOrEmpty(result) ? "file" : result;
        }

        private void Validate()
        {
            _profile.Validate();
            _profile.Options.Validate();
            if (_profile.Source.EffectiveKind == FileExchangeKind.Sftp && _credentials == null)
            {
                throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "An SFTP source requires a credential provider.");
            }

            if (_profile.Destination.EffectiveKind == FileExchangeKind.Sftp && _credentials == null)
            {
                throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "An SFTP destination requires a credential provider.");
            }
        }

        private IFileTransport CreateTransport(FileExchangeEndpoint endpoint)
        {
            if (endpoint.EffectiveKind == FileExchangeKind.LocalDrop)
            {
                return new LocalFileTransport(endpoint.Root);
            }

            if (_credentials == null)
            {
                throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "An SFTP endpoint requires a credential provider.");
            }

            ISftpConnectionFactory factory = _sftpFactory ?? new SftpConnectionFactory();
            return new SftpFileTransport(endpoint, _credentials, factory, _profile.Options);
        }

        private sealed class ProcessingContext
        {
            public ProcessingContext()
            {
                StagedOnce = new HashSet<string>(StringComparer.Ordinal);
                PathOwners = new Dictionary<string, FileExchangeReceipt>(StringComparer.OrdinalIgnoreCase);
                ChecksumOwners = new Dictionary<string, FileExchangeReceipt>(StringComparer.Ordinal);
                Attempted = new Dictionary<string, DestinationBackup>(StringComparer.Ordinal);
                StateFiles = new Dictionary<string, FileExchangeStateEntry>(StringComparer.Ordinal);
                ControlBackups = new Dictionary<string, string?>(StringComparer.Ordinal);
                Receipts = new List<FileExchangeReceipt>();
                Errors = new List<FileExchangeError>();
            }

            public string BatchId { get; set; } = string.Empty;

            public string StagingBatch { get; set; } = string.Empty;

            public FileExchangeOptions Options { get; set; } = new FileExchangeOptions();

            public bool ReprocessAll { get; set; }

            public IFileTransport Source { get; set; } = new NullTransport();

            public IFileTransport Destination { get; set; } = new NullTransport();

            public List<FileExchangeReceipt> Receipts { get; set; }

            public List<FileExchangeError> Errors { get; set; }

            public Dictionary<string, FileExchangeReceipt> PathOwners { get; set; }

            public Dictionary<string, FileExchangeReceipt> ChecksumOwners { get; set; }

            public Dictionary<string, DestinationBackup> Attempted { get; set; }

            public HashSet<string> StagedOnce { get; set; }

            public Dictionary<string, FileExchangeStateEntry> StateFiles { get; set; }

            public Dictionary<string, string?> ControlBackups { get; set; }

            public bool PartialOutputVisible { get; set; }
        }

        private sealed class DestinationBackup
        {
            public string DestinationPath { get; set; } = string.Empty;

            public string? BackupPath { get; set; }

            public long SizeBytes { get; set; }

            public string Checksum { get; set; } = string.Empty;

            public string ChecksumAlgorithm { get; set; } = string.Empty;
        }

        private sealed class StagedFile
        {
            public StagedFile(string path, long size, string checksum)
            {
                Path = path;
                Size = size;
                Checksum = checksum;
            }

            public string Path { get; }

            public long Size { get; }

            public string Checksum { get; }
        }

        private sealed class SourceHash
        {
            public SourceHash(long size, string checksum)
            {
                Size = size;
                Checksum = checksum;
            }

            public long Size { get; }

            public string Checksum { get; }
        }

        /// <summary>A transport that is never used; it keeps the context non-nullable before assignment.</summary>
        private sealed class NullTransport : IFileTransport
        {
            public FileExchangeKind Kind => FileExchangeKind.Unknown;

            public Task<IReadOnlyList<FileEntry>> ListAsync(string root, IReadOnlyList<string> includePatterns, IReadOnlyList<string> excludePatterns, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("The transport was not initialized.");
            }

            public Task<FileEntry?> StatAsync(string path, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("The transport was not initialized.");
            }

            public Task<Stream> OpenReadAsync(string path, long maxBytes, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("The transport was not initialized.");
            }

            public Task<FileUploadResult> UploadAsync(string localPath, string destinationPath, long expectedSize, string expectedChecksum, string checksumAlgorithm, bool overwrite, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("The transport was not initialized.");
            }

            public Task WriteBytesAsync(string destinationPath, byte[] data, bool overwrite, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("The transport was not initialized.");
            }

            public Task RenameAsync(string fromPath, string toPath, bool overwrite, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("The transport was not initialized.");
            }

            public Task DeleteAsync(string path, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("The transport was not initialized.");
            }

            public Task CreateDirectoryAsync(string path, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("The transport was not initialized.");
            }

            public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("The transport was not initialized.");
            }

            public void Dispose()
            {
            }
        }
    }
}