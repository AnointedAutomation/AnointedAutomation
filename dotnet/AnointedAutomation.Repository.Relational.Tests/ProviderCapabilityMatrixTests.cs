// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.Repository.Relational.Tests;

public sealed class ProviderCapabilityMatrixTests
{
    /// <summary>Proves that an unknown capability value is rejected instead of being stored.</summary>
    [Fact]
    public void CapabilityDeclaration_RejectsUnknownCapability()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CapabilityDeclaration(RepositoryCapability.Unknown, RepositoryCapabilitySupport.Supported));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CapabilityDeclaration((RepositoryCapability)999, RepositoryCapabilitySupport.Supported));
    }

    /// <summary>Proves that an unknown support level is rejected instead of hiding the declaration.</summary>
    [Fact]
    public void CapabilityDeclaration_RejectsUnknownSupport()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CapabilityDeclaration(RepositoryCapability.TypedCrud, RepositoryCapabilitySupport.Unknown));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CapabilityDeclaration(RepositoryCapability.TypedCrud, (RepositoryCapabilitySupport)999));
    }

    /// <summary>Proves that an unsupported declaration without a reason is rejected, so gaps are never silent.</summary>
    [Fact]
    public void CapabilityDeclaration_RequiresReasonWhenUnsupported()
    {
        Assert.Throws<ArgumentException>(() =>
            new CapabilityDeclaration(RepositoryCapability.OptInQueues, RepositoryCapabilitySupport.Unsupported));
        Assert.Throws<ArgumentException>(() =>
            new CapabilityDeclaration(RepositoryCapability.OptInQueues, RepositoryCapabilitySupport.Unsupported, " "));

        CapabilityDeclaration declaration = new CapabilityDeclaration(
            RepositoryCapability.OptInQueues, RepositoryCapabilitySupport.Unsupported, "No queue abstraction.");

        Assert.Equal(RepositoryCapability.OptInQueues, declaration.Capability);
        Assert.Equal(RepositoryCapabilitySupport.Unsupported, declaration.Support);
        Assert.Equal("No queue abstraction.", declaration.Reason);
    }

    /// <summary>Proves that every known capability can be declared as supported or as unsupported with a reason.</summary>
    [Fact]
    public void EveryKnownCapabilityCanBeDeclared()
    {
        foreach (RepositoryCapability capability in Enum.GetValues<RepositoryCapability>())
        {
            if (capability == RepositoryCapability.Unknown)
            {
                continue;
            }

            ProviderCapabilityMatrix supported = new ProviderCapabilityMatrix(
                "Fake", new CapabilityDeclaration[] { new CapabilityDeclaration(capability, RepositoryCapabilitySupport.Supported) });
            ProviderCapabilityMatrix unsupported = new ProviderCapabilityMatrix(
                "Fake", new CapabilityDeclaration[] { new CapabilityDeclaration(capability, RepositoryCapabilitySupport.Unsupported, "Not provided.") });

            Assert.True(supported.Supports(capability));
            Assert.False(unsupported.Supports(capability));
        }
    }

    /// <summary>Proves that a matrix fails fast when a capability was never declared for the provider.</summary>
    [Fact]
    public void Matrix_DeclarationFor_FailsForUndeclaredCapability()
    {
        ProviderCapabilityMatrix matrix = new ProviderCapabilityMatrix(
            "Fake", new CapabilityDeclaration[] { new CapabilityDeclaration(RepositoryCapability.TypedCrud, RepositoryCapabilitySupport.Supported) });

        Assert.Throws<InvalidOperationException>(() => matrix.DeclarationFor(RepositoryCapability.OptInQueues));
    }

    /// <summary>Proves that a repeated capability declaration is rejected instead of keeping the last value.</summary>
    [Fact]
    public void Matrix_RejectsDuplicateCapability()
    {
        CapabilityDeclaration[] declarations = new CapabilityDeclaration[]
        {
            new CapabilityDeclaration(RepositoryCapability.TypedCrud, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.TypedCrud, RepositoryCapabilitySupport.Unsupported, "Changed mind."),
        };

        Assert.Throws<ArgumentException>(() => new ProviderCapabilityMatrix("Fake", declarations));
    }

    /// <summary>Proves that a matrix with no declarations is rejected; a provider cannot declare nothing.</summary>
    [Fact]
    public void Matrix_RejectsEmptyDeclarations()
    {
        Assert.Throws<ArgumentException>(() =>
            new ProviderCapabilityMatrix("Fake", Array.Empty<CapabilityDeclaration>()));
    }

    /// <summary>Proves that a matrix requires a non-blank provider name for error reporting.</summary>
    [Fact]
    public void Matrix_RejectsInvalidProviderName()
    {
        CapabilityDeclaration[] declarations = new CapabilityDeclaration[]
        {
            new CapabilityDeclaration(RepositoryCapability.TypedCrud, RepositoryCapabilitySupport.Supported),
        };

        Assert.ThrowsAny<ArgumentException>(() => new ProviderCapabilityMatrix(null!, declarations));
        Assert.Throws<ArgumentException>(() => new ProviderCapabilityMatrix(" ", declarations));
    }

    /// <summary>Proves that Require fails fast when a capability was never declared for the provider.</summary>
    [Fact]
    public void Matrix_Require_FailsForUndeclaredCapability()
    {
        ProviderCapabilityMatrix matrix = new ProviderCapabilityMatrix(
            "Fake", new CapabilityDeclaration[] { new CapabilityDeclaration(RepositoryCapability.TypedCrud, RepositoryCapabilitySupport.Supported) });

        Assert.Throws<InvalidOperationException>(() => matrix.Require(RepositoryCapability.OptInQueues));
    }

    /// <summary>Proves that Require passes a supported capability and throws a detailed error for an unsupported one.</summary>
    [Fact]
    public void Matrix_Require_ReturnsForSupportedAndThrowsForUnsupported()
    {
        ProviderCapabilityMatrix matrix = new ProviderCapabilityMatrix(
            "Fake",
            new CapabilityDeclaration[]
            {
                new CapabilityDeclaration(RepositoryCapability.TypedCrud, RepositoryCapabilitySupport.Supported),
                new CapabilityDeclaration(RepositoryCapability.OptInQueues, RepositoryCapabilitySupport.Unsupported, "No queue abstraction."),
            });

        matrix.Require(RepositoryCapability.TypedCrud);
        UnsupportedRepositoryCapabilityException error = Assert.Throws<UnsupportedRepositoryCapabilityException>(
            () => matrix.Require(RepositoryCapability.OptInQueues));

        Assert.Equal("Fake", error.ProviderName);
        Assert.Equal(RepositoryCapability.OptInQueues, error.Capability);
        Assert.Equal("No queue abstraction.", error.Reason);
        Assert.Contains("Fake", error.Message, StringComparison.Ordinal);
        Assert.Contains("OptInQueues", error.Message, StringComparison.Ordinal);
        Assert.Contains("No queue abstraction.", error.Message, StringComparison.Ordinal);
        Assert.False(matrix.Supports(RepositoryCapability.OptInQueues));
    }

    /// <summary>Proves that Supports rejects unknown and undefined capability values instead of returning false.</summary>
    [Fact]
    public void Matrix_Supports_RejectsUnknownAndUndefinedCapability()
    {
        ProviderCapabilityMatrix matrix = new ProviderCapabilityMatrix(
            "Fake", new CapabilityDeclaration[] { new CapabilityDeclaration(RepositoryCapability.TypedCrud, RepositoryCapabilitySupport.Supported) });

        Assert.Throws<ArgumentOutOfRangeException>(() => matrix.Supports(RepositoryCapability.Unknown));
        Assert.Throws<ArgumentOutOfRangeException>(() => matrix.Supports((RepositoryCapability)999));
    }

    /// <summary>Proves that the exception rejects an invalid provider name or capability.</summary>
    [Fact]
    public void UnsupportedException_RejectsInvalidArguments()
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            new UnsupportedRepositoryCapabilityException(null!, RepositoryCapability.OptInQueues, "No queue."));
        Assert.Throws<ArgumentException>(() =>
            new UnsupportedRepositoryCapabilityException(" ", RepositoryCapability.OptInQueues, "No queue."));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new UnsupportedRepositoryCapabilityException("Fake", RepositoryCapability.Unknown, "No queue."));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new UnsupportedRepositoryCapabilityException("Fake", (RepositoryCapability)999, "No queue."));
    }
}
