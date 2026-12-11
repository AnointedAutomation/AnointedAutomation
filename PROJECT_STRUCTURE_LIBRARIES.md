[← Back to Dictionary](./PROJECT_STRUCTURE_DICTIONARY.md)

# PROJECT STRUCTURE LIBRARIES

## Solution Overview
The AnointedAutomation solution contains 11 core libraries targeting .NET 8.0/net10.0, each focusing on specific functionality areas. All libraries are designed as NuGet packages with MIT licensing. All code is fully documented with XML documentation.

## Library Details

### 1. AnointedAutomation.Enums v0.0.1

**Purpose & Functionality:**
- Shared enumeration types used across multiple AnointedAutomation libraries
- Provides standardized payment and transaction status values
- Defines common webhook event types for payment provider integration

**Key Enums:**
- `PaymentType` - Defines supported payment methods
  - None (0) - No payment type specified
  - PayPalToken (1) - PayPal payment token
  - MasterCard (2) - MasterCard credit card
  - Visa (3) - Visa credit card
  - ACH (4) - Automated Clearing House bank transfer

- `PaymentProvider` - Defines supported payment gateway providers
  - None (0), Stripe (1), PayPal (2), Braintree (3), Checkout (4), Square (5), Adyen (6), AuthorizeNet (7)

- `TransactionStatus` - Payment transaction status across providers
  - None, Pending, Processing, RequiresAction, RequiresPaymentMethod, RequiresConfirmation
  - RequiresCapture, Succeeded, Failed, Canceled, Refunded, PartiallyRefunded
  - Disputed, Expired, Authorized, Voided

- `WebhookEventType` - Common webhook event types across payment providers
  - Payment events: PaymentCreated, PaymentSucceeded, PaymentFailed, PaymentCanceled
  - Refund events: RefundCreated, RefundSucceeded, RefundFailed
  - Dispute events: DisputeCreated, DisputeUpdated, DisputeClosed
  - Customer events: CustomerCreated, CustomerUpdated, CustomerDeleted
  - Subscription events: SubscriptionCreated, SubscriptionUpdated, SubscriptionCanceled, SubscriptionTrialEnding
  - Invoice events: InvoiceCreated, InvoicePaid, InvoicePaymentFailed
  - Payment method events: PaymentMethodAttached, PaymentMethodDetached
  - Payout events: PayoutCreated, PayoutPaid, PayoutFailed

**Dependencies:**
- **Internal:** None (foundational library)
- **External:** .NET 8.0 framework only

**Public API Surface:**
- All enums are public and accessible via `AnointedAutomation.Enums` namespace

### 2. AnointedAutomation.Logging v0.0.8

**Purpose & Functionality:**
- Provides standardized logging framework for .NET applications
- Event-driven logging system with predefined message types
- Advanced async method name resolution for better debugging

**Key Classes:**
- `LogMessage` - Core logging object with automatic source tracking
  - Supports various message types (Error, Warning, Success, etc.)
  - Automatic method name resolution for async methods
  - Event-based logging system with LogAdded events
  - Customizable message source for application identification
  - Provides factory methods for each message type
  - Supports message ID tracking and timestamps
  - Complete XML documentation for all methods and properties

- `MessageType` enum - Defines log levels
  - Error (0) - Indicates an error condition that should be investigated
  - Warning (1) - Indicates a potential issue that may require attention
  - Success (2) - Indicates a successful operation or event
  - Informational (3) - Provides general information about system operation
  - Message (4) - A general message without specific severity level
  - Critical (5) - Indicates a severe error that requires immediate attention
  - Celebrate (6) - Indicates a significant achievement or milestone

- `LogMessageEventArgs` - Event arguments for log events
  - Contains the log message associated with the event
  - Used for event-based log handling

**Dependencies:**
- **Internal:** None (foundational library)
- **External:** .NET 8.0 framework only

**Public API Surface:**
- Static factory methods: `LogMessage.Error()`, `LogMessage.Warning()`, etc.
- Event system: `LogMessage.LogAdded` event
- Properties: `id`, `LocalOperationName`, `Message`, `MessageSource`, `messageType`, `timeStamp` (reference types PascalCase, value types camelCase; serialized names follow the members, so raw logs now carry `Message`, `MessageSource` and so on)
- Static property: `MessageSourceSetter` for application identification

### 3. AnointedAutomation.Memory v0.0.5

**Purpose & Functionality:**
- Memory management utilities for .NET applications
- Controlled garbage collection with OS memory return
- Performance optimization through manual GC triggers

**Key Classes:**
- `GarbageCollection` - Main class for memory management operations
  - Provides controlled garbage collection triggers
  - Attempts to return unused memory to the OS
  - Uses no-GC regions for optimal memory management
  - Includes finalizer and disposal pattern implementation
  - Full XML documentation for memory management operations

**Dependencies:**
- **Internal:** None
- **External:** .NET 8.0 framework only

**Public API Surface:**
- `PerformGarbageCollection(object state)` - Triggers GC and memory cleanup
- `ReturnUnusedMemoryToOS()` - Private method for OS memory return
- Uses .NET's no-GC region feature for optimization

### 4. AnointedAutomation.APIMiddlewares v0.0.16

**Purpose & Functionality:**
- ASP.NET Core middleware collection for API security and monitoring
- IP blacklisting, endpoint tracking, and API key validation
- Memory management integration for idle endpoints

**Key Classes:**
- `IPBlacklistMiddleware` - Blocks malicious IPs
  - Handles IP blocking and access control
  - Maintains blocked IP list
  - Provides event-based logging
  - Real-time IP validation and blocking
  - Complete XML documentation for security features

- `InvalidEndpointTrackerMiddleware` - Tracks failed endpoint attempts
  - Monitors invalid endpoint access
  - Records attempt patterns
  - Provides automated IP blocking
  - Logs security events
  - Fully documented security handling

