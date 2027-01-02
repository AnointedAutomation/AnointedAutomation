// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>How a REST/JSON source page is paged.</summary>
    public enum RestJsonPagingKind
    {
        /// <summary>The paging kind was not specified.</summary>
        Unknown = 0,
        /// <summary>One request; no follow-up page.</summary>
        None = 1,
        /// <summary>Cursor token supplied by the caller and returned in the body.</summary>
        Cursor = 2,
        /// <summary>Absolute or relative next-link URL returned in the body.</summary>
        NextLink = 3,
        /// <summary>1-based or 0-based page number and page size query parameters.</summary>
        Page = 4,
        /// <summary>Offset and page size query parameters.</summary>
        Offset = 5
    }

    /// <summary>HTTP method used by an approved REST/JSON write operation.</summary>
    public enum RestJsonWriteMethod
    {
        /// <summary>The method was not specified.</summary>
        Unknown = 0,
        /// <summary>POST to create a record.</summary>
        Post = 1,
        /// <summary>PUT to replace a record by key.</summary>
        Put = 2,
        /// <summary>PATCH to update a record by key.</summary>
        Patch = 3
    }

    /// <summary>Paging configuration for a REST/JSON source.</summary>
    public sealed class RestJsonPagingSpec
    {
        /// <summary>Gets or sets the paging kind.</summary>
        public RestJsonPagingKind Kind { get; set; } = RestJsonPagingKind.Unknown;
        /// <summary>Gets or sets the page number query parameter (Page).</summary>
        public string? PageParameter { get; set; }
        /// <summary>Gets or sets the first page number (Page).</summary>
        public int? PageStart { get; set; }
        /// <summary>Gets or sets the page size query parameter (Page, Offset).</summary>
        public string? PageSizeParameter { get; set; }
        /// <summary>Gets or sets the page size (Page, Offset).</summary>
        public int? PageSize { get; set; }
        /// <summary>Gets or sets the cursor query parameter (Cursor).</summary>
        public string? CursorParameter { get; set; }
        /// <summary>Gets or sets the response path holding the next cursor (Cursor).</summary>
        public string? CursorPath { get; set; }
        /// <summary>Gets or sets the response path holding the next link (NextLink).</summary>
        public string? NextLinkPath { get; set; }
        /// <summary>Gets or sets the offset query parameter (Offset).</summary>
        public string? OffsetParameter { get; set; }
        /// <summary>Gets or sets the first offset (Offset).</summary>
        public int? OffsetStart { get; set; }
        /// <summary>Gets or sets the offset increment (Offset).</summary>
        public int? OffsetStep { get; set; }
    }

    /// <summary>Approved authentication header for a REST/JSON connector.</summary>
    public sealed class RestJsonAuthSpec
    {
        /// <summary>Gets or sets the opaque credential reference resolved at execution time.</summary>
        public CredentialRef? Credential { get; set; }
        /// <summary>Gets or sets the request header name (for example Authorization).</summary>
        public string? HeaderName { get; set; }
        /// <summary>Gets or sets an optional scheme prefix (for example Bearer); empty for raw values.</summary>
        public string Scheme { get; set; } = string.Empty;
    }

    /// <summary>Explicit approved write contract for a REST/JSON target.</summary>
    public sealed class RestJsonWriteSpec
    {
        /// <summary>Gets or sets the method for Insert mode, or null when Insert is not supported.</summary>
        public RestJsonWriteMethod? InsertMethod { get; set; }
        /// <summary>Gets or sets the method for Upsert mode, or null when Upsert is not supported.</summary>
        public RestJsonWriteMethod? UpsertMethod { get; set; }
        /// <summary>Gets or sets the approved write path template, relative to the base URL; may contain {id}.</summary>
        public string? WritePathTemplate { get; set; }
        /// <summary>Gets or sets the approved readback path template for one record; must contain {id}.</summary>
        public string? FindPathTemplate { get; set; }
        /// <summary>Gets or sets the approved field names allowed in a write body.</summary>
        public IReadOnlyList<string> AllowedFields { get; set; } = Array.Empty<string>();
        /// <summary>Gets or sets the idempotency header name; required when a method is POST.</summary>
        public string? IdempotencyHeader { get; set; }
    }

    /// <summary>Input values for creating a <see cref="RestJsonProfile"/>.</summary>
    public sealed class RestJsonProfileSpec
    {
        /// <summary>Gets or sets the profile contract version (must be 1.0).</summary>
        public string ProfileVersion { get; set; } = string.Empty;
        /// <summary>Gets or sets the connector name.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>Gets or sets the approved base URL; must be https and end with '/'.</summary>
        public string BaseUrl { get; set; } = string.Empty;
        /// <summary>Gets or sets the approved source path relative to the base URL.</summary>
        public string SourcePath { get; set; } = string.Empty;
        /// <summary>Gets or sets the dotted path of the stable record id inside a record.</summary>
        public string KeyFieldPath { get; set; } = string.Empty;
        /// <summary>Gets or sets the dotted path of the record array in the response; empty for the root.</summary>
        public string RecordPath { get; set; } = string.Empty;
        /// <summary>Gets or sets the declared record schema.</summary>
        public DataSchema? Schema { get; set; }
        /// <summary>Gets or sets static query parameters.</summary>
        public IReadOnlyDictionary<string, string>? Query { get; set; }
        /// <summary>Gets or sets the paging configuration.</summary>
        public RestJsonPagingSpec? Paging { get; set; }
        /// <summary>Gets or sets the authentication header configuration.</summary>
        public RestJsonAuthSpec? Auth { get; set; }
        /// <summary>Gets or sets the optional approved write contract; null means read-only.</summary>
        public RestJsonWriteSpec? Write { get; set; }
    }

    /// <summary>
    /// Versioned declarative profile for a generic REST/JSON business API source or target.
    /// It holds approved base URL and path templates, paging, query mappings and an opaque
    /// credential reference; it never holds a secret and never carries credential material in a URL.
    /// </summary>
    public sealed class RestJsonProfile
    {
        private const string PageSizeName = "PageSize";
        private const string PageSizeParameterName = "PageSizeParameter";
        /// <summary>The only supported profile contract version.</summary>
        public const string SupportedProfileVersion = "1.0";

        /// <summary>Creates a validated profile from a spec.</summary>
        /// <param name="spec">The profile spec.</param>
        public RestJsonProfile(RestJsonProfileSpec spec)
        {
            if (spec == null) { throw new ArgumentNullException(nameof(spec)); }
            if (!string.Equals(spec.ProfileVersion, SupportedProfileVersion, StringComparison.Ordinal))
            {
                throw new ArgumentException("Profile version must be '" + SupportedProfileVersion + "'.", nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(spec.Name)) { throw new ArgumentException("The profile name must not be empty.", nameof(spec)); }
            Uri baseUri = ValidateBaseUrl(spec.BaseUrl, "BaseUrl");
            ValidateRelativePath(spec.SourcePath, false, "sourcePath");
            ValidateDottedPath(spec.KeyFieldPath, false, "keyFieldPath");
            ValidateDottedPath(spec.RecordPath, true, "recordPath");
            if (spec.Schema == null) { throw new ArgumentNullException(nameof(spec), "Schema is required."); }
            if (spec.Paging == null) { throw new ArgumentNullException(nameof(spec), "Paging is required."); }
            if (spec.Auth == null) { throw new ArgumentNullException(nameof(spec), "Auth is required."); }
            if (spec.Query == null) { throw new ArgumentNullException(nameof(spec), "Query is required."); }

            RestJsonPagingSpec paging = ValidatePaging(spec.Paging);
            RestJsonAuthSpec auth = ValidateAuth(spec.Auth);
            Dictionary<string, string> query = CopyQuery(spec.Query);
            RestJsonWriteSpec? write = null;
            if (spec.Write != null)
            {
                write = ValidateWrite(spec.Write);
            }

            ProfileVersion = spec.ProfileVersion;
            Name = spec.Name;
            BaseUrl = baseUri;
            SourcePath = spec.SourcePath;
            KeyFieldPath = spec.KeyFieldPath;
            RecordPath = spec.RecordPath;
            Schema = spec.Schema;
            Paging = paging;
            Query = new ReadOnlyDictionary<string, string>(query);
            Auth = auth;
            Write = write;
        }

        /// <summary>Gets the approved base URL.</summary>
        public Uri BaseUrl { get; }
        /// <summary>Gets the opaque authentication configuration.</summary>
        public RestJsonAuthSpec Auth { get; }
        /// <summary>Gets the dotted path of the stable record id.</summary>
        public string KeyFieldPath { get; }
        /// <summary>Gets the connector name.</summary>
        public string Name { get; }
        /// <summary>Gets the paging configuration.</summary>
        public RestJsonPagingSpec Paging { get; }
        /// <summary>Gets the profile contract version.</summary>
        public string ProfileVersion { get; }
        /// <summary>Gets the static query parameters.</summary>
        public IReadOnlyDictionary<string, string> Query { get; }
        /// <summary>Gets the dotted path of the record array; empty for the root array.</summary>
        public string RecordPath { get; }
        /// <summary>Gets the declared schema.</summary>
        public DataSchema Schema { get; }
        /// <summary>Gets the approved source path relative to the base URL.</summary>
        public string SourcePath { get; }
        /// <summary>Gets the approved write contract, or null when the profile is read-only.</summary>
        public RestJsonWriteSpec? Write { get; }

        /// <summary>Gets whether this profile has a write contract.</summary>
        public bool CanWrite
        {
            get { return Write != null; }
        }

        /// <summary>Serializes the profile as canonical declarative JSON without secrets.</summary>
        /// <returns>The canonical JSON text.</returns>
        public string ToJson()
        {
            JsonObject root = new JsonObject();
            root["ProfileVersion"] = ProfileVersion;
            root["Name"] = Name;
            root["BaseUrl"] = BaseUrl.AbsoluteUri;
            root["SourcePath"] = SourcePath;
            root["KeyFieldPath"] = KeyFieldPath;
            root["RecordPath"] = RecordPath;

            JsonObject schema = new JsonObject();
            schema["Name"] = Schema.Name;
            JsonArray fields = new JsonArray();
            for (int i = 0; i < Schema.Fields.Count; i++)
            {
                FieldSchema field = Schema.Fields[i];
                JsonObject fieldObject = new JsonObject();
                fieldObject["Name"] = field.Name;
                fieldObject["Type"] = (int)field.Type;
                fieldObject["Required"] = field.Required;
                if (field.Scale.HasValue)
                {
                    fieldObject["Scale"] = field.Scale.Value;
                }

                fields.Add(fieldObject);
            }

            schema["Fields"] = fields;
            root["Schema"] = schema;

            JsonObject query = new JsonObject();
            List<string> keys = new List<string>(Query.Keys);
            keys.Sort(StringComparer.Ordinal);
            for (int i = 0; i < keys.Count; i++)
            {
                query[keys[i]] = Query[keys[i]];
            }

            root["Query"] = query;

            JsonObject paging = new JsonObject();
            paging["Kind"] = (int)Paging.Kind;
            WriteOptionalString(paging, "PageParameter", Paging.PageParameter);
            WriteOptionalInt(paging, "PageStart", Paging.PageStart);
            WriteOptionalString(paging, PageSizeParameterName, Paging.PageSizeParameter);
            WriteOptionalInt(paging, PageSizeName, Paging.PageSize);
            WriteOptionalString(paging, "CursorParameter", Paging.CursorParameter);
            WriteOptionalString(paging, "CursorPath", Paging.CursorPath);
            WriteOptionalString(paging, "NextLinkPath", Paging.NextLinkPath);
            WriteOptionalString(paging, "OffsetParameter", Paging.OffsetParameter);
            WriteOptionalInt(paging, "OffsetStart", Paging.OffsetStart);
            WriteOptionalInt(paging, "OffsetStep", Paging.OffsetStep);
            root["Paging"] = paging;

            JsonObject auth = new JsonObject();
            auth["ProviderId"] = Auth.Credential!.ProviderId;
            auth["Key"] = Auth.Credential.Key;
            auth["HeaderName"] = Auth.HeaderName;
            auth["Scheme"] = Auth.Scheme;
            root["Auth"] = auth;

            if (Write != null)
            {
                JsonObject write = new JsonObject();
                if (Write.InsertMethod.HasValue) { write["InsertMethod"] = (int)Write.InsertMethod.Value; }
                if (Write.UpsertMethod.HasValue) { write["UpsertMethod"] = (int)Write.UpsertMethod.Value; }
                write["WritePathTemplate"] = Write.WritePathTemplate;
                if (Write.FindPathTemplate != null) { write["FindPathTemplate"] = Write.FindPathTemplate; }
                JsonArray allowed = new JsonArray();
                for (int i = 0; i < Write.AllowedFields.Count; i++)
                {
                    allowed.Add(Write.AllowedFields[i]);
                }

                write["AllowedFields"] = allowed;
                if (Write.IdempotencyHeader != null) { write["IdempotencyHeader"] = Write.IdempotencyHeader; }
                root["Write"] = write;
            }

            return root.ToJsonString();
        }

        /// <summary>Reads a profile from canonical declarative JSON.</summary>
        /// <param name="json">The JSON text.</param>
        /// <returns>The validated profile.</returns>
        public static RestJsonProfile FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) { throw new ArgumentException("The profile JSON must not be empty.", nameof(json)); }
            JsonObject root;
            try
            {
                JsonNode? node = JsonNode.Parse(json);
                if (node is not JsonObject obj)
                {
                    throw new ArgumentException("The profile JSON must be an object.", nameof(json));
                }

                root = obj;
            }
            catch (JsonException ex)
            {
                LogMessage.Warning("REST/JSON profile JSON is not valid.", ex);
                throw new ArgumentException("The profile JSON is not valid.", nameof(json), ex);
            }

            RestJsonProfileSpec spec = new RestJsonProfileSpec();
            spec.ProfileVersion = ReadRequiredString(root, "ProfileVersion");
            spec.Name = ReadRequiredString(root, "Name");
            spec.BaseUrl = ReadRequiredString(root, "BaseUrl");
            spec.SourcePath = ReadRequiredString(root, "SourcePath");
            spec.KeyFieldPath = ReadRequiredString(root, "KeyFieldPath");
            string? recordPath = ReadOptionalString(root, "RecordPath");
            if (recordPath != null)
            {
                spec.RecordPath = recordPath;
            }
            spec.Schema = ReadSchema(root["Schema"]);
            spec.Query = ReadQuery(root["Query"]);
            spec.Paging = ReadPaging(root["Paging"]);
            spec.Auth = ReadAuth(root["Auth"]);
            JsonNode? writeNode = root["Write"];
            if (writeNode != null)
            {
                spec.Write = ReadWrite(writeNode);
            }

            return new RestJsonProfile(spec);
        }

        /// <summary>Computes a stable SHA-256 hash of the canonical profile for write approval and revalidation.</summary>
        /// <returns>The upper-case hex hash.</returns>
        public string ComputeHash()
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(ToJson())));
        }

        private static Uri ValidateBaseUrl(string baseUrl, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(baseUrl)) { throw new ArgumentException("The base URL must not be empty.", parameterName); }
            Uri uri;
            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out Uri? parsed))
            {
                throw new ArgumentException("The base URL must be an absolute https URL.", parameterName);
            }

            uri = parsed;
            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("The base URL must use https.", parameterName);
            }

            if (uri.UserInfo.Length > 0 || uri.Query.Length > 0 || uri.Fragment.Length > 0)
            {
                throw new ArgumentException("The base URL must not contain credentials, a query or a fragment.", parameterName);
            }

            if (!uri.AbsolutePath.EndsWith("/", StringComparison.Ordinal) || uri.AbsolutePath.Contains("..", StringComparison.Ordinal))
            {
                throw new ArgumentException("The base URL path must end with '/' and must not contain '..'.", parameterName);
            }

            return uri;
        }

        private static void ValidateRelativePath(string path, bool allowIdPlaceholder, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(path)) { throw new ArgumentException("The path must not be empty.", parameterName); }
            if (path.StartsWith("/", StringComparison.Ordinal) || path.EndsWith("/", StringComparison.Ordinal) || path.Contains("//", StringComparison.Ordinal))
            {
                throw new ArgumentException("The path must be relative without leading, trailing or repeated '/'.", parameterName);
            }

            string[] segments = path.Split('/');
            for (int i = 0; i < segments.Length; i++)
            {
                string segment = segments[i];
                if (string.Equals(segment, "{id}", StringComparison.Ordinal))
                {
                    if (!allowIdPlaceholder) { throw new ArgumentException("The {id} placeholder is not allowed here.", parameterName); }
                    continue;
                }

                if (!IsSafeSegment(segment))
                {
                    throw new ArgumentException("The path contains an illegal segment '" + segment + "'.", parameterName);
                }
            }
        }

        private static void ValidateDottedPath(string path, bool allowEmpty, string parameterName)
        {
            if (path.Length == 0)
            {
                if (allowEmpty) { return; }
                throw new ArgumentException("The path must not be empty.", parameterName);
            }

            string[] parts = path.Split('.');
            for (int i = 0; i < parts.Length; i++)
            {
                if (!IsSafeSegment(parts[i]))
                {
                    throw new ArgumentException("The path contains an illegal segment '" + parts[i] + "'.", parameterName);
                }
            }
        }

        private static bool IsSafeSegment(string segment)
        {
            if (segment.Length == 0) { return false; }
            for (int i = 0; i < segment.Length; i++)
            {
                char c = segment[i];
                bool allowed = char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '~';
                if (!allowed) { return false; }
            }

            return true;
        }

        private static RestJsonPagingSpec ValidatePaging(RestJsonPagingSpec source)
        {
            RestJsonPagingSpec copy = new RestJsonPagingSpec();
            copy.Kind = source.Kind;
            copy.PageParameter = source.PageParameter;
            copy.PageStart = source.PageStart;
            copy.PageSizeParameter = source.PageSizeParameter;
            copy.PageSize = source.PageSize;
            copy.CursorParameter = source.CursorParameter;
            copy.CursorPath = source.CursorPath;
            copy.NextLinkPath = source.NextLinkPath;
            copy.OffsetParameter = source.OffsetParameter;
            copy.OffsetStart = source.OffsetStart;
            copy.OffsetStep = source.OffsetStep;

            if (source.Kind == RestJsonPagingKind.Unknown)
            {
                throw new ArgumentException("The paging kind must be specified.", nameof(source));
            }

            if (source.Kind == RestJsonPagingKind.Page)
            {
                RequireText(source.PageParameter, "PageParameter");
                if (!source.PageStart.HasValue || source.PageStart.Value < 0) { throw new ArgumentOutOfRangeException(nameof(source), "PageStart must be 0 or greater."); }
                RequireText(source.PageSizeParameter, PageSizeParameterName);
                RequirePositive(source.PageSize, PageSizeName);
            }

            if (source.Kind == RestJsonPagingKind.Cursor)
            {
                RequireText(source.CursorParameter, "CursorParameter");
                ValidateDottedPathRequired(source.CursorPath, "CursorPath");
            }

            if (source.Kind == RestJsonPagingKind.NextLink)
            {
                ValidateDottedPathRequired(source.NextLinkPath, "NextLinkPath");
            }

            if (source.Kind == RestJsonPagingKind.Offset)
            {
                RequireText(source.OffsetParameter, "OffsetParameter");
                if (!source.OffsetStart.HasValue || source.OffsetStart.Value < 0) { throw new ArgumentOutOfRangeException(nameof(source), "OffsetStart must be 0 or greater."); }
                RequirePositive(source.OffsetStep, "OffsetStep");
                RequireText(source.PageSizeParameter, PageSizeParameterName);
                RequirePositive(source.PageSize, PageSizeName);
            }

            return copy;
        }

        private static RestJsonAuthSpec ValidateAuth(RestJsonAuthSpec source)
        {
            if (source.Credential == null) { throw new ArgumentNullException(nameof(source), "Auth.Credential is required."); }
            if (string.IsNullOrWhiteSpace(source.HeaderName) || !IsHeaderName(source.HeaderName))
            {
                throw new ArgumentException("The auth header name is not a valid HTTP header name.", nameof(source));
            }

            if (source.Scheme == null) { throw new ArgumentNullException(nameof(source), "Auth.Scheme is required."); }
            if (source.Scheme.Length > 0 && !IsTokenText(source.Scheme))
            {
                throw new ArgumentException("The auth scheme contains an illegal character.", nameof(source));
            }

            RestJsonAuthSpec copy = new RestJsonAuthSpec();
            copy.Credential = source.Credential;
            copy.HeaderName = source.HeaderName;
            copy.Scheme = source.Scheme;
            return copy;
        }

        private static RestJsonWriteSpec ValidateWrite(RestJsonWriteSpec source)
        {
            bool hasInsert = source.InsertMethod.HasValue;
            bool hasUpsert = source.UpsertMethod.HasValue;
            if (!hasInsert && !hasUpsert)
            {
                throw new ArgumentException("The write spec must declare an Insert or Upsert method.", nameof(source));
            }

            RestJsonWriteMethod insertMethod = RestJsonWriteMethod.Unknown;
            if (source.InsertMethod.HasValue) { insertMethod = source.InsertMethod.Value; }
            RestJsonWriteMethod upsertMethod = RestJsonWriteMethod.Unknown;
            if (source.UpsertMethod.HasValue) { upsertMethod = source.UpsertMethod.Value; }
            if (insertMethod == RestJsonWriteMethod.Unknown && hasInsert)
            {
                throw new ArgumentException("The Insert method must not be Unknown.", nameof(source));
            }

            if (upsertMethod == RestJsonWriteMethod.Unknown && hasUpsert)
            {
                throw new ArgumentException("The Upsert method must not be Unknown.", nameof(source));
            }

            if (string.IsNullOrWhiteSpace(source.WritePathTemplate)) { throw new ArgumentException("WritePathTemplate must not be empty.", nameof(source)); }
            string writePath = source.WritePathTemplate;
            ValidateRelativePath(writePath, true, "WritePathTemplate");
            bool writeHasId = writePath.Contains("{id}", StringComparison.Ordinal);
            ValidateWritePathMethod(hasInsert, insertMethod, writeHasId, "insert");
            ValidateWritePathMethod(hasUpsert, upsertMethod, writeHasId, "upsert");
            ValidateFindPath(source.FindPathTemplate);
            List<string> allowed = ValidateAllowedFields(source.AllowedFields);
            ValidateIdempotencyHeader(source.IdempotencyHeader, insertMethod, upsertMethod, nameof(source));

            RestJsonWriteSpec copy = new RestJsonWriteSpec();
            copy.InsertMethod = source.InsertMethod;
            copy.UpsertMethod = source.UpsertMethod;
            copy.WritePathTemplate = source.WritePathTemplate;
            copy.FindPathTemplate = source.FindPathTemplate;
            copy.AllowedFields = new ReadOnlyCollection<string>(allowed);
            copy.IdempotencyHeader = source.IdempotencyHeader;
            return copy;
        }

        private static void ValidateWritePathMethod(bool configured, RestJsonWriteMethod method, bool writeHasId, string label)
        {
            if (configured && method != RestJsonWriteMethod.Post && !writeHasId)
            {
                throw new ArgumentException("A PUT/PATCH " + label + " write path must contain {id}.");
            }
        }

        private static void ValidateFindPath(string? findPathTemplate)
        {
            if (findPathTemplate == null) { return; }
            ValidateRelativePath(findPathTemplate, true, "FindPathTemplate");
            if (!findPathTemplate.Contains("{id}", StringComparison.Ordinal))
            {
                throw new ArgumentException("FindPathTemplate must contain {id}.");
            }
        }

        private static List<string> ValidateAllowedFields(IReadOnlyList<string>? fields)
        {
            if (fields == null) { throw new ArgumentNullException(nameof(fields), "AllowedFields is required."); }
            if (fields.Count == 0) { throw new ArgumentException("AllowedFields must contain at least one approved field."); }
            List<string> allowed = new List<string>(fields.Count);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < fields.Count; i++)
            {
                string field = fields[i];
                if (string.IsNullOrWhiteSpace(field) || !seen.Add(field))
                {
                    throw new ArgumentException("AllowedFields contains an empty or duplicate field name.");
                }

                allowed.Add(field);
            }

            return allowed;
        }

        private static void ValidateIdempotencyHeader(string? header, RestJsonWriteMethod insertMethod, RestJsonWriteMethod upsertMethod, string parameterName)
        {
            if (header != null && (header.Length == 0 || !IsHeaderName(header)))
            {
                throw new ArgumentException("The idempotency header name is not a valid HTTP header name.", parameterName);
            }

            bool postConfigured = insertMethod == RestJsonWriteMethod.Post || upsertMethod == RestJsonWriteMethod.Post;
            if (postConfigured && string.IsNullOrEmpty(header))
            {
                throw new ArgumentException("POST writes require an explicit idempotency header.", parameterName);
            }
        }

        private static Dictionary<string, string> CopyQuery(IReadOnlyDictionary<string, string> source)
        {
            Dictionary<string, string> copy = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> entry in source)
            {
                if (string.IsNullOrWhiteSpace(entry.Key) || !IsTokenText(entry.Key))
                {
                    throw new ArgumentException("The query key '" + entry.Key + "' is not valid.", nameof(source));
                }

                if (entry.Value == null) { throw new ArgumentException("The query value for '" + entry.Key + "' must not be null.", nameof(source)); }
                if (ContainsControl(entry.Value))
                {
                    throw new ArgumentException("The query value for '" + entry.Key + "' contains a control character.", nameof(source));
                }

                copy.Add(entry.Key, entry.Value);
            }

            return copy;
        }

        private static void RequireText(string? value, string name)
        {
            if (string.IsNullOrWhiteSpace(value) || !IsTokenText(value))
            {
                throw new ArgumentException("Paging " + name + " must be a non-empty query parameter name.", nameof(value));
            }
        }

        private static void RequirePositive(int? value, string name)
        {
            if (!value.HasValue || value.Value < 1)
            {
                throw new ArgumentOutOfRangeException(name, "Paging " + name + " must be 1 or greater.");
            }
        }

        private static void ValidateDottedPathRequired(string? path, string name)
        {
            if (string.IsNullOrWhiteSpace(path)) { throw new ArgumentException("Paging " + name + " must not be empty.", nameof(path)); }
            ValidateDottedPath(path, false, name);
        }

        private static bool IsHeaderName(string name)
        {
            if (name.Length == 0) { return false; }
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                bool allowed = char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.';
                if (!allowed) { return false; }
            }

            return true;
        }

        private static bool IsTokenText(string value)
        {
            if (value.Length == 0) { return false; }
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                bool allowed = char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.' || c == '~';
                if (!allowed) { return false; }
            }

            return true;
        }

        private static bool ContainsControl(string value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                if (char.IsControl(value[i])) { return true; }
            }

            return false;
        }

        private static void WriteOptionalString(JsonObject obj, string name, string? value)
        {
            if (value != null) { obj[name] = value; }
        }

        private static void WriteOptionalInt(JsonObject obj, string name, int? value)
        {
            if (value.HasValue) { obj[name] = value.Value; }
        }

        private static string ReadRequiredString(JsonObject obj, string name)
        {
            JsonNode? node = obj[name];
            if (node is JsonValue value && value.TryGetValue<string>(out string? text) && text != null)
            {
                return text;
            }

            throw new ArgumentException("The profile field '" + name + "' is required.");
        }

        private static string? ReadOptionalString(JsonObject obj, string name)
        {
            JsonNode? node = obj[name];
            if (node == null) { return null; }
            if (node is JsonValue value && value.TryGetValue<string>(out string? text) && text != null)
            {
                return text;
            }

            throw new ArgumentException("The profile field '" + name + "' must be a string.");
        }

        private static int? ReadOptionalInt(JsonObject obj, string name)
        {
            JsonNode? node = obj[name];
            if (node == null) { return null; }
            if (node is JsonValue value && value.TryGetValue<int>(out int number))
            {
                return number;
            }

            throw new ArgumentException("The profile field '" + name + "' must be an integer.");
        }

        private static DataSchema ReadSchema(JsonNode? node)
        {
            if (node is not JsonObject obj) { throw new ArgumentException("The profile field 'Schema' is required."); }
            string name = ReadRequiredString(obj, "Name");
            JsonNode? fieldsNode = obj["Fields"];
            if (fieldsNode is not JsonArray fieldsArray) { throw new ArgumentException("The schema field 'Fields' is required."); }
            List<FieldSchema> fields = new List<FieldSchema>(fieldsArray.Count);
            for (int i = 0; i < fieldsArray.Count; i++)
            {
                if (fieldsArray[i] is not JsonObject fieldObj) { throw new ArgumentException("Every schema field must be an object."); }
                string fieldName = ReadRequiredString(fieldObj, "Name");
                int typeNumber = ReadRequiredInt(fieldObj, "Type");
                bool required = ReadRequiredBool(fieldObj, "Required");
                int? scale = ReadOptionalInt(fieldObj, "Scale");
                fields.Add(new FieldSchema(fieldName, (FieldType)typeNumber, required, scale));
            }

            return new DataSchema(name, fields);
        }

        private static int ReadRequiredInt(JsonObject obj, string name)
        {
            int? value = ReadOptionalInt(obj, name);
            if (value == null) { throw new ArgumentException("The field '" + name + "' is required."); }
            return value.Value;
        }

        private static bool ReadRequiredBool(JsonObject obj, string name)
        {
            JsonNode? node = obj[name];
            if (node is JsonValue value && value.TryGetValue<bool>(out bool result))
            {
                return result;
            }

            throw new ArgumentException("The field '" + name + "' is required.");
        }

        private static Dictionary<string, string> ReadQuery(JsonNode? node)
        {
            if (node is not JsonObject obj) { throw new ArgumentException("The profile field 'Query' is required."); }
            Dictionary<string, string> query = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, JsonNode?> entry in obj)
            {
                if (entry.Value is JsonValue value && value.TryGetValue<string>(out string? text) && text != null)
                {
                    query.Add(entry.Key, text);
                }
                else
                {
                    throw new ArgumentException("The query value for '" + entry.Key + "' must be a string.");
                }
            }

            return query;
        }

        private static RestJsonPagingSpec ReadPaging(JsonNode? node)
        {
            if (node is not JsonObject obj) { throw new ArgumentException("The profile field 'Paging' is required."); }
            RestJsonPagingSpec paging = new RestJsonPagingSpec();
            paging.Kind = (RestJsonPagingKind)ReadRequiredInt(obj, "Kind");
            paging.PageParameter = ReadOptionalString(obj, "PageParameter");
            paging.PageStart = ReadOptionalInt(obj, "PageStart");
            paging.PageSizeParameter = ReadOptionalString(obj, PageSizeParameterName);
            paging.PageSize = ReadOptionalInt(obj, PageSizeName);
            paging.CursorParameter = ReadOptionalString(obj, "CursorParameter");
            paging.CursorPath = ReadOptionalString(obj, "CursorPath");
            paging.NextLinkPath = ReadOptionalString(obj, "NextLinkPath");
            paging.OffsetParameter = ReadOptionalString(obj, "OffsetParameter");
            paging.OffsetStart = ReadOptionalInt(obj, "OffsetStart");
            paging.OffsetStep = ReadOptionalInt(obj, "OffsetStep");
            return paging;
        }

        private static RestJsonAuthSpec ReadAuth(JsonNode? node)
        {
            if (node is not JsonObject obj) { throw new ArgumentException("The profile field 'Auth' is required."); }
            RestJsonAuthSpec auth = new RestJsonAuthSpec();
            auth.Credential = new CredentialRef(ReadRequiredString(obj, "ProviderId"), ReadRequiredString(obj, "Key"));
            auth.HeaderName = ReadRequiredString(obj, "HeaderName");
            string? scheme = ReadOptionalString(obj, "Scheme");
            if (scheme != null)
            {
                auth.Scheme = scheme;
            }
            return auth;
        }

        private static RestJsonWriteSpec ReadWrite(JsonNode? node)
        {
            if (node is not JsonObject obj) { throw new ArgumentException("The profile field 'Write' must be an object."); }
            RestJsonWriteSpec write = new RestJsonWriteSpec();
            int? insert = ReadOptionalInt(obj, "InsertMethod");
            int? upsert = ReadOptionalInt(obj, "UpsertMethod");
            if (insert.HasValue) { write.InsertMethod = (RestJsonWriteMethod)insert.Value; }
            if (upsert.HasValue) { write.UpsertMethod = (RestJsonWriteMethod)upsert.Value; }
            write.WritePathTemplate = ReadRequiredString(obj, "WritePathTemplate");
            write.FindPathTemplate = ReadOptionalString(obj, "FindPathTemplate");
            JsonNode? allowedNode = obj["AllowedFields"];
            if (allowedNode is not JsonArray allowedArray) { throw new ArgumentException("The write field 'AllowedFields' is required."); }
            List<string> allowed = new List<string>(allowedArray.Count);
            for (int i = 0; i < allowedArray.Count; i++)
            {
                if (allowedArray[i] is JsonValue value && value.TryGetValue<string>(out string? field) && field != null)
                {
                    allowed.Add(field);
                }
                else
                {
                    throw new ArgumentException("Every allowed field must be a string.");
                }
            }

            write.AllowedFields = allowed;
            write.IdempotencyHeader = ReadOptionalString(obj, "IdempotencyHeader");
            return write;
        }
    }

    /// <summary>
    /// Approval pinned to the exact profile hash. A target adapter refuses writes when the profile
    /// has any change after approval (different endpoint, method, fields or paging/auth contract).
    /// </summary>
    public sealed class RestJsonWriteApproval
    {
        /// <summary>Creates an approval for a reviewed profile hash.</summary>
        /// <param name="profileHash">The approved profile hash from <see cref="RestJsonProfile.ComputeHash"/>.</param>
        /// <param name="approvedUtc">The UTC instant the approval was granted.</param>
        public RestJsonWriteApproval(string profileHash, DateTimeOffset approvedUtc)
        {
            if (string.IsNullOrWhiteSpace(profileHash)) { throw new ArgumentException("The profile hash must not be empty.", nameof(profileHash)); }
            ProfileHash = profileHash;
            ApprovedUtc = approvedUtc.ToUniversalTime();
        }

        /// <summary>Gets the UTC instant the approval was granted.</summary>
        public DateTimeOffset ApprovedUtc { get; }
        /// <summary>Gets the approved profile hash.</summary>
        public string ProfileHash { get; }

        /// <summary>Returns true only when the profile hash still matches this approval.</summary>
        /// <param name="profile">The profile to check.</param>
        /// <returns>True when the approval is current.</returns>
        public bool IsCurrentFor(RestJsonProfile profile)
        {
            if (profile == null) { throw new ArgumentNullException(nameof(profile)); }
            return string.Equals(ProfileHash, profile.ComputeHash(), StringComparison.Ordinal);
        }
    }
}
