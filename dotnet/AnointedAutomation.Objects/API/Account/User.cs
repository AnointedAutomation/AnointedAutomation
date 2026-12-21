// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2026-10-01
//Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace AnointedAutomation.Objects.Account
{
    /// <summary>
    /// Represents a user account with authentication and profile information.
    /// </summary>
    [System.Serializable]
    public class User
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="User"/> class.
        /// </summary>
        public User()
        { }

        /// <summary>
        /// Initializes a new instance of the <see cref="User"/> class with a subset of properties.
        /// Kept for source and binary compatibility; prefer the full constructor, which applies no defaults.
        /// This overload applies these defaults: a <c>default</c> <paramref name="banned"/> becomes 1900-01-01,
        /// and a <c>default</c> <paramref name="createdDate"/> or <paramref name="lastActiveDate"/> becomes
        /// <see cref="System.DateTime.UtcNow"/>. A null <paramref name="ipAddresses"/> or <paramref name="profile"/> is
        /// rejected. A null <paramref name="password"/> is assigned as passed (SSO-only accounts have none).
        /// </summary>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="ipAddresses"/> or <paramref name="profile"/> is null. No blank object is
        /// substituted.
        /// </exception>
        /// <param name="banned">Date when the ban is lifted.</param>
        /// <param name="createdDate">Date when the user account was created.</param>
        /// <param name="email">User's email address used for login.</param>
        /// <param name="emailConfirmed">Whether the email has been confirmed.</param>
        /// <param name="ipAddresses">List of IP addresses associated with this user.</param>
        /// <param name="lastActiveDate">Date of last user activity.</param>
        /// <param name="password">User's password; null for SSO-only accounts.</param>
        /// <param name="profile">User's profile information.</param>
        /// <param name="role">User's role in the system.</param>
        /// <param name="timeOnline">Total time user has spent online.</param>
        /// <param name="userId">Unique identifier for the user.</param>
        /// <param name="username">User's display name.</param>
        /// <param name="token">Authentication token.</param>
        /// <param name="tokenExpiration">Expiration date of the authentication token.</param>
        public User(
            System.DateTime banned,
            System.DateTime createdDate,
            string? email,
            bool emailConfirmed,
            List<IPInfo> ipAddresses,
            System.DateTime lastActiveDate,
            string? password,
            Profile profile,
            string? role,
            System.TimeSpan timeOnline,
            string? userId,
            string? username,
            string? token,
            System.DateTime tokenExpiration
        )
        {
            ArgumentNullException.ThrowIfNull(ipAddresses);
            ArgumentNullException.ThrowIfNull(profile);

            this.banned = banned != default ? banned : new System.DateTime(1900, 1, 1, 0, 0, 0, System.DateTimeKind.Unspecified);
            this.createdDate = createdDate != default ? createdDate : System.DateTime.UtcNow;
            this.Email = email;
            this.emailConfirmed = emailConfirmed;
            this.IPAddresses = ipAddresses;
            this.lastActiveDate = lastActiveDate != default ? lastActiveDate : System.DateTime.UtcNow;
            this.Password = password;
            this.Profile = profile;
            this.Role = role;
            this.timeOnline = timeOnline;
            this.UserId = userId;
            this.Username = username;
            this.Token = token;
            this.tokenExpiration = tokenExpiration;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="User"/> class setting EVERY settable property.
        /// Each value is assigned exactly as passed: no defaults, no clock reads, no null checks.
        /// Parameters follow the property declaration order, which is also the BSON element order.
        /// Kept for source and binary compatibility: it predates <see cref="PendingFriendRequests"/>, so it initialises
        /// that property to an empty list. Prefer the overload that also takes <c>pendingFriendRequests</c>.
        /// </summary>
        /// <param name="banned">Date when the ban is lifted (in the past when not banned).</param>
        /// <param name="bannedReason">Reason for the ban; null when not banned.</param>
        /// <param name="blockedUsers">User IDs this user has blocked.</param>
        /// <param name="createdDate">Date when the user account was created.</param>
        /// <param name="email">Login email; mirrors the primary <paramref name="emails"/> entry.</param>
        /// <param name="emails">Every email address on the account.</param>
        /// <param name="emailConfirmed">Whether the email has been confirmed.</param>
        /// <param name="friendId">Unique 6-character friend ID.</param>
        /// <param name="friends">Friend IDs this user has added.</param>
        /// <param name="ipAddresses">IP addresses associated with this user.</param>
        /// <param name="isBanned">Whether the user is currently banned.</param>
        /// <param name="lastActiveDate">Date of last user activity.</param>
        /// <param name="sso">Linked external identities; null when none are linked.</param>
        /// <param name="meta">Free-form metadata, usually JSON.</param>
        /// <param name="password">User's password; null for SSO-only accounts.</param>
        /// <param name="profile">User's profile information.</param>
        /// <param name="role">User's role in the system.</param>
        /// <param name="timeOnline">Total time user has spent online.</param>
        /// <param name="token">Authentication token.</param>
        /// <param name="tokenExpiration">Expiration date of the authentication token.</param>
        /// <param name="userId">Unique identifier for the user.</param>
        /// <param name="username">User's display name.</param>
        /// <param name="deletionDate">Date when the account is scheduled for deletion.</param>
        /// <param name="deletionConfirmationCode">6-digit deletion confirmation code.</param>
        /// <param name="deletionConfirmationExpiration">Expiration of the deletion confirmation code.</param>
        public User(
            System.DateTime banned,
            string? bannedReason,
            List<string>? blockedUsers,
            System.DateTime createdDate,
            string? email,
            List<UserEmail>? emails,
            bool emailConfirmed,
            string? friendId,
            List<string>? friends,
            List<IPInfo>? ipAddresses,
            bool isBanned,
            System.DateTime lastActiveDate,
            SSO? sso,
            string? meta,
            string? password,
            Profile? profile,
            string? role,
            System.TimeSpan timeOnline,
            string? token,
            System.DateTime tokenExpiration,
            string? userId,
            string? username,
            System.DateTime deletionDate,
            string? deletionConfirmationCode,
            System.DateTime deletionConfirmationExpiration
        )
        {
            this.banned = banned;
            this.BannedReason = bannedReason;
            this.BlockedUsers = blockedUsers;
            this.createdDate = createdDate;
            this.Email = email;
            this.Emails = emails;
            this.emailConfirmed = emailConfirmed;
            this.FriendId = friendId;
            this.Friends = friends;
            this.PendingFriendRequests = new List<string>();
            this.IPAddresses = ipAddresses;
            this.isBanned = isBanned;
            this.lastActiveDate = lastActiveDate;
            this.SSO = sso;
            this.Meta = meta;
            this.Password = password;
            this.Profile = profile;
            this.Role = role;
            this.timeOnline = timeOnline;
            this.Token = token;
            this.tokenExpiration = tokenExpiration;
            this.UserId = userId;
            this.Username = username;
            this.deletionDate = deletionDate;
            this.DeletionConfirmationCode = deletionConfirmationCode;
            this.deletionConfirmationExpiration = deletionConfirmationExpiration;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="User"/> class setting EVERY settable property.
        /// Each value is assigned exactly as passed: no defaults, no clock reads, no null checks.
        /// Parameters follow the property declaration order, which is also the BSON element order.
        /// This is the full constructor: it takes <paramref name="pendingFriendRequests"/> as well.
        /// </summary>
        /// <param name="banned">Date when the ban is lifted (in the past when not banned).</param>
        /// <param name="bannedReason">Reason for the ban; null when not banned.</param>
        /// <param name="blockedUsers">User IDs this user has blocked.</param>
        /// <param name="createdDate">Date when the user account was created.</param>
        /// <param name="email">Login email; mirrors the primary <paramref name="emails"/> entry.</param>
        /// <param name="emails">Every email address on the account.</param>
        /// <param name="emailConfirmed">Whether the email has been confirmed.</param>
        /// <param name="friendId">Unique 6-character friend ID.</param>
        /// <param name="friends">Friend IDs this user has added.</param>
        /// <param name="pendingFriendRequests">Friend IDs of users who sent this user a friend request that is not yet accepted or declined.</param>
        /// <param name="ipAddresses">IP addresses associated with this user.</param>
        /// <param name="isBanned">Whether the user is currently banned.</param>
        /// <param name="lastActiveDate">Date of last user activity.</param>
        /// <param name="sso">Linked external identities; null when none are linked.</param>
        /// <param name="meta">Free-form metadata, usually JSON.</param>
        /// <param name="password">User's password; null for SSO-only accounts.</param>
        /// <param name="profile">User's profile information.</param>
        /// <param name="role">User's role in the system.</param>
        /// <param name="timeOnline">Total time user has spent online.</param>
        /// <param name="token">Authentication token.</param>
        /// <param name="tokenExpiration">Expiration date of the authentication token.</param>
        /// <param name="userId">Unique identifier for the user.</param>
        /// <param name="username">User's display name.</param>
        /// <param name="deletionDate">Date when the account is scheduled for deletion.</param>
        /// <param name="deletionConfirmationCode">6-digit deletion confirmation code.</param>
        /// <param name="deletionConfirmationExpiration">Expiration of the deletion confirmation code.</param>
        public User(
            System.DateTime banned,
            string? bannedReason,
            List<string>? blockedUsers,
            System.DateTime createdDate,
            string? email,
            List<UserEmail>? emails,
            bool emailConfirmed,
            string? friendId,
            List<string>? friends,
            List<string>? pendingFriendRequests,
            List<IPInfo>? ipAddresses,
            bool isBanned,
            System.DateTime lastActiveDate,
            SSO? sso,
            string? meta,
            string? password,
            Profile? profile,
            string? role,
            System.TimeSpan timeOnline,
            string? token,
            System.DateTime tokenExpiration,
            string? userId,
            string? username,
            System.DateTime deletionDate,
            string? deletionConfirmationCode,
            System.DateTime deletionConfirmationExpiration
        )
        {
            this.banned = banned;
            this.BannedReason = bannedReason;
            this.BlockedUsers = blockedUsers;
            this.createdDate = createdDate;
            this.Email = email;
            this.Emails = emails;
            this.emailConfirmed = emailConfirmed;
            this.FriendId = friendId;
            this.Friends = friends;
            this.PendingFriendRequests = pendingFriendRequests;
            this.IPAddresses = ipAddresses;
            this.isBanned = isBanned;
            this.lastActiveDate = lastActiveDate;
            this.SSO = sso;
            this.Meta = meta;
            this.Password = password;
            this.Profile = profile;
            this.Role = role;
            this.timeOnline = timeOnline;
            this.Token = token;
            this.tokenExpiration = tokenExpiration;
            this.UserId = userId;
            this.Username = username;
            this.deletionDate = deletionDate;
            this.DeletionConfirmationCode = deletionConfirmationCode;
            this.deletionConfirmationExpiration = deletionConfirmationExpiration;
        }

        /// <summary>
        /// Datetime in which the ban is lifted (set this in the past if they're not banned)
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 0)]
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [DataMember]
        public System.DateTime banned { get; set; }

        /// <summary>
        /// Gets or sets the reason for the ban (null if not banned).
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 1)]
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [DataMember]
        public string? BannedReason { get; set; }

        /// <summary>
        /// Gets or sets the list of user IDs this user has blocked.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 2)]
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [DataMember]
        public List<string>? BlockedUsers { get; set; }

        /// <summary>
        /// Gets or sets the date when the user account was created.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 3)]
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        [DataMember]
        public System.DateTime createdDate { get; set; }

        /// <summary>
        /// Gets or sets the 6-digit deletion confirmation code sent to user's email.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 24)]
        [System.Text.Json.Serialization.JsonPropertyOrder(24)]
        [Newtonsoft.Json.JsonProperty(Order = 24)]
        [DataMember]
        public string? DeletionConfirmationCode { get; set; }

        /// <summary>
        /// Gets or sets the expiration time for the deletion confirmation code (valid for 30 minutes).
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 25)]
        [System.Text.Json.Serialization.JsonPropertyOrder(25)]
        [Newtonsoft.Json.JsonProperty(Order = 25)]
        [DataMember]
        public System.DateTime deletionConfirmationExpiration { get; set; }

        /// <summary>
        /// Gets or sets the date when the account is scheduled for deletion.
        /// Set to a far future date (e.g., 3005-12-31) if not scheduled.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 23)]
        [System.Text.Json.Serialization.JsonPropertyOrder(23)]
        [Newtonsoft.Json.JsonProperty(Order = 23)]
        [DataMember]
        public System.DateTime deletionDate { get; set; }

        /// <summary>
        /// email serves as their login name. Mirrors the <see cref="UserEmail.Address"/> of the
        /// <see cref="Emails"/> entry whose <see cref="UserEmail.IsPrimary"/> is true (kept for back-compat).
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 4)]
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        [DataMember]
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user's email has been confirmed.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 6)]
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [Newtonsoft.Json.JsonProperty(Order = 6)]
        [DataMember]
        public bool emailConfirmed { get; set; }

        /// <summary>
        /// Gets or sets every email address on the account. Exactly one entry is primary when the list is
        /// non-empty, and <see cref="Email"/> mirrors it. Null on documents written before this field existed;
        /// treat null as empty. Declared DIRECTLY after <see cref="Email"/> on purpose: the BSON class map
        /// writes elements in declaration order, so the stored document keeps Emails right under Email.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 5)]
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        [DataMember]
        public List<UserEmail>? Emails { get; set; }

        /// <summary>
        /// Gets or sets the unique 6-character friend ID for social features.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 7)]
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [Newtonsoft.Json.JsonProperty(Order = 7)]
        [DataMember]
        public string? FriendId { get; set; }

        /// <summary>
        /// Gets or sets the list of friend IDs this user has added.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 8)]
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [Newtonsoft.Json.JsonProperty(Order = 8)]
        [DataMember]
        public List<string>? Friends { get; set; }

        /// <summary>
        /// Gets or sets the list of IP addresses associated with this user's account.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 10)]
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [Newtonsoft.Json.JsonProperty(Order = 10)]
        [DataMember]
        public List<IPInfo>? IPAddresses { get; set; }

        /// <summary>
        /// Gets or sets whether the user is currently banned.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 11)]
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [Newtonsoft.Json.JsonProperty(Order = 11)]
        [DataMember]
        public bool isBanned { get; set; }

        /// <summary>
        /// Gets or sets the date of the user's last activity.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 12)]
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        [Newtonsoft.Json.JsonProperty(Order = 12)]
        [DataMember]
        public System.DateTime lastActiveDate { get; set; }

        /// <summary>
        /// This will most likely be a big json
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 14)]
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        [Newtonsoft.Json.JsonProperty(Order = 14)]
        [DataMember]
        public string? Meta { get; set; }

        /// <summary>
        /// Gets or sets the user's password.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 15)]
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        [Newtonsoft.Json.JsonProperty(Order = 15)]
        [DataMember]
        public string? Password { get; set; }

        /// <summary>
        /// Gets or sets the friend IDs of users who sent this user a friend request that is not yet accepted or declined.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 9)]
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [Newtonsoft.Json.JsonProperty(Order = 9)]
        [DataMember]
        public List<string>? PendingFriendRequests { get; set; }

        /// <summary>
        /// Gets or sets the user's profile information.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 16)]
        [System.Text.Json.Serialization.JsonPropertyOrder(16)]
        [Newtonsoft.Json.JsonProperty(Order = 16)]
        [DataMember]
        public Profile? Profile { get; set; }

        /// <summary>
        /// Gets or sets the user's role in the system.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 17)]
        [System.Text.Json.Serialization.JsonPropertyOrder(17)]
        [Newtonsoft.Json.JsonProperty(Order = 17)]
        [DataMember]
        public string? Role { get; set; }

        /// <summary>
        /// Gets or sets the user's unified external identities (Google, Microsoft, Apple, Facebook,
        /// Shopify), each holding that provider's OWN real object. Null for accounts with no linked
        /// external identity, and for documents written before this field existed (they deserialize with
        /// null). This is the canonical home for Google (the old top-level <c>Google</c> field is gone)
        /// and for the Shopify customer link (the <c>Meta</c> ShopifyCustomerId key remains only as a
        /// back-compat mirror).
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 13)]
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        [Newtonsoft.Json.JsonProperty(Order = 13)]
        [DataMember]
        public SSO? SSO { get; set; }

        /// <summary>
        /// Gets or sets the total time the user has spent online.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 18)]
        [System.Text.Json.Serialization.JsonPropertyOrder(18)]
        [Newtonsoft.Json.JsonProperty(Order = 18)]
        [DataMember]
        public System.TimeSpan timeOnline { get; set; }

        /// <summary>
        /// Gets or sets the user's authentication token.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 19)]
        [System.Text.Json.Serialization.JsonPropertyOrder(19)]
        [Newtonsoft.Json.JsonProperty(Order = 19)]
        [DataMember]
        public string? Token { get; set; }

        /// <summary>
        /// Gets or sets the expiration date of the authentication token.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 20)]
        [System.Text.Json.Serialization.JsonPropertyOrder(20)]
        [Newtonsoft.Json.JsonProperty(Order = 20)]
        [DataMember]
        public System.DateTime tokenExpiration { get; set; }

        /// <summary>
        /// unique userId generated when creating account
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 21)]
        [System.Text.Json.Serialization.JsonPropertyOrder(21)]
        [Newtonsoft.Json.JsonProperty(Order = 21)]
        [DataMember]
        public string? UserId { get; set; }

        /// <summary>
        /// Gets or sets the user's display name.
        /// </summary>
        [MongoDB.Bson.Serialization.Attributes.BsonElement(Order = 22)]
        [System.Text.Json.Serialization.JsonPropertyOrder(22)]
        [Newtonsoft.Json.JsonProperty(Order = 22)]
        [DataMember]
        public string? Username { get; set; }
    }
}