- `EndpointAccessMiddleware` - Monitors endpoint usage and manages memory
  - Tracks endpoint access times
  - Manages idle endpoint cleanup
  - Integrates with garbage collection
  - Memory optimization for inactive endpoints
  - XML documentation for configuration and usage

- `APIKeyAttribute` - API key validation filter
  - Request validation through attribute
  - Environment-based configuration
  - Secure key validation
  - Complete documentation of security implications

- `BannedIP` - Data model for blocked IPs
  - Stores IP and ban information
  - Tracks ban reasons and timestamps
  - Supports ban management

- `IPBlacklist` - Static IP management class
  - Global IP block list
  - Ban/unban functionality
  - IP validation methods

- `APIUtility` - IP address extraction utilities
  - Request IP parsing
  - Support for forwarded headers
  - IP validation helpers

**Dependencies:**
- **Internal:**
  - AnointedAutomation.Logging (logging functionality)
  - AnointedAutomation.Memory (garbage collection)
- **External:**
  - Microsoft.AspNetCore (2.3.0)
  - Microsoft.AspNetCore.Mvc.Core (2.3.0)

**Public API Surface:**
- Middleware registration methods
- Static methods: `IPBlacklist.AddBannedIP()`, `IPBlacklist.IsIPBlocked()`
- Event system for logging and IP banning
- Environment variable configuration: `API_KEY`, `API_KEY_NAME`

### 5. AnointedAutomation.Repository.Mongo v0.0.11

**Purpose & Functionality:**
- MongoDB database operations wrapper
- Generic CRUD operations with strongly-typed interfaces
- Connection management and logging integration
- Base document classes for MongoDB entities

**Key Classes:**
- `MongoDocument` - Abstract base class for MongoDB documents
  - Provides `Id` property with proper `[BsonId]` and `[BsonRepresentation(BsonType.ObjectId)]` attributes
  - Includes `[BsonIgnoreExtraElements]` for forward compatibility
  - Inherit from this for any MongoDB-persisted entity

- `CreatedMongoDocument` / `TimestampedMongoDocument` / `HistoriedMongoDocument` - Timestamp hierarchy
  - `CreatedAt` (append-only), then `UpdatedAt` (mutable), then a capped `UpdateHistory` of `UpdateStamp`
  - Stamped by `CreatedMongoRepository<TDoc>` / `TimestampedMongoRepository<TDoc>` / `HistoriedMongoRepository<TDoc>`

- `IMongoHelper` - Interface defining MongoDB operations
  - Defines standard CRUD operations
  - Connection management methods
  - Database interaction patterns
  - Complete XML documentation for interface contract

- `MongoHelper` - Implementation of MongoDB operations
  - Implements CRUD operations
  - Handles database connections
  - Provides logging integration
  - Manages MongoDB collections
  - Supports async operations
  - Includes connection string building
  - Document ID extraction utilities
  - Full documentation of all database operations

- `MongoHelperFactory` - Factory for creating configured instances
  - Creates pre-configured MongoHelper instances
  - Manages database connections
  - Handles configuration
  - XML documentation for factory pattern usage

**Dependencies:**
- **Internal:**
  - AnointedAutomation.Logging (for operation logging)
- **External:**
  - MongoDB.Bson (3.4.0)
  - MongoDB.Driver (3.4.0)
  - MongoDB.Driver.Core (2.30.0)
  - MongoDB.Driver.GridFS (2.30.0)
  - MongoDB.Libmongocrypt (1.12.0)

**Public API Surface:**
- Base classes: `MongoDocument`, `CreatedMongoDocument`, `TimestampedMongoDocument`, `HistoriedMongoDocument`
- CRUD operations: `CreateDocumentAsync<T>()`, `GetAllDocumentsAsync<T>()`, `UpdateDocumentAsync<T>()`, `DeleteDocumentAsync<T>()`
- Connection management: `CreateMongoDbInstance()`, `TestConnection()`
- Utility methods: `ConnectionStringBuilder()`, `GetIdFromObj<T>()`
- Event system: `LogAdded`, `LogCleared` events

### 6. AnointedAutomation.Objects v2.0.0

**Purpose & Functionality:**
- Core data models for general application development
- Account management and billing system models
- MongoDB and JSON serialization support

**Breaking Change (2.0.0):** The Concepts namespace (Love, Agape, SacrificialLove, SelfSeekingLove,
the behavior tree machinery, and the Reality subtree) was migrated out of this library into the new
AnointedAutomation.Concepts package. Consumers referencing `AnointedAutomation.Objects.Concepts` must
now reference AnointedAutomation.Concepts and use the `AnointedAutomation.Concepts` namespace instead.

**Key Components:**

**Account Namespace:**
- `User` - User account with authentication and profile data
  - Authentication and authorization data
  - Profile information
  - Token management
  - IP tracking
  - Account status and activity tracking
  - Complete XML documentation for security considerations

- `Profile` - User profile information
  - Personal information
  - Account settings
  - Contact details
  - Full property documentation

- `Credentials` - Authentication credentials
  - Login information
  - Token storage
  - OAuth integration
  - Security documentation

- `IPInfo` - IP address and location tracking
  - IP address storage
  - Login history
  - Access tracking
  - Activity monitoring

**Billing Namespace:**
- `Product`, `Purchase`, `Sale` - Product and transaction models
- `Subscription` - Recurring billing
- `Bill` - Invoice generation
- `CreditCard`, `PaymentCredentials` - Payment processing (PaymentType moved to AnointedAutomation.Enums)
- `Address`, `Contact` - Contact information
- `Inventory` - Inventory tracking
- `PaymentIntent` - Standardized payment intent model for Stripe, PayPal, Braintree, Checkout.com
- `PaymentCustomer` - Customer profile stored with payment providers
- `PaymentMethodToken` - Tokenized payment method storage
- `Refund` - Standardized refund object across payment providers
- `Dispute` - Chargeback/dispute handling with DisputeStatus enum
- `WebhookEvent` - Webhook event handling for payment provider notifications
All billing models include complete XML documentation

