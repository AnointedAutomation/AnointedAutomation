// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using AnointedAutomation.Enums;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Objects.Billing
{
    /// <summary>
    /// Represents a PCI-DSS compliant audit log entry for payment processor communications.
    /// Captures complete request/response data with sensitive information masked.
    /// Designed for 7-year retention as per PCI-DSS requirements.
    /// </summary>
    [System.Serializable]
    public class PaymentAuditLog
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaymentAuditLog"/> class.
        /// </summary>
        public PaymentAuditLog()
        {
            this.Id = System.Guid.NewGuid().ToString();
            this.CreatedAt = System.DateTime.UtcNow;
            this.CorrelationId = System.Guid.NewGuid().ToString();
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PaymentAuditLog"/> class with specified parameters.
        /// </summary>
        /// <param name="provider">The payment provider.</param>
        /// <param name="operation">The operation being performed.</param>
        /// <param name="transactionId">The transaction ID if applicable.</param>
        public PaymentAuditLog(PaymentProvider provider, PaymentOperation operation, string transactionId)
        {
            this.Id = System.Guid.NewGuid().ToString();
            this.Provider = provider;
            this.Operation = operation;
            this.TransactionId = transactionId;
            this.CreatedAt = System.DateTime.UtcNow;
            this.CorrelationId = System.Guid.NewGuid().ToString();
        }

        /// <summary>
        /// Gets or sets the correlation ID for tracking related operations.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [DataMember]
        public string CorrelationId
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the creation timestamp.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(24)]
        [Newtonsoft.Json.JsonProperty(Order = 24)]
        [DataMember]
        public System.DateTime CreatedAt
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the customer ID in the payment system.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(20)]
        [Newtonsoft.Json.JsonProperty(Order = 20)]
        [DataMember]
        public string? CustomerId
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the duration of the operation in milliseconds.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(18)]
        [Newtonsoft.Json.JsonProperty(Order = 18)]
        [DataMember]
        public long DurationMs
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the error code from the payment processor.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(17)]
        [Newtonsoft.Json.JsonProperty(Order = 17)]
        [DataMember]
        public string? ErrorCode
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the error message if the operation failed.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(16)]
        [Newtonsoft.Json.JsonProperty(Order = 16)]
        [DataMember]
        public string? ErrorMessage
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the unique identifier for this audit log entry.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [DataMember]
        public string Id
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the IP address of the request originator.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(21)]
        [Newtonsoft.Json.JsonProperty(Order = 21)]
        [DataMember]
        public string? IpAddress
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets a value indicating whether this is a live mode transaction.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(25)]
        [Newtonsoft.Json.JsonProperty(Order = 25)]
        [DataMember]
        public bool IsLiveMode
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets additional metadata as JSON string.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(23)]
        [Newtonsoft.Json.JsonProperty(Order = 23)]
        [DataMember]
        public string? Metadata
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the operation being performed.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        [DataMember]
        public PaymentOperation Operation
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the payment provider.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        [DataMember]
        public PaymentProvider Provider
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the raw, unmodified response from the payment processor.
        /// Stored for PCI-DSS compliance. Contains masked sensitive data.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        [Newtonsoft.Json.JsonProperty(Order = 14)]
        [DataMember]
        public string? RawResponse
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the request body (with sensitive data masked).
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [Newtonsoft.Json.JsonProperty(Order = 8)]
        [DataMember]
        public string? RequestBody
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the API endpoint called.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [Newtonsoft.Json.JsonProperty(Order = 6)]
        [DataMember]
        public string? RequestEndpoint
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the request headers (with sensitive values masked).
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [Newtonsoft.Json.JsonProperty(Order = 7)]
        [DataMember]
        public string? RequestHeaders
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the HTTP method used (GET, POST, PUT, DELETE, etc.).
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        [DataMember]
        public string? RequestMethod
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the timestamp when the request was sent.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [Newtonsoft.Json.JsonProperty(Order = 9)]
        [DataMember]
        public System.DateTime RequestTimestamp
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the response body (with sensitive data masked).
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        [Newtonsoft.Json.JsonProperty(Order = 12)]
        [DataMember]
        public string? ResponseBody
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the response headers.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [Newtonsoft.Json.JsonProperty(Order = 11)]
        [DataMember]
        public string? ResponseHeaders
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the HTTP status code received.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [Newtonsoft.Json.JsonProperty(Order = 10)]
        [DataMember]
        public int ResponseStatusCode
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the timestamp when the response was received.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        [Newtonsoft.Json.JsonProperty(Order = 13)]
        [DataMember]
        public System.DateTime ResponseTimestamp
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets a value indicating whether the operation was successful.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        [Newtonsoft.Json.JsonProperty(Order = 15)]
        [DataMember]
        public bool Success
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the transaction ID from the payment processor.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [DataMember]
        public string? TransactionId
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the user agent string.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(22)]
        [Newtonsoft.Json.JsonProperty(Order = 22)]
        [DataMember]
        public string? UserAgent
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the user ID who initiated the operation.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(19)]
        [Newtonsoft.Json.JsonProperty(Order = 19)]
        [DataMember]
        public string? UserId
        {
            get; set;
        }

        /// <summary>
        /// Calculates and sets the duration based on request and response timestamps.
        /// </summary>
        public void CalculateDuration()
        {
            if (ResponseTimestamp > RequestTimestamp)
            {
                this.DurationMs = (long)(ResponseTimestamp - RequestTimestamp).TotalMilliseconds;
            }
        }

        /// <summary>
        /// Masks sensitive data in the provided string.
        /// Masks card numbers, CVV, SSN, routing numbers, and account numbers.
        /// </summary>
        /// <param name="data">The data to mask.</param>
        /// <returns>The data with sensitive information masked.</returns>
        public static string MaskSensitiveData(string data)
        {
            if (string.IsNullOrEmpty(data))
            {
                return data;
            }

            System.TimeSpan timeout = System.TimeSpan.FromSeconds(2);
            try
            {
                string result = data;

                // Mask card numbers (13-19 digits, show first 4 and last 4)
                result = Regex.Replace(result, @"\b(\d{4})\d{5,11}(\d{4})\b", "$1********$2", RegexOptions.None, timeout);

                // Mask CVV/CVC (3-4 digits after "cvv", "cvc", "security_code")
                result = Regex.Replace(result, @"(cvv|cvc|security_code)([""':]\s*)(\d{3,4})", "$1$2***", RegexOptions.IgnoreCase, timeout);

                // Mask SSN (XXX-XX-XXXX format)
                result = Regex.Replace(result, @"\b(\d{3})-(\d{2})-(\d{4})\b", "***-**-$3", RegexOptions.None, timeout);

                // Mask routing numbers (9 digits after "routing")
                result = Regex.Replace(result, @"(routing[_\s]?number[""':]\s*)(\d{9})", "$1*********", RegexOptions.IgnoreCase, timeout);

                // Mask account numbers (show last 4)
                result = Regex.Replace(result, @"(account[_\s]?number[""':]\s*)(\d+)(\d{4})", "$1****$3", RegexOptions.IgnoreCase, timeout);

                // Mask API keys and tokens
                result = Regex.Replace(result, @"(api[_\s]?key|secret[_\s]?key|access[_\s]?token|bearer)[""':]\s*[""']?([a-zA-Z0-9_\-]{8})[a-zA-Z0-9_\-]+", "$1: $2********", RegexOptions.IgnoreCase, timeout);

                return result;
            }
            catch (RegexMatchTimeoutException)
            {
                // The exception retains the unredacted input. Log only a fixed message.
                LogMessage.Warning("Payment audit masking timed out. The entire payload was redacted.");
                return "[REDACTED]";
            }
        }

        /// <summary>
        /// Sets the request body with automatic sensitive data masking.
        /// </summary>
        /// <param name="body">The request body to set.</param>
        public void SetRequestBody(string body)
        {
            this.RequestBody = MaskSensitiveData(body);
        }

        /// <summary>
        /// Sets the response body with automatic sensitive data masking.
        /// </summary>
        /// <param name="body">The response body to set.</param>
        public void SetResponseBody(string body)
        {
            this.ResponseBody = MaskSensitiveData(body);
            this.RawResponse = MaskSensitiveData(body);
        }
    }
}
