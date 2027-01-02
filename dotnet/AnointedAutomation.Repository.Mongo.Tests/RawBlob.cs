// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Probe types live OUTSIDE the AnointedAutomation namespace so registering conventions here never leaks into the
// other tests in this assembly.

using System;
using System.Collections.Generic;
using System.Reflection;
using AnointedAutomation.Repository.Mongo;
using AnointedAutomation.Repository.Mongo.Bson;
using AnointedAutomation.Repository.Mongo.Tests;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using Xunit;


namespace HybridCasingProbe.Models
{
    public class RawBlob
    {
        public int VendorCount { get; set; }
        public string? VendorField { get; set; }
    }
}