**Core Classes:**
- `ResponseData` - Generic response wrapper
- `JObjectSerializer` - Custom BSON/JSON serialization

**Dependencies:**
- **Internal:**
  - AnointedAutomation.Enums (PaymentType, TransactionStatus, PaymentProvider, WebhookEventType enums)
- **External:**
  - Newtonsoft.Json (13.0.4)

### 7. AnointedAutomation.Objects.API v0.0.14

**Purpose & Functionality:**
- API-specific data models extending AnointedAutomation.Objects
- ASP.NET Core integration for web APIs
- File upload handling and API response standardization

**Key Classes:**
- All classes from AnointedAutomation.Objects (same structure, different namespace)
- `CustomFormFile` - IFormFile implementation for multipart uploads
  - Complete XML documentation for file handling
- API-specific `ResponseData` class
  - Full documentation of response structure

**Dependencies:**
- **Internal:** None (contains duplicate models from AnointedAutomation.Objects)
- **External:**
  - MongoDB.Driver (3.4.0)
  - MongoDB.Driver.Core (2.30.0)
  - MongoDB.Bson (3.4.0)
  - MongoDB.Driver.GridFS (2.30.0)
  - MongoDB.Libmongocrypt (1.12.0)
  - Microsoft.AspNetCore.Mvc.NewtonsoftJson (8.0.17)
  - Newtonsoft.Json (13.0.3)

### 8. AnointedAutomation.Objects.Mongo v0.0.1

**Purpose & Functionality:**
- MongoDB-specific data models with BSON serialization attributes
- Extends base AnointedAutomation.Objects classes with MongoDB support
- Clean separation of MongoDB dependencies from base models

**Key Classes:**

**Account Namespace:**
- `MongoUser` - MongoDB-specific user extending base `User`
  - Adds `[BsonId]` attribute to UserId property
  - Adds `[BsonIgnoreExtraElements]` for flexible schema evolution
  - Full constructor matching base User class
  - Complete XML documentation

- `MongoProfile` - MongoDB-specific profile extending base `Profile`
  - Adds `[BsonIgnoreExtraElements]` attribute
  - Custom BSON serialization for JObject properties
  - Full constructor matching base Profile class

**Utilities:**
- `JObjectSerializer` - Custom serializer for JObject to BSON conversion
  - Enables seamless storage of Newtonsoft.Json JObjects in MongoDB
  - Handles null values correctly
  - Bidirectional serialization/deserialization
  - Complete XML documentation

**Dependencies:**
- **Internal:**
  - AnointedAutomation.Objects (base data models)
- **External:**
  - MongoDB.Bson (3.6.0)
  - Newtonsoft.Json (13.0.4)

**Public API Surface:**
- MongoDB-ready classes: `MongoUser`, `MongoProfile`
- Serialization: `JObjectSerializer` for JObject to BSON conversion
- All classes inherit from base Objects and can be cast to base types

### 9. AnointedAutomation.Concepts v1.0.0

**Purpose & Functionality:**
- Concept modeling classes migrated out of AnointedAutomation.Objects (Love, Agape, SacrificialLove,
  SelfSeekingLove, the behavior tree machinery, Situation/Circumstances, and the Reality subtree)
- A new epistemics engine (Epistemics/) that checks consistency of theological claims against
  foundational claims over a shared proposition vocabulary
- 1.1.0: Trinity (one essence, three distinct Persons, undivided works), Presence (Holy Spirit),
  the triadic coherence rule (ground x Word x Spirit), the love triad (Lover x Beloved x Bond) with a
  binary commitment gate and condilectio, and Creed.ToJson()/Creed.ToPrompt() (AI constitution)
- 2.4.0: free-text asks (`Reasoning/Language/FreeText`): `FreeTextQuestion` (text 1-2000 chars, `AskMode` BibleAnswer,
  BibleStudy, DreamAnalysis), `FreeTextPromptComposer` (one prompt, own `ReplySchema`: answer, verdict, confidence,
  scripture, originalLanguageWords; Hebrew/Aramaic/Greek reasoning, NASB English), strict `FreeTextAnswerParser`,
  `FreeTextReasoner` (one call), and the `IStructuredLanguageModel` port (reply schema per call)
- See PROJECT_STRUCTURE_CODE.md sections 4a for full class-level detail and the design spec at
  `docs/design/specs/2026-07-02-theology-engine-design.md`

**Key Namespaces:**
- `AnointedAutomation.Concepts` - Love/Agape/Reality concept model
- `AnointedAutomation.Concepts.Epistemics` - Proposition, Testability, LawDomain, EpistemicStatus,
  FoundationalClaim, TheologicalClaim, Verdict, DerivationStep, Examination, Tension, EpistemicLedger

**Dependencies:**
- **Internal:** None (foundational for Concepts/Mathematics)
- **External:** .NET 10.0 (net10.0) framework only

### 9a. AnointedAutomation.Concepts.Anthropic v1.1.0

**Purpose & Functionality:**
- Optional adapter (dual engine PR 5 of 5): `AnthropicLanguageModel` implements the core `ILanguageModel` port with
  Claude through the official Anthropic .NET SDK (NuGet `Anthropic` 13.8.0)
- One Messages API call per question with structured outputs (schema from `PromptComposer.ReplySchema`, minus the
  numeric/length bounds structured outputs reject; the core parser still enforces them)
- 1.1.0: also implements `IStructuredLanguageModel`: `Complete(prompt, replySchema, ct)` sends a caller schema (cached per
  schema), used by `FreeTextReasoner`
- `AnthropicLanguageModelOptions`: ApiKey, Model, MaxTokens, TimeoutSeconds, MaxAttempts (1-10),
  RetryBaseDelayMilliseconds, all required, no defaults; the key is never logged
- Errors: 429/408/5xx/overload/network/timeout retried with bounded exponential backoff, then
  `AnthropicTransientException`; 401/403 and invalid config raise `AnthropicConfigurationException`
