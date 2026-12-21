// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify draft order invoice.</summary>
public class DraftOrderInvoice
{
    /// <summary>Gets or sets the to.</summary>
    [JsonProperty("to")]            
    public string? To { get; set; }

    /// <summary>Gets or sets the from.</summary>
    [JsonProperty("from")]    
    public string? From { get; set; }

    /// <summary>Gets or sets the bcc.</summary>
    [JsonProperty("bcc")]    
    public IEnumerable<string>? BCC { get; set; }

    /// <summary>Gets or sets the subject.</summary>
    [JsonProperty("subject")]    
    public string? Subject { get; set; }

    /// <summary>Gets or sets the custom message.</summary>
    [JsonProperty("custom_message")]    
    public string? CustomMessage { get; set; }
}