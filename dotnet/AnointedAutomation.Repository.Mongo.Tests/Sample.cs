// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// The Mongo conventions now delegate to NamingRules; these pin their observable output.

using AnointedAutomation.Repository.Mongo;
using MongoDB.Bson.Serialization;
using Xunit;


namespace ConventionProbe
{
    public class Sample
    {
        public int? Address1 { get; set; }
        public int IDNumber { get; set; }
        public string? LineItems { get; set; }
        public string? URLValue { get; set; }
    }
}