- DI: `services.AddAnthropicLanguageModel(IConfigurationSection)` (named HttpClient `HttpClientName`, resolved as `ILanguageModel`); Retry-After honored on every retried response (429, 408, overloaded, 5xx)
- Usage: HybridReasoner = CanonReasoner + LanguageReasoner(AnthropicLanguageModel) + InterpretationLedger; only the
  owner promotes (IPromotionPolicy). Caching stays in the ledger.

**Dependencies:**
- **Internal:** AnointedAutomation.Concepts (the core never references this package; ArchitectureTests check it)
- **External:** Anthropic, Microsoft.Extensions.Configuration.Binder, Microsoft.Extensions.Http
- **Logging:** only through AnointedAutomation.Logging (`LogMessage`), never Microsoft.Extensions.Logging (2.0.0)

### 9b. AnointedAutomation.Concepts.OpenAI v1.0.0

**Purpose & Functionality:**
- Optional adapter: `OpenAILanguageModel` implements the core `ILanguageModel` port with OpenAI through the official
  OpenAI .NET SDK (NuGet `OpenAI` 2.15.0), a sibling of AnointedAutomation.Concepts.Anthropic
- One Chat Completions call per question with structured outputs (schema from `PromptComposer.ReplySchema`, minus the
  numeric/length bounds structured outputs reject; the core parser still enforces them)
- Also implements `IStructuredLanguageModel`: `Complete(prompt, replySchema, ct)` sends a caller schema (converted
  once and cached per schema), used by `FreeTextReasoner`
- `OpenAILanguageModelOptions`: ApiKey, Model, MaxTokens, TimeoutSeconds, MaxAttempts (1-10),
  RetryBaseDelayMilliseconds, all required, no defaults; the key is never logged
- Errors: 429/408/5xx/network/timeout retried with bounded exponential backoff, then
  `OpenAITransientException`; 401/403 and invalid config raise `OpenAIConfigurationException`
- DI: `services.AddOpenAILanguageModel(IConfigurationSection)` (named HttpClient `HttpClientName`, resolved as `ILanguageModel`); Retry-After honored on every retried response
- Usage: HybridReasoner = CanonReasoner + LanguageReasoner(OpenAILanguageModel) + InterpretationLedger; only the
  owner promotes (IPromotionPolicy). Caching stays in the ledger.

**Dependencies:**
- **Internal:** AnointedAutomation.Concepts (the core never references this package; ArchitectureTests check it)
- **External:** OpenAI, Microsoft.Extensions.Configuration.Binder, Microsoft.Extensions.Http
- **Logging:** only through AnointedAutomation.Logging (`LogMessage`)

### 9c. AnointedAutomation.Concepts.Gemini v1.0.0

**Purpose & Functionality:**
- Optional adapter: `GeminiLanguageModel` implements the core `ILanguageModel` port with Gemini through the official
  Google Gen AI .NET SDK (NuGet `Google.GenAI` 2.4.0), a sibling of AnointedAutomation.Concepts.Anthropic
- One GenerateContent call per question with structured outputs (schema from `PromptComposer.ReplySchema`, minus the
  numeric/length bounds structured outputs reject; the core parser still enforces them)
- Also implements `IStructuredLanguageModel`: `Complete(prompt, replySchema, ct)` sends a caller schema (converted
  once and cached per schema), used by `FreeTextReasoner`
- `GeminiLanguageModelOptions`: ApiKey, Model, MaxTokens, TimeoutSeconds, MaxAttempts (1-10),
  RetryBaseDelayMilliseconds, all required, no defaults; the key is never logged
- Errors: 429/408/5xx/network/timeout retried with bounded exponential backoff, then
  `GeminiTransientException`; 401/403 and invalid config raise `GeminiConfigurationException`
- DI: `services.AddGeminiLanguageModel(IConfigurationSection)` (named HttpClient `HttpClientName`, resolved as `ILanguageModel`); Retry-After honored on every retried response
- Usage: HybridReasoner = CanonReasoner + LanguageReasoner(GeminiLanguageModel) + InterpretationLedger; only the
  owner promotes (IPromotionPolicy). Caching stays in the ledger.

**Dependencies:**
- **Internal:** AnointedAutomation.Concepts (the core never references this package; ArchitectureTests check it)
- **External:** Google.GenAI, Microsoft.Extensions.Configuration.Binder, Microsoft.Extensions.Http
- **Logging:** only through AnointedAutomation.Logging (`LogMessage`)

### 10. AnointedAutomation.Mathematics v1.0.0

**Purpose & Functionality:**
- Curated catalogs of foundational and theological claims drawn from mathematics and physics, for use
  with the AnointedAutomation.Concepts.Epistemics engine
- `UniversalPropositions` - shared proposition vocabulary
- `UniversalLaws` - Law status claims (NonContradiction, Identity, ExcludedMiddle, Causality,
  ConservationOfEnergy, EntropyIncrease)
- `PhysicalTheories` - Theory status claims (MassEnergyEquivalence, InvariantLightSpeed)
- `Conjectures` - Conjecture status claims at zero weight (Collatz, Goldbach, RiemannHypothesis)

**Dependencies:**
- **Internal:**
  - AnointedAutomation.Concepts (Epistemics engine types)
- **External:** .NET 10.0 (net10.0) framework only

### 11. AnointedAutomation.Optimization v1.0.0

**Purpose & Functionality:**
- Reusable optimization/utility helpers ported from the legacy roku674/Optimization repo, modernized
  to net10.0 with nullable reference types
- `Utility` - DataTable/DataReader to list mapping, CSV writers/readers, base64 encode/decode, random
  string generation, chunking (`ToChunks`), jagged-array conversion, substring helpers, recursive delete
