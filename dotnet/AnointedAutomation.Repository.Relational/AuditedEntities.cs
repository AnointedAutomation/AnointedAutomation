// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Repository.Relational;

/// <summary>Provider-neutral contract for an entity that records its creation time.</summary>
public interface ICreatedEntity
{
    /// <summary>The UTC time the entity was created; immutable after insert.</summary>
    DateTime CreatedAt { get; set; }
}

/// <summary>Provider-neutral contract for an entity that records its last update time.</summary>
public interface IUpdatedEntity
{
    /// <summary>The UTC time of the most recent write.</summary>
    DateTime UpdatedAt { get; set; }
}

/// <summary>Provider-neutral contract for an entity that keeps a capped change history.</summary>
public interface IAuditedEntity
{
    /// <summary>The capped history of changes applied to this entity.</summary>
    System.Collections.Generic.IList<UpdateStamp> UpdateHistory { get; set; }
}

/// <summary>A single change-history entry.</summary>
public sealed class UpdateStamp
{
    /// <summary>The UTC time of the change.</summary>
    public DateTime At { get; set; }

    /// <summary>Who made the change.</summary>
    public string By { get; set; } = "system";

    /// <summary>The property names that changed.</summary>
    public System.Collections.Generic.List<string> Fields { get; set; } = new();
}
