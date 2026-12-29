// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Repository.Relational;
using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.Repository.MySql.Tests;

public sealed class ProviderCapabilityTests
{
    /// <summary>Proves that every known capability has exactly one declaration and Supports agrees with it.</summary>
    [Fact]
    public void Matrix_DeclaresEveryCapabilityExactlyOnce()
    {
        ProviderCapabilityMatrix matrix = MySqlProviderCapabilities.Matrix;
        int knownCapabilities = 0;
        foreach (RepositoryCapability capability in Enum.GetValues<RepositoryCapability>())
        {
            if (capability == RepositoryCapability.Unknown)
            {
                continue;
            }

            knownCapabilities++;
            CapabilityDeclaration declaration = matrix.DeclarationFor(capability);
            Assert.Equal(capability, declaration.Capability);
            Assert.NotEqual(RepositoryCapabilitySupport.Unknown, declaration.Support);
            Assert.Equal(declaration.Support == RepositoryCapabilitySupport.Supported, matrix.Supports(capability));
        }

        Assert.Equal(knownCapabilities, matrix.Declarations.Count);
    }

    /// <summary>Proves that the MySQL package identifies itself with its package id in conformance errors.</summary>
    [Fact]
    public void Matrix_DeclaresPackageProviderName()
    {
        Assert.Equal("AnointedAutomation.Repository.MySql", MySqlProviderCapabilities.ProviderName);
        Assert.Equal(MySqlProviderCapabilities.ProviderName, MySqlProviderCapabilities.Matrix.ProviderName);
    }

    /// <summary>Proves that the current MySQL gaps are marked unsupported, not silently omitted or claimed.</summary>
    [Fact]
    public void Matrix_MarksKnownGapsUnsupported()
    {
        ProviderCapabilityMatrix matrix = MySqlProviderCapabilities.Matrix;

        Assert.False(matrix.Supports(RepositoryCapability.ScopedTenantLifecycle));
        Assert.False(matrix.Supports(RepositoryCapability.CancellationAndTimeouts));
        Assert.False(matrix.Supports(RepositoryCapability.IdentifierSafety));
        Assert.False(matrix.Supports(RepositoryCapability.BoundedStreaming));
        Assert.False(matrix.Supports(RepositoryCapability.KeysetPagination));
        Assert.False(matrix.Supports(RepositoryCapability.NativeBulkReconciliation));
        Assert.False(matrix.Supports(RepositoryCapability.TransactionIsolation));
        Assert.False(matrix.Supports(RepositoryCapability.AuditHistory));
        Assert.False(matrix.Supports(RepositoryCapability.OptInQueues));
    }

    /// <summary>Proves that every unsupported MySQL capability states why and that Require reports it explicitly.</summary>
    [Fact]
    public void Matrix_UnsupportedCapabilitiesStateReasonAndRequireThrows()
    {
        ProviderCapabilityMatrix matrix = MySqlProviderCapabilities.Matrix;
        foreach (KeyValuePair<RepositoryCapability, CapabilityDeclaration> entry in matrix.Declarations)
        {
            CapabilityDeclaration declaration = entry.Value;
            if (declaration.Support == RepositoryCapabilitySupport.Supported)
            {
                matrix.Require(declaration.Capability);
                continue;
            }

            Assert.False(string.IsNullOrWhiteSpace(declaration.Reason));
            UnsupportedRepositoryCapabilityException error = Assert.Throws<UnsupportedRepositoryCapabilityException>(
                () => matrix.Require(declaration.Capability));
            Assert.Equal(matrix.ProviderName, error.ProviderName);
            Assert.Equal(declaration.Capability, error.Capability);
            Assert.Equal(declaration.Reason, error.Reason);
        }
    }

}