- `ChunkDataReader` - in-memory `IDataReader` over a list of rows
- `JsonFlattener` - flattens nested JSON to an underscore-keyed dictionary (dependency-free System.Text.Json)
- `Roman` - integer to/from Roman numerals with overline groups for large numbers
- `FileManagement` / `FileComparator` - idempotent file/directory helpers and byte-for-byte compare
- `BsonMap` - null-safe strict/coercing accessors over MongoDB `BsonDocument` / `BsonValue`; the one implementation of the 18 shared accessors, also used by Repository.Mongo 6.0.0
- The `JsonElement` accessors are not here: use `AnointedAutomation.Serialization.Json.JsonElementExtensions`

**Dependencies:**
- **Internal:** AnointedAutomation.Logging, AnointedAutomation.Serialization (JsonElement accessors)
- **External:** MongoDB.Bson (used only by the `BsonMap` accessors); otherwise net10.0 framework only

### 12. AnointedAutomation.Serialization v1.0.0
- **Dependencies**: Newtonsoft.Json 13.0.4 (System.Text.Json in-box). No MongoDB, no Objects.
- `Naming/NamingRules.cs`: ToCamel (first char), ToCamelJson (STJ acronym-aware), ToPascal, ToSnake, IsCamelMember, ToHybrid, IsPureCasingVariant. Single source for the JSON and Mongo casing conventions.
- `SystemTextJson/`: JsonCasingConvention, UtcDateTimeJsonConverter (moved from Objects.API), JsonPresets (read-only option sets), AnointedJson.ConfigureApi.
- `Newtonsoft/`: TolerantEnumConverter, StringOrBoolConverter, DateFormatConverter, NullOnErrorConverter.
- `Json/`: JsonElementExtensions (lenient never-throwing readers), ResponseJson.
- Consumers: Shopify, Objects, Objects.API, Repository.Mongo. Repository.Mongo 1.3.0 adds namespace `AnointedAutomation.Repository.Mongo.Bson` (BsonValueExtensions, HybridCasing, BsonToleranceRegistrar, LenientStringSerializer); Repository.Mongo 6.0.0 moves the 18 shared accessors out of `BsonValueExtensions` into `Optimization.BsonMap` and keeps only Mongo-specific readers; Shopify adds ShopifyGid and ShopifyMoney.

### 13. AnointedAutomation.SSO.UI v1.0.0 (`dotnet/AnointedAutomation.SSO.UI/`)
Razor class library on top of AnointedAutomation.SSO. `AnointedSignInTagHelper` / `AnointedSignOutTagHelper`
(`<anointed-sign-in start-url>`, `<anointed-sign-out action>`), Blazor `AnointedSignInButton` /
`AnointedSignOutButton`, and `MapAnointedAutomationAuth(prefix)` (`AnointedAuthEndpoints`): `GET start`,
`POST sign-out` (antiforgery form or `X-Anointed-CSRF` header), `GET user` (`AnointedUserInfo`, no tokens).
Sign-out clears the cookie scheme and, when the challenge scheme is OpenID Connect and discovery has
`end_session_endpoint`, signs out that scheme too (RP-initiated logout; scripts get `{"redirect": url}`).
`AnointedAuthEndpointOptions.SignOutOfProvider` (default true) turns that off. Tests: xunit + bUnit.

### 14. AnointedAutomation.SSO.Owin v1.0.0 (`dotnet/AnointedAutomation.SSO.Owin/`)
net472 kit for classic ASP.NET on OWIN/Katana: `AnointedAutomationAppBuilderExtensions` (OIDC preset, code + PKCE
S256, verified email only), `AnointedBackchannelLogoutMiddleware` with `AnointedLogoutTokenValidator` and replay
store, `AnointedSessionStatusClient`, `AnointedSignInButton` HTML helper. Tests: net10.0 on all OSes, plus net48
on Windows (`test-owin-windows` CI job).

### 15. AnointedAutomation.Templates v1.0.0 (`dotnet/templates/AnointedAutomation.Templates/`)
`dotnet new` template pack: `anointed-razor`, `anointed-blazor`. `content/*/*.csproj` reference SSO and SSO.UI with
`Version="*"` and are never pinned.

