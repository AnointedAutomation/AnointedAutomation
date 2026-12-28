// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

using System.Runtime.Serialization;

namespace AnointedAutomation.Objects.Billing
{
    /// <summary>
    /// Represents a status change entry in an audit trail.
    /// Used to track the history of status changes for purchases, subscriptions, etc.
    /// </summary>
    [System.Serializable]
    public class StatusHistoryEntry
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="StatusHistoryEntry"/> class.
        /// </summary>
        public StatusHistoryEntry()
        {
            this.Id = System.Guid.NewGuid().ToString();
            this.Timestamp = System.DateTime.UtcNow;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="StatusHistoryEntry"/> class with specified parameters.
        /// </summary>
        /// <param name="previousStatus">The previous status value.</param>
        /// <param name="newStatus">The new status value.</param>
        /// <param name="changedBy">The user or system that made the change.</param>
        /// <param name="reason">The reason for the status change.</param>
        public StatusHistoryEntry(string previousStatus, string newStatus, string changedBy, string reason)
        {
            this.Id = System.Guid.NewGuid().ToString();
            this.PreviousStatus = previousStatus;
            this.NewStatus = newStatus;
            this.ChangedBy = changedBy;
            this.Reason = reason;
            this.Timestamp = System.DateTime.UtcNow;
        }

        /// <summary>
        /// Gets or sets the identifier of who or what made the change.
        /// Can be a user ID, "system", "webhook", etc.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        [DataMember]
        public string? ChangedBy
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the unique identifier for this history entry.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [DataMember]
        public string Id
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the IP address from which the change was made.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [Newtonsoft.Json.JsonProperty(Order = 7)]
        [DataMember]
        public string? IpAddress
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets additional metadata about the change as JSON string.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [Newtonsoft.Json.JsonProperty(Order = 6)]
        [DataMember]
        public string? Metadata
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the new status after the change.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [DataMember]
        public string? NewStatus
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the previous status before the change.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [DataMember]
        public string? PreviousStatus
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the reason for the status change.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        [DataMember]
        public string? Reason
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the timestamp when the change occurred.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        [DataMember]
        public System.DateTime Timestamp
        {
            get; set;
        }
    }
}
