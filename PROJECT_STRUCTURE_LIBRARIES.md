[← Back to Dictionary](./PROJECT_STRUCTURE_DICTIONARY.md)

# PROJECT STRUCTURE LIBRARIES

## Solution Overview
The AnointedAutomation solution contains 11 core libraries targeting .NET 8.0/net10.0, each focusing on specific functionality areas. All libraries are designed as NuGet packages with MIT licensing. All code is fully documented with XML documentation.

## Library boundaries

Each consumer references the owning project and loads its DLL. Production libraries are packaged separately. The test-support library is excluded from NuGet.

| Assembly | Responsibility |
| --- | --- |
| AnointedAutomation.Objects | Account, billing, API envelope and identity models. The net472 build contains only the OWIN SSO contracts. |
| AnointedAutomation.Utility | CLI exit codes, field diagnostics and regex timeout handling |
| AnointedAutomation.WebCrawling | Crawler catalog and outbound host validation |
| AnointedAutomation.Concepts.Providers | Provider options, schema conversion and retry handling |
| AnointedAutomation.Logging | Bounded log queues and exception recovery policy |
| AnointedAutomation.Testing | Test fixtures, HTTP response recording and assertion helpers |

### AnointedAutomation.Utility

The CLI tools use `ExitCodes` for consistent process results. `RegexExecution` logs timeouts through Logging and propagates the exception. Forms and GrantKit reuse field validation messages. Tests live in `AnointedAutomation.Utility.Tests`.

### AnointedAutomation.WebCrawling

SEO and APIMiddlewares reference the same crawler catalog and host validation code. `HostGuard` checks both host names and resolved addresses. Tests live in `AnointedAutomation.WebCrawling.Tests`.

### AnointedAutomation.Concepts.Providers

Anthropic, Gemini and OpenAI use `ProviderOptions` for validation and a common recorder for Retry-After headers. Provider-specific transports and configuration exceptions remain in each adapter. Tests live in `AnointedAutomation.Concepts.Providers.Tests` and the adapter test projects.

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

### 3b. AnointedAutomation.NativeMemory v1.0.0

**Purpose & Functionality:**
- Safe native memory buffers with checked allocation, aligned allocation, and exactly-once release via <see cref="SafeHandle"/>
- Provides bounds-checked read/write access to native memory through <see cref="NativeBuffer{T}"/>
- Allocation validates length, alignment, and overflow before allocating; allocation failure throws <see cref="NativeAllocationException"/>
- Accessor methods throw <see cref="ArgumentOutOfRangeException"/> for out-of-range indices and <see cref="ObjectDisposedException"/> after disposal

**Key Classes:**
- `NativeBuffer<T>` - A managed wrapper around native memory that provides bounds-checked read/write access where `T : unmanaged`
  - `static NativeBuffer<T> Allocate(INativeAllocator allocator, int length, int alignment)` - allocates checked native memory
  - `int Length` - number of elements in the buffer
  - `T Read(int index)` - reads an element at the specified index (throws <see cref="ArgumentOutOfRangeException"/> if index is out of range)
  - `void Write(int index, T value)` - writes an element at the specified index (throws <see cref="ArgumentOutOfRangeException"/> if index is out of range)
  - `SpanLease<T> BorrowSpan()` - borrows the whole buffer as a `Span<T>` that keeps the memory alive until the lease is disposed; no member returns a bare `Span<T>`
  - `void Dispose()` - releases the allocated native memory exactly once; the <see cref="SafeHandle"/> finalizer serves as a cleanup fallback when the caller never disposes

- `SpanLease<T>` - A `ref struct` that holds the borrowed `Span<T>` (its `Span` property throws `ObjectDisposedException` after `Dispose`) and releases its reference exactly once

- `NativeAllocationHandle` - An <see cref="internal sealed class"/> : <see cref="SafeHandle"/> whose <c>ReleaseHandle</c> calls the allocator's <c>Free</c> method exactly once
- `NativeAllocationException` - An <see cref="OutOfMemoryException"/> subclass thrown when a native memory allocation fails, carrying the requested byte count and alignment
- `SystemNativeAllocator` - The singleton allocator that uses `NativeMemory.AlignedAlloc` and `NativeMemory.AlignedFree`

**Dependencies:**
- **Internal:** AnointedAutomation.Ownership
- **External:** .NET 10.0 (net10.0) framework only

**Public API Surface:**
- `NativeBuffer<T>.Allocate(INativeAllocator, int, int)` - static factory for allocation
- `NativeBuffer<T>.Length` - read-only property
- `NativeBuffer<T>.Read(int)` / `NativeBuffer<T>.Write(int, T)` - bounds-checked accessors
- `NativeAllocationHandle` - internal SafeHandle for exactly-once release
- `NativeAllocationException` - exception for allocation failure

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
- CRUD operations: `CreateDocumentAsync<T>()`, `GetPagedAsync<T>()`, `UpdateDocumentAsync<T>()`, `DeleteDocumentAsync<T>()`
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

### 9d. AnointedAutomation.DocumentProcessing v1.0.0 (`dotnet/AnointedAutomation.DocumentProcessing/`)

**Purpose & Functionality:**
- Offline plain-text document parsing with no dependencies: numbered lines, blank-line separated sections, labeled field extraction with caller converters, and typed findings for missing, duplicate and invalid fields.

**Key Components:**
- `TextDocument` - Parsed document with `Lines` (numbered from 1) and `Sections` (split by blank lines)
- `DocumentLine` - One line with its 1-based line number and text
- `DocumentSection` - A run of non-blank lines between blank lines, with its 0-based index
- `FieldExtractor` - Extracts labeled fields using caller-provided converters
- `FieldDefinition` - The definition of one field to extract: name, label, required flag, converter
- `IFieldConverter` - Interface for converting raw text to a typed value
- `TextConverter`, `DecimalConverter`, `DateConverter` - Built-in converters
- `ConversionResult` - Outcome of a field conversion: success with value or failure with message
- `ExtractionResult` - Contains extracted `Fields` and `Problems` in definition order
- `ExtractedField` - One extracted field with converted value, raw text, and line number
- `ExtractionProblem` - One problem: field name, code (missing-required, duplicate-label, invalid-value), line numbers

**Dependencies:**
- **Internal:** None
- **External:** .NET 10.0 (net10.0) framework only