### 16. AnointedAutomation.Voice v0.1.0 (`dotnet/AnointedAutomation.Voice/`)
- Open source voice relay (issue #534): token rooms, server-driven allowed sets, Opus forwarding, no recording.
  TLS over TCP because some hosts do not allow inbound UDP. Depends on AnointedAutomation.Logging.
- Wire: `[type 1][length 2 BE][payload]` (`VoiceFrameType`, `VoiceProtocol`). First frame within 5 s: `Hello` (token) or
  `ControlHello` (shared secret). Audio `[seq 4][Opus 1..1275]`; the server stamps the sender id from the token.
- `VoiceTokenIssuer` / `VoiceTokenValidator`: HMAC-SHA256 token `base64url(user|room|iat|exp).base64url(sig)`, max 5 min.
- `VoiceRoom`: members, allowed sets with a speaker-to-audience reverse index, mutes. Forward only to allowed listeners.
- `VoiceRegistry`: rooms, admit/replace, control commands (`SetAllowed`, `ChangeAllowed`, `Mute`, `Unmute`, `Kick`,
  `Invalidate`, `CloseRoom`), invalidation times that reject older tokens. Host-pushed allowed sets and mutes survive disconnects (dropped only by Kick, Invalidate, CloseRoom or eviction). Per-user state expires 330 s after the later of the last push and last disconnect while not connected; a room with no members and no state is evicted (`SweepEmptyRooms` every 30 s, on leave, or at the room cap).
- `BoundedFrameQueue` (drop oldest), `TokenBucket` (frame and byte rates), `VoiceMetrics` (counters only).
- `VoiceServer` (listener, pre-auth, per-address and total caps), internal `VoiceClientConnection` (read loop with limits,
  coalescing write loop with write timeout). Clients: `VoiceClient`, `VoiceControlClient` (`VoiceControlCodec` binary).
- Rooms are opaque ids from the host API (a party, guild, proximity or room slug id all fit). Mutes, age gate and
  kicks are decided by the host API and pushed over the control channel; nothing is trusted from the client.
- `AnointedAutomation.Voice.LoadClient` (not packed): spike gate runner, prints a JSON report.

### 17. AnointedAutomation.Deliverability v1.0.0 (`dotnet/AnointedAutomation.Deliverability/`)
Email and SMS deliverability preflight with no runtime dependencies (epic #835).
`DeliverabilityAudit.AuditAsync(domain, options, resolver)` runs every check over one `IDnsResolver` and returns a
`DeliverabilityAuditResult` (per-area reports, `Score`, `Passed`, `ToText()`, `ToJson()`). Checks in
`AnointedAutomation.Deliverability.Checks`: `SpfCheck` (RFC 7208: one record, mechanisms, 10-lookup and 2-void limits,
include/redirect, `all`), `DkimCheck` (RFC 6376: `<selector>._domainkey.<domain>`, `v`/`k`/`p`/`t`, revoked key, RSA key
bits), `DmarcCheck` (RFC 7489: `p`, `sp`, `pct`, `rua`, `adkim`, `aspf`), `ListUnsubscribeCheck` (RFC 2369 and RFC 8058
one-click), `BulkSenderCheck` (0-100 Gmail and Yahoo readiness score) and `CampaignCheck` (10DLC brand, use case,
description, samples, opt-in, privacy policy, data-sharing statement and frequency, against the embedded
`rules/campaign-rules.json` through `CampaignRules`, which a caller can replace). `FindingCodes.All` lists every code and
severity, and `fixtures/deliverability` at the repository root holds the shared fixtures both stacks assert byte for byte. `DeliverabilityFinding(code, severity, message, evidence, docUrl)` rejects a blank code, message,
evidence or docUrl and `DeliverabilitySeverity.None`; `DeliverabilityReport` sorts findings by severity descending then
code and evidence, exposes `Passed` and the three severity counts, and `ToJson()` writes `{"passed","errorCount",
"warningCount","infoCount","findings":[{"code","severity","message","evidence","docUrl"}]}` with a lower-case
severity. Codes are `spf.*`, `dkim.*`, `dmarc.*`, `unsub.*`, `readiness.*` and `campaign.*`, shared with the npm package.
The `IDnsResolver` contract lives in `AnointedAutomation.Deliverability.Dns`:
`QueryTxtAsync`, `QueryAAsync`, `QueryAaaaAsync`, `QueryMxAsync`, `QueryPtrAsync`, `QueryCnameAsync`, each returning a
`DnsResult` with a `DnsStatus` (`Ok`, `NxDomain`, `NoData`, `Timeout`, `ServerFail`), so ordinary DNS
outcomes are statuses, never exceptions. `SystemDnsResolver` is the default: a minimal RFC 1035 UDP then TCP client
over `System.Net.Sockets` that asks the operating system's nameservers (no DNS-over-HTTPS, no hard-coded resolver), logs
a caught failure through `Trace` and hands the packet to `DnsMessage` for its size and pointer guards. `CachingDnsResolver`
makes an audit ask each name and type once. Tests (`AnointedAutomation.Deliverability.Tests`, xunit) use
`FakeDnsResolver` (`Set`, `QueryCount`, `NxDomain` for an unset name) and committed RFC 1035 packets in
`Fixtures/dns`. No `PackageReference`.

### 18. AnointedAutomation.Deliverability.Cli v1.0.0 (`dotnet/AnointedAutomation.Deliverability.Cli/`)
The `anointed-deliverability` dotnet tool (`PackAsTool`, `ToolCommandName` `anointed-deliverability`). `public static int
Main` parses `<domain> --selector <name> [--headers file] [--campaign file] [--spam-rate pct] [--tls] [--reverse-dns]
[--json] [--fail-under n]`, runs the audit through `SystemDnsResolver` and prints a readable or JSON report. A campaign
file carries `brand`, `useCase`, `description`, `sampleMessages` and `optInDescription`, plus optional `privacyPolicyUrl`,
`frequency` and `dataSharingStatement`. Exit codes:
0 passed (and score at or above `--fail-under`), 1 an error finding or a score below `--fail-under`, 2 invalid arguments
(a missing domain, a missing `--selector`, a bad value, a missing file or invalid JSON). Tests:
`AnointedAutomation.Deliverability.Cli.Tests` (8 tests over help, usage errors and missing values).

### 19. AnointedAutomation.DonationReceipts v1.0.0 (`dotnet/AnointedAutomation.DonationReceipts/`)
Per-gift written acknowledgments for charitable gifts with no runtime dependencies (epic #825; the skeleton and shared
model land in #826). Namespaces: `AnointedAutomation.DonationReceipts` (models, households and the internal
`ModelValidator`; the `Models/`, `Households/` and `Validation/` folders all declare this root namespace),
`.Abstractions`, `.Receipts`, `.Rules`, `.Formatting`, and `.Serialization` (the internal `ReceiptJson` only).

- Model (root namespace): `Organization` (EIN must match `NN-NNNNNNN`), `PostalAddress`, `Donor`, `Gift` with
  `GiftKind` and `NonCashCategory`, `GiftBenefit`, `Receipt`, `YearEndStatement` (placeholder) and `ReceiptFinding` /
  `ReceiptSeverity`. Money is `long AmountMinor` (integer minor units), dates are `DateOnly`, and every constructor
  calls the internal `ModelValidator`, so an invalid model cannot exist.
- Households (root namespace, folder `Households/`): `Household`, `HouseholdMember`, `HouseholdJoinReason`,
  `HouseholdOptions`, `HouseholdResult` and `HouseholdResolver`, which groups donors by household id, shared email or
  address and family name.
- Abstractions (`.Abstractions`): `IClock` / `FixedClock`, `IReceiptNumbering`, `IReceiptTemplate`, `IReceiptRenderer`
  / `RenderOptions`.
- Receipts (`.Receipts`): `ReceiptBuilder`, `ReceiptOptions`, `ReceiptPath` and `InMemoryReceiptNumbering`.
- Rules (`.Rules`): `IrsRules`, `AcknowledgmentPolicy`, `AcknowledgmentLevel`, `QuidProQuoResult` and `StatementTexts`.
- Formatting (`.Formatting`): `MoneyFormat`.
- No `PackageReference`; `PackageReadmeFile` README.md. Tests (`AnointedAutomation.DonationReceipts.Tests`, xunit):
  `ModelValidationTests`, `FixedClockTests`, `ReceiptBuilderTests`, `NonCashReceiptTests`, `HouseholdResolverTests`,
  `MoneyFormatTests`, `InMemoryReceiptNumberingTests`, `SourceGuardTests`.

## JavaScript Packages (`js/`)

### @anointedautomation/sso v0.1.0 (`js/anointed-sso/`)
"Sign in with Anointed Automation" client kit for partner apps. Server only, zero dependencies, ESM, Node 18+,
Deno (Base44 backend functions) and edge runtimes (WebCrypto + global fetch only).

- `src/client.js`: `createAnointedClient(config)` (fail-fast config validation) returning `discover`, `getJwks`
  (cached, refetch once on unknown `kid`), `createAuthorizeRequest` (PKCE S256, state, nonce, flow cookie),
  `handleCallback` (state first, flow TTL, RFC 9207 `iss`, provider errors, code exchange, ID token validation,
  verified email), `refresh`, `revoke`, `fetchUserInfo`, `buildLogoutUrl`, `verifyLogoutToken` (back-channel
  logout). Exports `ANOINTED_ISSUER`, `DEFAULT_SCOPE` (`openid email`), `safeReturnTo`.
- `src/jwt.js`: RS256-only JWS verification against a JWKS and ID token claim rules (iss, aud/azp, exp/iat skew,
  nonce, sub).
- `src/adapters/web.js`: `createWebHandlers` (Request -> Response: Next.js App Router, Base44, Workers).
- `src/adapters/express.js`: `createExpressHandlers` (Express / node:http, no cookie-parser or body-parser).
- `src/errors.js`: `AnointedSsoError` with stable `code` values.
- `index.d.ts`: hand-written TypeScript definitions.
- Tests: `test/*.test.js` (node:test) against `test/helpers/fakeIdp.js`, a local OIDC provider; Deno smoke test
  `test/deno/smoke.ts`.
- Examples: `examples/express`, `examples/nextjs`, `examples/base44/functions` (anointedStart, anointedCallback,
  anointedMe).

### @anointedautomation/sso-react v0.1.0 (`js/anointed-sso-react/`)
React companion to the SSO kit. Browser safe, no secrets: it only navigates to the partner server's start route.
Peer dependency `react >= 18`; no framework imports (Vite, CRA, Next, Remix).

- `src/AnointedSignInButton.js`: accessible `<button>` with inline brand styling (dropped when `className` is set).
- `src/useAnointedSignIn.js`: `useAnointedSignIn({ startUrl })` returning `{ signIn(returnTo?) }`.
- `src/startUrl.js`: `buildStartUrl`, `startUrl` required (fail fast, no default).
- `index.d.ts`: TypeScript definitions (needs `@types/react`).
- Tests: `test/*.test.js` (node:test + `react-dom/server`); `npm test` installs dev dependencies on first run.

### @anointedautomation/sso-next v0.1.0 (`js/anointed-sso-next/`)
Next.js App Router helpers on top of `@anointedautomation/sso` (dependency; reuses `createAnointedClient` and
`createWebHandlers`, no OIDC logic of its own). Server only.

- `src/routeHandlers.js`: `createAnointedRouteHandlers({ client, onSignedIn, onError?, onLogout?, returnToParam? })`
  returning `{ start, callback, backchannelLogout }`; `onSignedIn` also receives `{ client }` for
  `takeNewUserPassword`. `redirectTo(request, target, setCookies?)` builds the 302.
- `index.d.ts`: TypeScript definitions.
- Tests: `test/routeHandlers.test.js` against `../anointed-sso/test/helpers/fakeIdp.js`; `scripts/link-sibling.mjs`
  links `../anointed-sso` for `npm test` while the registry copy is absent.

### @anointedautomation/anointed-donation-receipts v1.0.0 (`js/anointed-donation-receipts/`)
The shared donation receipt model for Node 20+ with no runtime dependencies: `Organization`, `PostalAddress`, `Donor`,
`GiftBenefit`, `Gift`, the frozen `GiftKind`, `NonCashCategory` and `ReceiptSeverity` enums, `ReceiptFinding` and
`FixedClock`.

- Constructors take one object argument with the camelCase field names. Money is an integer `amountMinor` checked with
  `Number.isSafeInteger`, dates are `YYYY-MM-DD` calendar strings checked against the real calendar, and every
  constructor throws a `TypeError` with the same message as the .NET package.
- `index.d.ts`: TypeScript definitions for every export.
- Tests: `test/models.test.js` (node:test).

### Framework kits (`js/anointed-sso-vue`, `-nuxt`, `-angular`, `-sveltekit`, `-react-native`), all v0.1.0
- **sso-vue**: `AnointedSignInButton`, `useAnointedSignIn`, `buildStartUrl`. Peer `vue >= 3.3`.
- **sso-nuxt**: `createAnointedEventHandlers` (start, callback, logout via `client.buildLogoutUrl`, back-channel
  logout), `redirectTo`. Depends on `@anointedautomation/sso`; peer `h3`.
- **sso-angular**: `AnointedSignInButtonComponent`, `AnointedSignInService`, `provideAnointedSignIn`. Built with
  ng-packagr on `npm test` (needs Node 20.19+ to build).
- **sso-sveltekit**: `createAnointedHandle`, `createAnointedHandlers`, `redirectTo`; `./client` exports the
  Svelte 5 `AnointedSignInButton`. Depends on `@anointedautomation/sso`.
- **sso-react-native**: `AnointedSignInButton`, `useAnointedSignIn`, `createAnointedSignIn`, `createExpoOpener`,
  `createLinkingOpener`. Peers `react`, `react-native`, `expo-web-browser`.
- Each: `index.d.ts` (not angular), node:test suites, CI workflow `js-anointed-sso-<kit>.yml`.

## Python Package (`python/`)

### anointedautomation-sso v0.1.0 (`python/anointed-sso/`)
`AnointedClient`, `SessionStatusClient`, `process_backchannel_logout`, `safe_return_to`, `require_env`; adapters
for Django, FastAPI/Starlette and Flask. Tests: pytest. Version also lives in `anointedautomation_sso.__version__`.

## PHP Package (`php/`)

### anointedautomation/sso (`php/anointed-sso/`)
`Client`, `SsoConfig`, `BackchannelLogoutHandler`, `SessionStatusClient`; Laravel `AnointedSsoServiceProvider` and
`AnointedSsoController`. Tests: PHPUnit (`core` and `laravel` suites).

## Swift Package (`swift/`)

### AnointedSSO v0.1.0 (`swift/AnointedSSO/`, manifest `Package.swift` at the repo root)
"Sign in with Anointed Automation" for iOS 15+ and macOS 12+ apps. Zero dependencies. The app never holds the
client secret: it opens the partner's OWN server start route (the JS kit) in `ASWebAuthenticationSession`, and
that server finishes OIDC and redirects back to the app.

- `AnointedSignInRequest.swift`: pure, testable. `AnointedSignInRequest` builds the start URL with
  `returnTo` = callback + `aa_state` (random 32 bytes, base64url), `parseCallback` checks the state and surfaces
  `?error=`. `AnointedCallback` = `.https(host:path:)` (universal link, iOS 17.4+) or `.scheme(_, via:)` (custom
  scheme through an https bounce route, since the JS kit only returns to https). `AnointedSignInError`.
- `AnointedSignIn.swift`: `AnointedSignIn.signIn() async throws -> [String: String]` over
  `ASWebAuthenticationSession` (Apple platforms only).
- `AnointedSignInButton.swift`: SwiftUI button with the live site logo.
- Tests: `swift/AnointedSSO/Tests/AnointedSSOTests` (XCTest).

## Android Library (`android/`)

### AnointedSSO v0.1.0 (`android/AnointedSSO/`, Gradle root with module `anointedsso`)
"Sign in with Anointed Automation" for Android 7.0+ (minSdk 24, compileSdk 35). Mirrors the Swift kit: the app
never holds the client secret, it opens the partner's OWN server start route in a Custom Tab.

- `AnointedSignInRequest.kt`: pure JVM, testable. Builds the start URL with `returnTo` = callback + `aa_state`
  (32 SecureRandom bytes, base64url), `parseCallback` checks the callback URL, the state (constant time) and
  surfaces `?error=`. `AnointedCallback` = `Https(host, path)` (App Link) or `Scheme(scheme, via)`.
  `AnointedSignInException` codes: config, cancelled, state_mismatch, missing_state, provider_error,
  no_pending_request, invalid_callback, presentation.
- `AnointedSignIn.kt`: `signIn(activity)` over `CustomTabsIntent`, `handleCallback(intent)`, pending-state stores
  (`AnointedMemoryStore`, `AnointedPreferencesStore`).
- `AnointedSignInButton.kt`: Compose button (optional, `compileOnly` Compose).
- Tests: `android/AnointedSSO/anointedsso/src/test` (JUnit4). CI: `.github/workflows/android-anointed-sso.yml`.

## Inter-Library Dependencies

```
AnointedAutomation.Enums
└── (no internal dependencies - foundational library)

AnointedAutomation.APIMiddlewares
├── AnointedAutomation.Logging (logging)
└── AnointedAutomation.Memory (garbage collection)

AnointedAutomation.Repository.Mongo
└── AnointedAutomation.Logging (operation logging)

AnointedAutomation.Memory
└── (no internal dependencies)

AnointedAutomation.Logging
└── (no internal dependencies)

AnointedAutomation.Objects
└── AnointedAutomation.Enums (payment and transaction enums)

AnointedAutomation.Objects.API
└── (no internal dependencies)

AnointedAutomation.Objects.Mongo
└── AnointedAutomation.Objects (base models)

AnointedAutomation.Concepts
└── (no internal dependencies)

AnointedAutomation.Concepts.Anthropic
└── AnointedAutomation.Concepts (ILanguageModel port; optional adapter)

AnointedAutomation.Concepts.Gemini
└── AnointedAutomation.Concepts (ILanguageModel port; optional adapter)

AnointedAutomation.Concepts.OpenAI
└── AnointedAutomation.Concepts (ILanguageModel port; optional adapter)

AnointedAutomation.Mathematics
└── AnointedAutomation.Concepts (Epistemics engine types)

AnointedAutomation.Optimization
└── (no internal dependencies; external MongoDB.Bson only)
```

## Key Architectural Notes

1. **Namespace Structure**: Libraries use `AnointedAutomation.{Feature}` pattern with sub-namespaces
2. **Duplicate Models**: AnointedAutomation.Objects and AnointedAutomation.Objects.API contain identical models in different namespaces
3. **MongoDB Integration**: Heavy use of MongoDB across multiple libraries
4. **Event-Driven Architecture**: Logging and middleware components use .NET events
5. **NuGet Package Strategy**: All libraries configured for NuGet distribution
6. **Versioning**: Libraries are at different version stages (0.0.4 to 0.0.13)
7. **Documentation**: All classes, methods, and properties have complete XML documentation
8. **Test Coverage**: Unit tests include XML documentation of test scenarios
---

**[← Back to Project Dictionary](./PROJECT_STRUCTURE_DICTIONARY.md)**
