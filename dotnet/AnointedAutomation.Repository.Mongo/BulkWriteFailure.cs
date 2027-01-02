// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using MongoDB.Driver;
using System;
using System.Collections.Generic;

namespace AnointedAutomation.Repository.Mongo
{

    /// <summary>One model that failed. <see cref="Index"/> is its position in the whole list passed to BulkWriteAsync
    /// (-1 for a write concern error, which belongs to a batch rather than one model).</summary>
    public sealed record BulkWriteFailure(int Index, int Code, string Message);
}