**Tests:** `AnointedAutomation.DocumentProcessing.Tests` (xunit): tests covering parsing, field extraction, and README examples.
**README:** Usage and reference.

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
- `BsonMap` - null-safe strict/coercing accessors over MongoDB `BsonDocument` / `BsonValue`; the one implementation of the 18 shared accessors, also used by Repository.Mongo 5.3.0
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
- `Wire/` (2.1.0): WireBoundary (Inbound, Outbound, Deserialize, Serialize, OptionsFor), WireKeyMapper, WireProfile, WireStamp, WireResult, WireStyle, WireValueKind, WireKeyException. A lossless vendor key mapper.
- Consumers: Shopify, Objects, Objects.API, Repository.Mongo. Repository.Mongo 1.3.0 adds namespace `AnointedAutomation.Repository.Mongo.Bson` (BsonValueExtensions, HybridCasing, BsonToleranceRegistrar, LenientStringSerializer); Repository.Mongo 5.3.0 moves the 18 shared accessors out of `BsonValueExtensions` into `Optimization.BsonMap` and keeps only Mongo-specific readers; Shopify adds ShopifyGid and ShopifyMoney.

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
Email and SMS deliverability preflight with one runtime dependency, AnointedAutomation.Logging (skeleton, epic #835).
`DeliverabilityFinding(code, severity, message, evidence, docUrl)` rejects a blank code, message, evidence or docUrl
and `DeliverabilitySeverity.None`; `DeliverabilityReport` sorts findings by severity descending then code and evidence,
exposes `Passed` and the three severity counts, and `ToJson()` writes `{"passed","errorCount","warningCount",
"infoCount","findings":[{"code","severity","message","evidence","docUrl"}]}` with a lower-case severity. The
`IDnsResolver` contract lives in `AnointedAutomation.Deliverability.Dns`:
`QueryTxtAsync`, `QueryAAsync`, `QueryAaaaAsync`, `QueryMxAsync`, `QueryPtrAsync`, `QueryCnameAsync`, each returning a
`DnsResult` with a `DnsStatus` (`Ok`, `NxDomain`, `NoData`, `Timeout`, `ServerFail`), so ordinary DNS
outcomes are statuses, never exceptions. `UdpTcpDnsResolver` is the default resolver: a dependency-free RFC 1035 UDP
then TCP client (`System.Net.Sockets`) with an EDNS0 record, a TCP retry on the truncation bit, a 4096 byte UDP and
65535 byte TCP cap, backwards-only compression pointers, a per-run cache by type and name and a `SemaphoreSlim`
concurrency limit; `DnsResolverOptions(Nameservers, QueryTimeout, Retries, MaxConcurrency)` is explicit,
`Recommended(nameservers)` is 5 s / 1 / 8 and `FromSystem()` reads the operating system's DNS addresses.
`DmarcChecker.CheckAsync(domain, organizationalDomain, resolver, ct)` reads `_dmarc.<domain>`, falls back to
`_dmarc.<organizationalDomain>` for a subdomain (RFC 7489 section 6.6.3), validates the `v`, `p`, `sp`, `pct`, `adkim`,
`aspf`, `rua` and `ruf` tags (section 6.3) and the external report destination authorization (section 7.1), and returns
a `DmarcResult` with the effective `DmarcPolicy` (`None` undetermined, `Missing`, `NoneMonitor`, `Quarantine`, `Reject`)
and the typed findings; the organizational domain is a required argument, so no Public Suffix List is bundled. Tests
(`AnointedAutomation.Deliverability.Tests`, xunit) use `FakeDnsResolver` (`Set`, `QueryCount`, `NxDomain` for an unset
name) and captured response fixtures under `Dns/Fixtures`; the only test that touches the network is skipped by
default. No `PackageReference`; the checks land in #838-#847.

### 18. AnointedAutomation.Deliverability.Cli v1.0.0 (`dotnet/AnointedAutomation.Deliverability.Cli/`)
The `anointed-deliverability` dotnet tool (`PackAsTool`, `ToolCommandName` `anointed-deliverability`). `Program.Main`
builds `UdpTcpDnsResolver` from `DnsResolverOptions.FromSystem()` or from `--nameserver` / `--timeout` and passes a
resolver factory to `DeliverabilityCli.RunAsync(args, input, output, error, resolverFactory, ct)`: `check <domain>` runs
SPF, DKIM, DMARC, reverse DNS and the readiness score (`DmarcChecker` gets the checked domain as its organizational
domain, so no Public Suffix List is bundled), `headers <file|->` runs the RFC 8058 validator and `sms
<registration.json>` runs the 10DLC preflight. `--json` prints the report, `--fail-under` sets the score floor, the score
is 100 less 20 per error and 5 per warning and never below zero, and the exit codes are 0 passed, 1 failed and 2 usage
error. Every handled error is logged at Warning through `AnointedAutomation.Logging` and the same line goes to standard
error, and `--version` reads `AssemblyInformationalVersion` and throws when it is absent, so no version is invented. The
npm bin (`npx anointed-deliverability`, `js/anointed-deliverability/cli.js`) runs the same three commands, flags,
readable text, JSON and exit codes, checked against the `cli` goldens (#981); `src/cli.js` holds `run(argv, io)` so a
test injects a fake resolver.
Tests: `AnointedAutomation.Deliverability.Cli.Tests`.

### 19. AnointedAutomation.DonationReceipts v1.1.0 (`dotnet/AnointedAutomation.DonationReceipts/`)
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
- Rules (`.Rules`): `IrsRules`, `AcknowledgmentPolicy`, `AcknowledgmentLevel`, `QuidProQuo` (the $75 disclosure and
  the deductible split), `QuidProQuoResult`, `InsubstantialPolicy` (caller-supplied yearly limits), `StatementTexts`
  and the internal `ReceiptRules`, which the receipt and statement builders share.
- Statements (`.Statements`): `StatementBuilder` (one `YearEndStatement` per household), `StatementOptions`,
  `StatementLine` and `MemberTotals`.
- Formatting (`.Formatting`): `MoneyFormat`.
- No `PackageReference`; `PackageReadmeFile` README.md. Tests (`AnointedAutomation.DonationReceipts.Tests`, xunit):
  `ModelValidationTests`, `FixedClockTests`,   `ReceiptBuilderTests`, `StatementBuilderTests` (with the reviewed `Golden/statement-5-gifts.json`), `NonCashReceiptTests`, `QuidProQuoTests`,
  `InsubstantialPolicyTests`, `HouseholdResolverTests`, `MoneyFormatTests`, `InMemoryReceiptNumberingTests`,
  `SourceGuardTests`.

### 20. AnointedAutomation.A11yAudit v1.2.0 (`dotnet/AnointedAutomation.A11yAudit/`)
WCAG 2.2 AA site audit with no third-party runtime dependency (epic #848). Forty-six native page rules and one site
rule, one rule and finding model, one dependency-free HTML parser, a guarded same-host crawler, an axe-core JSON import, the plain-language reports
and the CI gate, so a site gets one deterministic report whichever stack runs it.

- `A11yRule`: stable kebab-case id (`img-alt`), WCAG 2.2 success criteria (`1.1.1`), `A11yLevel` (A or AA),
  `A11yImpact`, plain-language help and the W3C Understanding URL. `A11yFinding`: rule id, `A11yStatus` (Failed,
  NeedsReview), impact, page URL, selector path, HTML-escaped snippet of at most 200 characters, message, 1-based line
  and column, and `A11ySource` (Native, Axe, Both). A normal audit outcome is a typed result, never an exception.
- `A11yPageResult`: URL, final URL, status, content type, bytes read, truncation flag, failure reason and the findings,
  sorted on construction into document order then rule id ordinal. `A11ySiteResult`: page results, audited, capped,
  robots-skipped and failed counts, failures per impact, needs-review count and site findings.
- `PageContext`, `IA11yRule`, `ISiteRule`, `RuleRegistry` (the one list of page and site rules, `Find(id)`,
  `AllRules()`) and `A11yEngine` (`EvaluatePage`, `EvaluateSite`, same finding order).
- `HtmlDocument.Parse`: internal, tolerant, dependency-free parser (`HtmlElement`: parent, children, attributes, line,
  column, selector path). Synthesizes a missing `html`, `head` or `body`, drops `template`, keeps `script` and `style`
  without their content, skips comments and doctypes.
- `Crawl`: `GuardedFetcher` (loopback and private host guard on every hop, one same-host redirect, 2 MB cap, 10 s
  timeout, typed failure), `CrawlOptions` (page cap 1 to 500, robots.txt, sitemap, extra page list), `SiteCrawler`
  (same-host, breadth first, one read per page) and `A11ySiteAuditor.RunAsync` (crawl, rules, axe merge, one result).
- `Axe`: `AxeResultsImporter.Parse` and `AxeResultsImporter.Merge` read axe-core JSON text and merge it into a site result (no bundling; axe-core stays MPL-2.0 and this package
  stays MIT) and `Merge` turns one problem from both stacks into one finding with source `Both`.
- `Report`: `A11yReportWriter` (text, Markdown, HTML, plain words and the note about the limits), `A11yJsonReport`,
  `A11ySarifExport` (SARIF 2.1.0), `A11yBaseline` and `A11yGate` (`fail-under`, accepted problems, pass or fail;
  `A11yGateResult.pagesRead` and `readNothing`, and a run that read no page fails the gate).
- **Dependencies:** **Internal:** AnointedAutomation.Logging. **External:** none. The CLI is the gate command.

### 21. AnointedAutomation.A11yAudit.Cli v1.0.0 (`dotnet/AnointedAutomation.A11yAudit.Cli/`)
The `anointed-a11y-audit` dotnet tool (`PackAsTool`, `ToolCommandName` `anointed-a11y-audit`). It parses the arguments,
crawls the site with the guarded fetcher, runs the native rules plus any `--axe-results` import, writes the report
(`--format text|markdown|html|json|sarif`, `--output`, `--out-dir` for one file per format from one crawl) and exits on the gate: 0 pass, 1 gate failure, 2 invalid
argument or unreadable input. A run that read no page fails the gate, and the summary names the pages read. `--baseline` and `--write-baseline` accept known problems; `--list-rules` prints every
rule with its WCAG criterion. Tests: `AnointedAutomation.A11yAudit.Cli.Tests`.

### 22. AnointedAutomation.Cryptography v0.1.0 (`dotnet/AnointedAutomation.Cryptography/`)
The cryptography behind the chat relay and device linking, with an open security review (#743). Not packable yet:
`IsPackable=false`, version 0.1.0, `net10.0`, no dependency outside the base class library.

- Primitives: `X25519`, `Ed25519`, `Hkdf` (RFC 5869), `Pbkdf2` (RFC 8018) and `AesGcm256` (NIST SP 800-38D), with the
  sizes as constants (`AesGcm256.KeyLength` 32, `NonceLength` 12, `TagLength` 16).
- Identity: `IdentityKeys` with `SignedPrekey`, `OneTimePrekey`, `OneTimePrekeyPublic`, `KeyBundle` and `KeyBundles`,
  `DeviceProof`, and `IdentityVerification` for safety numbers and contact codes.
- Device linking: `DeviceLink`, `LinkRequest` and `LinkRequestPublic`, with a six digit approval code shown on both
  devices.
- Messages: `MessageEnvelope` for a set of devices, `MessageFranking` and `FrankedContent` for relay reports,
  `ChannelCrypto` with `ChannelKeyring`, `ChannelHeader`, `ChannelOpenResult`, `ChannelError` and `ReplayLedger` for
  group channels, and `VoiceKeys` for one voice channel in one epoch.
- Storage and encoding: `BackupContainer` with `BackupOpenError` (STREAM segments), `BlobCrypto`, `RecoveryBackup`
  (PBKDF2-HMAC-SHA-512), `WireEncoding` and `CryptographyInfo`.
- **Dependencies:** **Internal:** none. **External:** none.
- Tests: `AnointedAutomation.Cryptography.Tests` (Wycheproof and RFC vectors, fuzz, wire encoding).
- README.md: usage and reference.

### 23. AnointedAutomation.Compliance.Cli v1.0.0 (`dotnet/AnointedAutomation.Compliance.Cli/`)
The `anointed-compliance` command: it runs the SOC 2, ISO 27001, HIPAA and GDPR readiness auditors over a local checkout,
writes JSON and SARIF, and exits on a failure rule. Not packable yet (`IsPackable=false`, version 1.0.0). Readiness
only, never a certification.

- `ComplianceCommand` parses `run --framework <soc2|iso27001|hipaa|gdpr> --path <directory>` plus `--json`, `--sarif`,
  `--soa` (ISO/IEC 27001 only), `--baseline`, `--update-baseline` and `--fail-on <new|any|none>`. The framework and an
  existing directory are required, and each option is accepted once.
- `ComplianceCli` writes the reports, prints the summary and returns 0 (rule met, `none`, or `--help`), 1 (rule not met)
  or 2 (usage error, unreadable baseline, failed audit or write). `ComplianceBaseline` loads, writes and diffs the
  baseline.
- `--fail-on new` compares against `.github/compliance-baselines/<framework>.json`; a missing baseline is exit code 2,
  never an empty backlog.
- **Dependencies:** **Internal:** AnointedAutomation.Compliance, AnointedAutomation.Logging. **External:** none.
- Tests: `AnointedAutomation.Compliance.Tests` (`ComplianceCliTests`).
- README.md: usage and reference.

### 24. AnointedAutomation.AdGrantsCompliance v1.0.0 (`dotnet/AnointedAutomation.AdGrantsCompliance/`)
Offline Google Ad Grants policy compliance linter for .NET with no runtime dependencies: it reads the CSV exports a person downloads from Google Ads into an account snapshot and checks the 5 percent account CTR, the Quality Score and single-word keyword rules, geo-targeting, at least 2 ad groups per campaign and 2 ads per ad group, sitelink assets and conversion tracking, each finding citing its policy page and the date that page was checked.

- Tests: `AnointedAutomation.AdGrantsCompliance.Tests`.
- README.md: usage and reference.

### 25. AnointedAutomation.AdGrantsCompliance.Cli v1.0.0 (`dotnet/AnointedAutomation.AdGrantsCompliance.Cli/`)
The adgrants-lint dotnet tool: checks a folder of Google Ads CSV exports against Google Ad Grants policy and prints a text, Markdown, JSON or SARIF report with CI exit codes.

- Tests: `AnointedAutomation.AdGrantsCompliance.Cli.Tests`.
- README.md: usage and reference.

### 26. AnointedAutomation.AiUseGuard v1.0.0 (`dotnet/AnointedAutomation.AiUseGuard/`)
Prompt-side PII and sensitive-content redaction for .NET, plus a Markdown organization AI-use policy template: pluggable detectors for emails, phones, US Social Security numbers, names and street addresses, configurable sensitive categories, masking strategies, a hashed audit log and an optional decorator over the ILanguageModel port.

- Tests: `AnointedAutomation.AiUseGuard.Tests`.
- README.md: usage and reference.

### 27. AnointedAutomation.Algorithms v1.1.6 (`dotnet/AnointedAutomation.Algorithms/`)
Algorithms for .NET with no dependencies: a pure C# QR code encoder (ISO/IEC 18004) with Reed-Solomon error correction, circle arithmetic for anything that wraps around, and scalar math ported from the Stride game engine (lerp, smooth step, clamp, snap, power of two, alignment, angle units, sRGB). Also a self-describing algorithm catalog: every algorithm states the real-world pattern it solves.

- Tests: `AnointedAutomation.Algorithms.Tests`.
- README.md: usage and reference.

### 28. AnointedAutomation.Algorithms.Cli v1.0.0 (`dotnet/AnointedAutomation.Algorithms.Cli/`)
anointed-algo: a command-line calculator that runs any AnointedAutomation.Algorithms algorithm and prints JSON.

- Tests: `AnointedAutomation.Algorithms.Cli.Tests`.
- README.md: usage and reference.

### 29. AnointedAutomation.Analyzers v1.0.1 (`dotnet/AnointedAutomation.Analyzers/`)
Roslyn analyzers for the Anointed Automation conventions: shared diagnostic ids (AA0001 to AA0007), a typed .editorconfig option reader with AA9000 for a malformed value, and a generated-code guard. Installs as a development dependency and adds no reference to your application.

- Tests: `AnointedAutomation.Analyzers.Tests`.
- README.md: usage and reference.

### 30. AnointedAutomation.Compliance v1.0.1 (`dotnet/AnointedAutomation.Compliance/`)
Typed results for open-source compliance readiness audits (SOC 2, ISO 27001, HIPAA, GDPR) and app-store readiness audits (Apple App Store, Google Play): runs, control results, findings and evidence, serialized to JSON, plus paste-ready Apple privacy label and Play Data safety drafts. Readiness only, not a certification.

- Tests: `AnointedAutomation.Compliance.Tests`.
- README.md: usage and reference.

### 31. AnointedAutomation.GrantKit v1.0.0 (`dotnet/AnointedAutomation.GrantKit/`)
Offline grant writing kit: a versioned answer bank with topic tags, word and character limit trimming, JSON and YAML funder report templates, a program-data mapper with findings, a Candid-aligned organization profile and Markdown, text and JSON renderers. No network calls.

- Tests: `AnointedAutomation.GrantKit.Tests`.
- README.md: usage and reference.

### 32. AnointedAutomation.Imaging v2.0.0 (`dotnet/AnointedAutomation.Imaging/`)
Renders QR codes from AnointedAutomation.Algorithms to SVG and PNG using only the .NET base class library, with no third party image dependency.

- Tests: `AnointedAutomation.Imaging.Tests`.
- README.md: usage and reference.

### 33. AnointedAutomation.Repository.MySql v3.0.2 (`dotnet/AnointedAutomation.Repository.MySql/`)
A generic repository and helper for MySQL over Entity Framework Core and the Pomelo provider.

- Tests: `AnointedAutomation.Repository.MySql.Tests`.
- README.md: usage and reference.

### 34. AnointedAutomation.Repository.Relational v0.1.0 (`dotnet/AnointedAutomation.Repository.Relational/`)
Provider-neutral ADO.NET input binding and bounded asynchronous row streaming.

- Tests: `AnointedAutomation.Repository.Relational.Tests`.

### 35. AnointedAutomation.Repository.Snowflake v1.0.0 (`dotnet/AnointedAutomation.Repository.Snowflake/`)
Snowflake warehouse helpers (official .NET driver): identifier quoting, merge duplicate-source-key guard and table capability flags.

- Tests: `AnointedAutomation.Repository.Snowflake.Tests`.
- README.md: usage and reference.

### AnointedAutomation.Repository.SqlServer v0.1.0 (`dotnet/AnointedAutomation.Repository.SqlServer/`)
A native Microsoft.Data.SqlClient helper and generic repository for SQL Server.

- Tests: `AnointedAutomation.Repository.SqlServer.Tests`.

### 36. AnointedAutomation.SEO v1.3.0 (`dotnet/AnointedAutomation.SEO/`)
Agent and search readiness for .NET with one runtime dependency, AnointedAutomation.Logging: XML sitemaps (images, video, news, hreflang, index splitting), robots.txt policy with AI crawler presets and Content Signals, llms.txt / llms-full.txt / llms.json generation, an IndexNow client, schema.org JSON-LD builders, a meta and head tag checker, redirect and canonical URL rules, Markdown content negotiation, agent product feeds (OpenAI ACP and Google Merchant/UCP), HTTP Message Signatures verification for automated agents, and a scored audit that ties them together.

- Tests: `AnointedAutomation.SEO.Tests`.
- README.md: usage and reference.

### 37. AnointedAutomation.SEO.AspNetCore v1.0.0 (`dotnet/AnointedAutomation.SEO.AspNetCore/`)
ASP.NET Core middleware for the Anointed SEO kit: permanent redirects from a RedirectTable with canonical URL enforcement, and Markdown content negotiation (Accept: text/markdown and .md URLs) with Vary: Accept.

- Tests: `AnointedAutomation.SEO.AspNetCore.Tests`.
- README.md: usage and reference.

### 38. AnointedAutomation.SEO.Cli v1.2.0 (`dotnet/AnointedAutomation.SEO.Cli/`)
A dotnet tool that audits a URL for agent and search readiness: sitemap, robots and AI policy, llms files, JSON-LD validity, meta checks, Markdown negotiation and feed presence, as a scored readable or JSON report.

- Tests: `AnointedAutomation.SEO.Cli.Tests`.
- README.md: usage and reference.

### 39. AnointedAutomation.SSO v3.0.2 (`dotnet/AnointedAutomation.SSO/`)
Sign in with Anointed Automation for ASP.NET Core: an OpenID Connect handler preset (authorization code + PKCE S256, verified email only), a back-channel logout endpoint with Logout Token validation and replay protection, and a fail-open session status client.

- Tests: `AnointedAutomation.SSO.Tests`.
- README.md: usage and reference.

### 40. AnointedAutomation.Search v2.0.2 (`dotnet/AnointedAutomation.Search/`)
In-process full-text search for .NET with no dependencies: Apache Lucene and tantivy translated to C# (analysis, KStem, synonyms, inverted index, BM25, boolean, phrase and fuzzy queries with a Levenshtein automaton, fast field filters and sorts).

- Tests: `AnointedAutomation.Search.Tests`.
- README.md: usage and reference.

### 40. AnointedAutomation.Shopify v3.1.1 (`dotnet/AnointedAutomation.Shopify/`)
Plain Newtonsoft.Json POCO models for the Shopify Admin REST API (customers, orders, products, fulfillments, inventory, refunds, transactions, webhooks and more), derived from ShopifySharp's REST entities. Plus a transport-neutral Admin GraphQL client (HttpClient based) with error parsing, cost-bucket throttling, safe retries (unkeyed mutations are never resent after an unknown outcome), cursor paging and @idempotent keys. Also bulk operations (staged JSONL upload, polling with backoff, streamed results), webhook HMAC verification with an idempotent subscription registrar, typed builders for common non-money catalog operations, and System.Text.Json response models.

- Tests: `AnointedAutomation.Shopify.Tests`.
- README.md: usage and reference.

### 41. AnointedAutomation.GraphTheory v1.0.0 (`dotnet/AnointedAutomation.GraphTheory/`)
Generic directed graph algorithms for .NET: insertion-ordered vertices and edges, breadth-first and depth-first traversal, stable topological sort that returns a cycle when ordering fails, and Dijkstra shortest paths for nonnegative edge weights.

- Tests: `AnointedAutomation.GraphTheory.Tests`.
- README.md: usage and reference.

### 42. AnointedAutomation.ETL v1.0.0 (`dotnet/AnointedAutomation.ETL/`)

- Provider-neutral resumable extract/transform/load engine: declarative serializable migration plans, schema/capability adapters, deterministic mapping/validation (reuses DataMapper/DataQuality/Matching), dry-run with zero writes, checkpointed idempotent apply, verify, and machine-readable run summaries.
- No DDL/CDC/destructive sync; explicit insert/upsert only; unknown write outcomes stop for reconciliation.
- Tests: `AnointedAutomation.ETL.Tests`.

### 43. AnointedAutomation.DataMapper v1.0.0 (`dotnet/AnointedAutomation.DataMapper/`)
Map source fields to target schemas with explicit transforms: declare field mappings (source path to target path, with required flags, explicit defaults and converters) and map JSON records, single or batch, into new target records with precise per-field errors; the source is never changed.

- Tests: `AnointedAutomation.DataMapper.Tests`.
- README.md: usage and reference.

### 44. AnointedAutomation.DataQuality v1.0.0 (`dotnet/AnointedAutomation.DataQuality/`)
Pure, in-memory data quality for text records: ordered normalizers (trim, case, whitespace collapse), field checks (required, decimal range, regex with a match timeout) and duplicate grouping over composite keys. Input rows are never mutated or deleted.

- Tests: `AnointedAutomation.DataQuality.Tests`.
- README.md: usage and reference.

### 45. AnointedAutomation.Reconciliation v1.0.0 (`dotnet/AnointedAutomation.Reconciliation/`)
Compare two record sets by configured keys, ISO 4217 currency and a decimal amount tolerance: matched pairs, unmatched records on either side, conflicts and ambiguous sets, never assigning a record twice, with per-currency totals that balance. Pure, in-memory, no I/O and no dependencies.

- Key types: `Reconciler`, `ReconRecord`, `ReconciliationOptions`, `ReconciliationResult`, `MatchedPair`, `ReconConflict`, `AmbiguousSet`, `CurrencyTotals`
- Tests: `AnointedAutomation.Reconciliation.Tests`.
- README.md: usage and reference.

### 46. AnointedAutomation.StateMachines v1.0.0 (`dotnet/AnointedAutomation.StateMachines/`)
Define states, triggers, guarded transitions and terminal states once, then ask `Fire(currentState, trigger)` for an explicit result; the library never stores or advances state itself. Pure, in-memory, no I/O and no clock reads.

- Key types: `StateMachineBuilder<TState, TTrigger>`, `StateMachineDefinition<TState, TTrigger>`, `TransitionResult<TState, TTrigger>`, `TransitionOutcome`, `StateMachineDefinitionException`, `DefinitionProblem`
- Tests: `AnointedAutomation.StateMachines.Tests`.
- README.md: usage and reference.

### 47. AnointedAutomation.Scheduling v1.0.0 (`dotnet/AnointedAutomation.Scheduling/`)
Recurrence schedule calculations for .NET with no dependencies: daily, weekly and monthly occurrences in a caller-supplied IANA time zone, with documented rules for DST gaps, DST overlaps and month-end days.

- Key types: `RecurrenceFrequency`, `RecurrenceRule`, `RecurrenceCalculator`, `LocalTimeResolver`
- Tests: `AnointedAutomation.Scheduling.Tests`.
- README.md: usage and reference.

### 48. AnointedAutomation.Matching v1.0.0 (`dotnet/AnointedAutomation.Matching/`)
Rune-aware normalized edit-distance similarity, a weighted multi-field scorer that explains each field's contribution, and a threshold ranker that orders ties by id and flags ambiguous candidates without merging anything. Pure, in-memory, no dependencies.

- Key types: `StringSimilarity`, `MatchField`, `FieldContribution`, `MatchCandidate`, `MatchResult`, `MatchScorer`
- Tests: `AnointedAutomation.Matching.Tests`.
- README.md: usage and reference.

### 49. AnointedAutomation.Pipelines v1.0.0 (`dotnet/AnointedAutomation.Pipelines/`)
Compose ordered processing stages with cancellation: typed sync and async stages, per-run context and one result (succeeded, stopped, failed, canceled) naming the responsible stage.

- Key types: `Pipeline`, `PipelineBuilder<TIn, TCurrent>`, `Pipeline<TIn, TOut>`, `StageResult<T>`, `StageContext`, `PipelineResult<TOut>`, `PipelineOutcome`
- Tests: `AnointedAutomation.Pipelines.Tests`.
- README.md: usage and reference.

### 50. AnointedAutomation.Notifications v1.0.0 (`dotnet/AnointedAutomation.Notifications/`)
Channel-independent notification messages, validation findings, per-channel formatting with caller-supplied formatters, and deterministic delivery-channel resolution from recipient preferences, exclusions and an ordered fallback list.

- Key types: `NotificationMessage`, `NotificationValidator`, `NotificationFinding`, `INotificationFormatter`, `PlaceholderFormatter`, `FormatResult`, `RecipientPreferences`, `RouteResolver`, `RouteResolution`, `RouteOutcome`
- Tests: `AnointedAutomation.Notifications.Tests`.
- README.md: usage and reference.

### 51. AnointedAutomation.Workflows v1.0.0 (`dotnet/AnointedAutomation.Workflows/`)

**Purpose & Functionality:**
- Offline immutable dependency graph of workflow steps that reports ready, running, succeeded, failed and blocked steps one event at a time; the library never runs a step.

**Key Components:**
- `WorkflowStep` - One step with its unique id and prerequisites
- `StepStatus`, `StepEvent` - Step status and the events that advance it
- `WorkflowGraph` - Create, StepIds, CreateSnapshot, GetReadySteps, Apply and IsFinished
- `WorkflowSnapshot` - Immutable status map with Statuses and StatusOf
- `WorkflowDefinitionException`, `WorkflowProblem` - Invalid definition with every problem and its step ids
- `WorkflowTransitionException` - Refused transition with step id, current status and event

**Dependencies:**
- **Internal:** AnointedAutomation.Algorithms (stable topological sort), AnointedAutomation.StateMachines (step status transitions)
- **External:** .NET 10.0 (net10.0) framework only

**Tests:** `AnointedAutomation.Workflows.Tests` (xunit): dependency order, validation, transitions, blocking and README example.
**README:** Usage and reference.

### 52. AnointedAutomation.Units v1.0.0 (`dotnet/AnointedAutomation.Units/`)
Typed quantities with explicit units for length, mass, duration and temperature with no dependencies: conversion between compatible units, dimension checks on addition and conversion, absolute temperature versus temperature difference, and derived dimensions through multiplication and division.

- Key types: `Dimension`, `Unit`, `Units`, `Quantity`, `TemperatureKind`
- Tests: `AnointedAutomation.Units.Tests`.

### 53. AnointedAutomation.Webhooks v1.0.0 (`dotnet/AnointedAutomation.Webhooks/`)
Provider-independent webhook delivery decisions with no I/O: envelope validation with your payload validator on the original bytes, new/duplicate/expired classification against your receipt state, and bounded retry or give-up decisions. The package holds no state and reads no clock; the caller owns the wiring, the storage and the deduplication, and must atomically claim (source, delivery id) before processing an accepted delivery.

- Key types: `WebhookDelivery`, `IPayloadValidator`, `WebhookIntake`, `IntakeResult`, `IntakeOutcome`, `ReceiptState`, `DuplicateClassifier`, `DeliveryFreshness`, `RetryPolicy`, `RetryPlanner`, `RetryDecision`, `RetryAction`, `FailureKind`
- Tests: `AnointedAutomation.Webhooks.Tests`.
- README.md: usage and reference.

### 54. AnointedAutomation.Firecrawl v1.0.0 (`dotnet/AnointedAutomation.Firecrawl/`)
Typed Firecrawl v2 client for deterministic product extraction and team credit usage with no dependencies: strict response validation, per-request timeout, failure classification with Retry-After reporting and no automatic retries.

- Key types: `FirecrawlClient`, `FirecrawlProductResult`, `FirecrawlVariant`, `FirecrawlPrice`, `FirecrawlSale`, `FirecrawlAvailability`, `FirecrawlCreditUsage`, `FirecrawlException`, `FirecrawlFailure`
- Tests: `AnointedAutomation.Firecrawl.Tests` (xunit).

### 55. AnointedAutomation.RulesEngine v1.0.0 (`dotnet/AnointedAutomation.RulesEngine/`)
Evaluate typed rule expressions against a supplied fact set with three-valued logic and no dependencies.

- Key types: `FactSet`, `RuleExpression`, `Comparison`, `ComparisonOperator`, `AllOf`, `AnyOf`, `Not`, `NullCheck`, `Rule`, `RuleEvaluator`, `RuleResult`, `RuleDecision`, `RuleProblem`
- Tests: `AnointedAutomation.RulesEngine.Tests`.

- README.md: usage and reference.

### 56. AnointedAutomation.Reporting v1.0.0 (`dotnet/AnointedAutomation.Reporting/`)
Pure, in-memory tabular reporting: group records by caller keys, compute count, sum, min, max and average in decimal, keep the requested column order, format cells with an explicit culture, and write RFC 4180 CSV to a caller TextWriter.

- Tests: `AnointedAutomation.Reporting.Tests`.

### 57. AnointedAutomation.Diffing v1.0.0 (`dotnet/AnointedAutomation.Diffing/`)
Structured differences for text, JSON and plain .NET objects: line changes with positions, JSON Pointer paths that distinguish a missing key from null, ordered or keyed arrays, and cycle-safe object comparison.

- Key types: `TextDiffer`, `NewlineMode`, `LineChange`, `JsonDiffer`, `JsonDiffOptions`, `JsonChange`, `ObjectDiffer`, `ChangeKind`
- Tests: `AnointedAutomation.Diffing.Tests`.
- README.md: usage and reference.

### 58. AnointedAutomation.Pagination v1.0.0 (`dotnet/AnointedAutomation.Pagination/`)
Validated offset page requests and results, and keyset pagination by sort key plus a unique tie-breaker, with versioned round-trippable cursor tokens.

- Key types: `OffsetPageRequest`, `OffsetPage<T>`, `KeysetCursor<TSortKey, TId>`, `KeysetPage<T, TSortKey, TId>`, `KeysetPager`, `CursorCodec`, `CursorFormatException`
- Tests: `AnointedAutomation.Pagination.Tests`.
- README.md: usage and reference.

### 59. AnointedAutomation.Forms v1.0.0 (`dotnet/AnointedAutomation.Forms/`)
Pure, in-memory form schemas and validation: define text, number, boolean, date and choice fields with constraints, then validate a JSON submission and return every failure as a field id and a machine-readable error code.

- Key types: `FormSchema`, `FormField`, `FormValidator`, `FormValidationResult`, `FieldError`, `FormErrorCodes`, `FieldKind`, `FormSchemaException`
- Tests: `AnointedAutomation.Forms.Tests`.
- README.md: usage and reference.

### 60. AnointedAutomation.SolutionChecks v1.0.0 (`dotnet/AnointedAutomation.SolutionChecks/`)
The aa-solution tool checks evaluated C# sources within and across projects on solution Build and Rebuild. GitHub Actions runs AA0020 on pushes, pull requests and merge groups. Every detected duplicate fails the check. Individual project builds can bypass solution targets.

- Key types: `Program`, `Scanner`
- Tests: `AnointedAutomation.SolutionChecks.Tests`.
- README.md: usage and reference.

### 61. AnointedAutomation.Analyzers.Cli v1.0.0 (dotnet/AnointedAutomation.Analyzers.Cli/)
The `anointed-analyze` dotnet tool (PackAsTool, ToolCommandName `anointed-analyze`). Runs the AnointedAutomation.Analyzers rules (AA0001 to AA0007) over any .sln, .slnx or .csproj locally, prints one summary line per rule, writes JSON and SARIF 2.1.0, and gates on new findings with a baseline. Nothing is sent anywhere and no analyzer package is added to the target.

- Key types: `AnalyzerCli`, `AnalysisEngine`, `AnalyzeCommand`, `AnalyzerCatalog`, `MsBuildProjectLoader`, `ProjectOptionsProvider`, `Finding`, `Baseline`, `GlobPattern`, `SarifReport`, `JsonReport`, `IProjectLoader`
- Tests: `AnointedAutomation.Analyzers.Cli.Tests`.
- README.md: usage and reference.

### 62. AnointedAutomation.Conscience.Cli v1.0.0 (`dotnet/AnointedAutomation.Conscience.Cli/`)
A dotnet tool (`conscience`) that checks a proposed agent action against the conscience (love God, love neighbor) via `check`, `claude-hook`, `mcp` and `serve` commands, with a JSON Lines judgment store and a function-calling adapter.

- Key types: `ConscienceCli`, `ConscienceHost`, `ConscienceConfig`, `JsonLinesJudgmentStore`, `McpServer`, `HttpEndpoint`, `ClaudeCodeHook`
- Tests: `AnointedAutomation.Conscience.Cli.Tests`.
- README.md: usage and reference.

### 63. AnointedAutomation.OpenData v1.0.0 (`dotnet/AnointedAutomation.OpenData/`)
Generic Socrata (SODA) open-data client with tie-safe keyset paging, an optional app token, per-request timeout and no automatic retries.

- Key types: `SocrataClient`, `SocrataQuery`, `SocrataPage`, `SocrataException`, `SocrataRateLimitedException`
- Tests: `AnointedAutomation.OpenData.Tests`.
- README.md: usage and reference.

### 65. AnointedAutomation.ETL.Cli v1.0.0 (`dotnet/AnointedAutomation.ETL.Cli/`)
Local data migration runner (`anointed-etl`): discover, validate, preview, dry-run, apply, status, cancel, resume, reconcile, verify, export, and a secure loopback host for graphical clients.

- Key types: `MigrationEngine`, `MigrationCli`, `MigrationHost`, `MigrationPlan`, `MigrationJob`, `PathSecurity`, `RunId`, `FileJobStore`, `MigrationHostOptions`
- Tests: `AnointedAutomation.ETL.Cli.Tests`.
- README.md: setup, commands, API and UI integration.

### 64. AnointedAutomation.Ownership v1.0.0 (`dotnet/AnointedAutomation.Ownership/`)
Explicit ownership contracts for .NET: ownership attributes, the allocation-free freestanding OwnershipCell state machine and the hosted Owner<T> with exclusive creation, adoption, move and exactly-once release.

- Key types: `Owner`, `OwnershipCell`, `OwnershipResult`, `OwnershipViolationException`, `LinearAttribute`, `TransfersOwnershipAttribute`, `ReturnsOwnershipAttribute`, `OwnedFieldAttribute`, `ImmutableViewAttribute`, `ThreadShareableAttribute`, `ConcurrentInvocationAttribute`
- Tests: `AnointedAutomation.Ownership.Tests`.
- README.md: usage and reference.

### 65. AnointedAutomation.DataMigration v1.0.0 (`dotnet/AnointedAutomation.DataMigration/`)
Exact and fuzzy entity matching for data migration: normalized exact identifiers and blocking keys, bounded pair scoring with MatchScorer, configurable ambiguity margin and candidate/comparison limits, deterministic survivor policies, reviewable exact/fuzzy/ambiguous/rejected/incomplete/unmatched groups, and typed reviewer decisions applied with ApplyDecisions. No silent loss past bounds and no merging of unrelated block members; source records are unchanged.

- Key types: `MigrationRecord`, `MatchingConfiguration`, `DataMigrationEngine`, `SurvivorPolicy`, `ReviewDecision`, `MatchGroup`, `MatchGroupKind`, `EntityDecision`, `MatchingReport`
- Tests: `AnointedAutomation.DataMigration.Tests`.
- README.md: usage and reference.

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
The npm port of `AnointedAutomation.DonationReceipts` for Node 20+ with no runtime dependencies, with the same rules,
field names, finding codes and output bytes: the shared model, the receipt rules, quid pro quo, non-cash descriptions,
the household resolver, year-end statements, HTML and text templates and the fixed JSON writer.

- `src/models.js`: `Organization`, `PostalAddress`, `Donor`, `GiftBenefit`, `Gift`, the frozen `GiftKind`,
  `NonCashCategory` and `ReceiptSeverity` enums, `ReceiptFinding` and `FixedClock`. One object argument, camelCase
  fields, a `TypeError` with the same message as the .NET package.
- `src/rules.js`: `IrsRules` (25000 and 7500 minor units), `AcknowledgmentPolicy`, `AcknowledgmentLevel`, `ReceiptPath`,
  `StatementTexts` (`pub1771`), `QuidProQuo`/`QuidProQuoResult`, `InsubstantialPolicy` and the internal receipt rules.
- `src/receipts.js`: `ReceiptBuilder.build`, `ReceiptOptions`, `Receipt` (`toJson()`), `InMemoryReceiptNumbering`.
- `src/households.js`: `HouseholdOptions`, `HouseholdResolver.resolve`, `Household`, `HouseholdMember`,
  `HouseholdJoinReason`, `HouseholdResult`.
- `src/statements.js`: `StatementBuilder.build`, `StatementOptions`, `YearEndStatement`, `StatementLine`.
- `src/templates.js`: `ReceiptTemplate` and `StatementTemplate` (`renderHtml`, `renderText`) and `escapeHtml`.
  `src/json.js`: `toJsonText`, the two-space camelCase writer that escapes like `System.Text.Json`. `src/money.js`:
  `MoneyFormat.usd`. `src/dates.js`: calendar-date helpers with no clock.
- `index.d.ts`: TypeScript definitions for every export; `test/types/usage.ts` is the type-checked usage file.
- Tests: `test/*.test.js` (node:test). `test/parity.test.js` compares every produced receipt JSON/HTML/text and
  statement list/HTML/text with `dotnet/AnointedAutomation.DonationReceipts.Tests/Fixtures/` byte for byte.

### @anointedautomation/anointed-a11y-audit v1.2.0 (`js/anointed-a11y-audit/`)
WCAG 2.2 AA audit kit for Node 20+ with no runtime dependencies, the JS mirror of AnointedAutomation.A11yAudit.

- `src/model.js`: `A11yRule`, `A11yFinding` (escaped 200-character snippet), `A11yLevel`, `A11yImpact`, `A11yStatus`
  and `A11ySource` (numeric values equal the .NET enums).
- `src/rules.js` + `src/registry.js`: the forty-six native page rules, the site rule and `ruleRegistry` (`find`, `allRules`).
  `src/engine.js`: `evaluatePage`, `evaluateSite`, `auditPages` (offline) and the shared finding order.
- `src/crawl.js`: `createGuardedFetch` (host guard, one same-host redirect, byte cap, timeout), `crawlSite` (page cap,
  robots.txt, sitemap, same-host, one read per page) and `auditSite`. `src/axe.js`: `parseAxeResults`, `mergeAxeResults`.
- `src/report.js` + `src/gate.js`: `toText`, `toMarkdown`, `toHtml`, `toJson`, `parseBaseline`, `baselineFromSite` and
  `evaluateGate`. `src/html.js`: `parseHtml` / `HtmlDocument` / `HtmlElement`.
- `cli.js`: the `anointed-a11y-audit` command with the same exit codes as the .NET tool. `index.d.ts`: TypeScript
  definitions for every export.
- Tests: `test/*.test.js` (node:test), with the shared fixtures and expected sequence in `test/fixtures/` that the .NET
  `ParityTests` also asserts. CI: `.github/workflows/js-anointed-a11y-audit.yml`. Not on npm yet.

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

## Library Details

### 41. AnointedAutomation.Filtering v1.0.0

**Purpose & Functionality:**
- Typed filter trees and multi-column sort expressions for .NET with no dependencies
- Register fields by name with selector expressions; only `string`, `int`, `long`, `decimal`, `double`, `bool`, `DateTime`, `DateTimeOffset`, `Guid`, enums and their `Nullable<>` are supported
- Build and validate filter trees, rejecting unknown fields, duplicates, and excessive depth
- Apply stable multi-key sorting to `IQueryable<T>` sources using `OrderBy`/`ThenBy` expression trees

**Key Classes:**
- `FieldRegistry<T>` - Registers sortable/filterable fields by name with selector expressions
- `SortKey` - One sort key: a registered field name and a `SortDirection`
- `SortApplier<T>` - `Apply(source, keys)` orders an `IQueryable<T>` by registered fields; ties keep source order
- `FilterValidationException` - Thrown when a sort tree references an unknown field; carries every error found
- `ValidationError` - One error: `Path`, `Field`, `Kind` and `Message`

**Dependencies:**
- **Internal:** AnointedAutomation.Enums (for `SortDirection`)
- **External:** none (.NET 10.0 framework only)

**Public API Surface:**
- `FieldRegistry<T>.Register<TField>(string name, Expression<Func<T, TField>> selector)`
- `SortKey(string field, SortDirection direction)`
- `SortApplier<T>.Apply(IQueryable<T> source, IReadOnlyList<SortKey> keys)` → `IOrderedQueryable<T>`

**Tests:** `AnointedAutomation.Filtering.Tests` (xunit): `SortApplierTests` covering ordered sorting, stable ties, empty keys, and unknown fields.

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
