// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using MongoDB.Driver;
using Xunit;
using Moq;


namespace AnointedAutomation.Repository.Mongo.Tests
{
    /// <summary>
    /// Public test document class for MongoHelper async tests.
    /// Must be public for Moq to create proxies for generic collections.
    /// </summary>
    public class MongoTestDoc
    {
        public string? Name { get; set; }
        public string? _id { get; set; }
    }
}
