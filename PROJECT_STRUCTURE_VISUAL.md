[← Back to Dictionary](./PROJECT_STRUCTURE_DICTIONARY.md)

# PROJECT STRUCTURE VISUAL - AnointedAutomation Platform

## System Architecture Overview

```
┌─────────────────────────────────────────────────────────────────────────────────────┐
│                        AnointedAutomation .NET Library Suite                         │
├─────────────────────────────────────────────────────────────────────────────────────┤
│                                                                                     │
│  ┌─────────────┐  ┌──────────────┐  ┌─────────────┐  ┌────────────┐  ┌───────────┐ │
│  │   Logging   │  │ APIMiddleware│  │   Memory    │  │  MongoDB   │  │ Utilities │ │
│  │   Library   │  │   Library    │  │   Library   │  │ Repository │  │  Library  │ │
│  └─────────────┘  └──────────────┘  └─────────────┘  └────────────┘  └───────────┘ │
│         │                 │                 │              │              │        │
│         └─────────────────┼─────────────────┼──────────────┼──────────────┘        │
│                           │                 │              │                       │
│  ┌─────────────────────────────────────────────────────────────────────────────┐   │
│  │                        Base Library (Core)                                 │   │
│  │                     Common Types & Interfaces                              │   │
│  └─────────────────────────────────────────────────────────────────────────────┘   │
│                                                                                     │
└─────────────────────────────────────────────────────────────────────────────────────┘
```

## Library Dependency Flow

```
                           ┌─────────────────┐
                           │   Base Library  │
                           │  (Foundation)   │
                           └─────────┬───────┘
                                     │
              ┌──────────────────────┼──────────────────────┐
              │                      │                      │
              ▼                      ▼                      ▼
    ┌─────────────┐        ┌─────────────┐        ┌─────────────┐
    │   Logging   │        │   Memory    │        │  Utilities  │
    │             │        │             │        │             │
    └─────────────┘        └─────────────┘        └─────────────┘
              │                      │                      │
              └──────────────────────┼──────────────────────┘
                                     │
                                     ▼
                           ┌─────────────┐
                           │ MongoDB     │
                           │ Repository  │
                           └─────┬───────┘
                                 │
                                 ▼
                           ┌─────────────┐
                           │ API         │
                           │ Middleware  │
                           └─────────────┘
```

## NuGet Package Publishing Pipeline

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                        GitHub Actions CI/CD Pipeline                        │
└─────────────────────────────────────────────────────────────────────────────┘
                                    │
                                    ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│  1. Source Code Analysis                                                    │
│     • Detect changed projects                                               │
│     • Parse version changes in .csproj files                               │
│     • Determine publishing dependencies                                     │
└─────────────────────────────────────────────────────────────────────────────┘
                                    │
                                    ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│  2. Build & Test Phase                                                      │
│     • .NET 8.0 build for all projects                                       │
│     • MSTest execution with coverage                                        │
│     • Quality gate validation                                               │
└─────────────────────────────────────────────────────────────────────────────┘
                                    │
                                    ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│  3. Smart Publishing Logic                                                  │
│     • Dependency-aware ordering                                             │
│     • Version conflict resolution                                           │
│     • Selective package publishing                                          │
└─────────────────────────────────────────────────────────────────────────────┘
                                    │
                                    ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│  4. NuGet Publication                                                       │
│     • Authenticated NuGet.org publishing                                    │
│     • Package validation and verification                                   │
│     • Success/failure reporting                                             │
└─────────────────────────────────────────────────────────────────────────────┘
```

## Test Organization Structure

```
dotnet/AnointedAutomation.sln
├── Libraries/
│   ├── Base/
│   ├── Logging/
│   ├── Memory/
│   ├── MongoDB/
│   ├── APIMiddleware/
│   └── Utilities/
└── Tests/
    ├── BaseTests/
    │   ├── BaseTypesTests.cs
    │   ├── InterfaceTests.cs
    │   └── UtilityTests.cs
    ├── LoggingTests/
    │   ├── LoggerTests.cs
    │   ├── FormatterTests.cs
    │   └── ConfigTests.cs
    ├── MemoryTests/
    │   ├── CacheTests.cs
    │   ├── PoolTests.cs
    │   └── BufferTests.cs
    ├── MongoDBTests/
    │   ├── RepositoryTests.cs
    │   ├── ConnectionTests.cs
    │   └── QueryTests.cs
    ├── APIMiddlewareTests/
    │   ├── AuthTests.cs
    │   ├── CorsTests.cs
    │   └── RateLimitTests.cs
    └── UtilitiesTests/
        ├── ExtensionTests.cs
        ├── HelperTests.cs
        └── ValidationTests.cs
```

## Data Flow Architecture

```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   Client App    │───▶│  API Middleware │───▶│   Business      │
│                 │    │                 │    │     Logic       │
└─────────────────┘    └─────────────────┘    └─────────────────┘
                                │                        │
                                ▼                        ▼
                    ┌─────────────────┐    ┌─────────────────┐
                    │    Logging      │    │   MongoDB       │
                    │    System       │    │   Repository    │
                    └─────────────────┘    └─────────────────┘
                                │                        │
                                ▼                        ▼
                    ┌─────────────────┐    ┌─────────────────┐
                    │   Memory        │    │   Database      │
                    │   Management    │    │   Storage       │
                    └─────────────────┘    └─────────────────┘
```

## Component Interaction Flow

```
Application Startup
        │
        ▼
┌─────────────────┐
│ Dependency      │
│ Injection       │──┐
│ Container       │  │
└─────────────────┘  │
        │            │
        ▼            │
┌─────────────────┐  │    ┌─────────────────┐
│ Base Services   │  │    │ Configuration   │
│ Registration    │◀─┘    │ Validation      │
└─────────────────┘       └─────────────────┘
        │
        ▼
┌─────────────────┐
│ Middleware      │
│ Pipeline        │──┐
│ Setup           │  │
└─────────────────┘  │
        │            │
        ▼            │
┌─────────────────┐  │    ┌─────────────────┐
│ Request         │  │    │ Authentication  │
│ Processing      │◀─┘    │ & Authorization │
└─────────────────┘       └─────────────────┘
        │
        ▼
┌─────────────────┐
│ Business Logic  │──┐
│ Execution       │  │
└─────────────────┘  │
        │            │
        ▼            │
┌─────────────────┐  │    ┌─────────────────┐
│ Data Access     │  │    │ Caching &       │
│ Layer           │◀─┘    │ Memory Mgmt     │
└─────────────────┘       └─────────────────┘
        │
        ▼
┌─────────────────┐
│ Response        │──┐
│ Generation      │  │
└─────────────────┘  │
        │            │
        ▼            │
┌─────────────────┐  │    ┌─────────────────┐
│ Logging &       │  │    │ Error Handling  │
│ Monitoring      │◀─┘    │ & Cleanup       │
└─────────────────┘       └─────────────────┘
```

## Solution File Structure

```
AnointedAutomation/
├── .github/workflows/
│   ├── build-and-test.yml        .NET build + tests   (working-directory: dotnet)
│   ├── coding-agent.yml          agent label (API picks the model) or agent:<model> -> agent PR via Anointed API (token, agent, publish jobs)
│   ├── coding-agent-outcome.yml  closed agent PR -> reports the model's outcome to the Anointed API
│   ├── codeql-analysis.yml       CodeQL C#            (working-directory: dotnet)
│   ├── nuget-publish.yml         NuGet publish        (working-directory: dotnet)
│   ├── version-increment.yml     PR version bumps     (working-directory: dotnet)
│   ├── rebase-develop.yml        develop <- master sync
│   ├── js-anointed-sso.yml       JS kit: Node 18/20/22/24, Deno, d.ts type check
│   ├── js-anointed-sso-react.yml React kit: Node 18-24, d.ts type check
│   ├── js-anointed-sso-next.yml  Next kit: Node 18-24, d.ts type check
│   ├── js-anointed-sso-{vue,nuxt,angular,sveltekit,react-native}.yml  framework kits
│   ├── python-anointed-sso.yml, pypi-publish.yml   Python kit
│   ├── php-anointed-sso.yml, php-split.yml         PHP kit
│   ├── swift-anointed-sso.yml    Swift kit: swift test (macOS) + iOS build
│   └── swift-sso-release.yml     tags master from swift/AnointedSSO/VERSION
├── dotnet/
│   ├── AnointedAutomation.sln
│   ├── Directory.Build.props, NuGet.config, PUBLISHING.md, publish-packages.sh
│   ├── AnointedAutomation.<Library>/         one folder per NuGet package
│   ├── AnointedAutomation.<Library>.Tests/   xunit tests per package
│   ├── templates/AnointedAutomation.Templates/  dotnet new template pack
│   └── AnointedAutomation.Objects.Demo/      console demo (not packed)
├── js/
│   ├── README.md
│   ├── anointed-sso-react/                   @anointedautomation/sso-react
│   ├── anointed-sso-next/                    @anointedautomation/sso-next
│   ├── anointed-sso-{vue,nuxt,angular,sveltekit,react-native}/  framework kits
│   └── anointed-sso/                         @anointedautomation/sso
│       ├── src/            client.js, jwt.js, crypto.js, encoding.js, cookies.js, errors.js, index.js
│       │   └── adapters/   web.js (Request -> Response), express.js (node:http)
│       ├── index.d.ts
│       ├── test/           node:test suites, helpers/fakeIdp.js, deno/smoke.ts
│       └── examples/       express/, nextjs/, base44/functions/
├── python/anointed-sso/                    anointedautomation-sso (PyPI)
├── php/anointed-sso/                       anointedautomation/sso (Composer)
├── swift/
│   └── AnointedSSO/                          Swift package (manifest: root Package.swift)
│       ├── Sources/AnointedSSO/  AnointedSignInRequest, AnointedSignIn, AnointedSignInButton
│       ├── Tests/AnointedSSOTests/
│       └── VERSION                           release version (tagged by swift-sso-release.yml)
├── Package.swift, .spi.yml                   Swift Package Manager manifest, Swift Package Index config
├── docs/design/             specs and plans
├── llms.txt, llms.md, llms.json
├── README.md, CONTRIBUTING.md, SUPPORT.md, LICENSE (MIT)
└── PROJECT_STRUCTURE_*.md
```

## GitHub Actions Workflow Visualization

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                              Trigger Events                                 │
│                                                                             │
│  Push to Master/Develop  │  Pull Request  │  Manual Workflow Dispatch      │
└─────────────┬───────────────────┬─────────────────────┬───────────────────┘
              │                   │                     │
              └───────────────────┼─────────────────────┘
                                  │
                                  ▼
              ┌─────────────────────────────────────────────────────┐
              │               Setup Environment                      │
              │  • Ubuntu Latest Runner                             │
              │  • .NET 8.0 SDK Installation                        │
              │  • NuGet Authentication                             │
              └─────────────────────┬───────────────────────────────┘
                                    │
                                    ▼
              ┌─────────────────────────────────────────────────────┐
              │            Project Analysis Phase                   │
              │  • Detect changed projects via git diff            │
              │  • Parse .csproj files for version changes         │
              │  • Build dependency resolution matrix              │
              └─────────────────────┬───────────────────────────────┘
                                    │
                                    ▼
              ┌─────────────────────────────────────────────────────┐
              │               Build & Test Phase                    │
              │  • Restore NuGet packages                          │
              │  • Build all projects (.NET 8.0)                  │
              │  • Run MSTest suite with coverage                 │
              │  • Quality gate validation                         │
              └─────────────────────┬───────────────────────────────┘
                                    │
                                    ▼
              ┌─────────────────────────────────────────────────────┐
              │            Smart Publishing Logic                   │
              │  • Order packages by dependency hierarchy          │
              │  • Resolve version conflicts                       │
              │  • Generate NuGet packages for changed projects    │
              └─────────────────────┬───────────────────────────────┘
                                    │
                                    ▼
              ┌─────────────────────────────────────────────────────┐
              │             NuGet Publication                       │
              │  • Publish to NuGet.org with API key              │
              │  • Verify successful publication                   │
              │  • Report results and artifacts                    │
              └─────────────────────────────────────────────────────┘
```

## Memory Management Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                    Memory Management Layer                      │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐            │
│  │   Object    │  │   Buffer    │  │   Cache     │            │
│  │   Pooling   │  │   Management│  │   Management│            │
│  └──────┬──────┘  └──────┬──────┘  └──────┬──────┘            │
│         │                │                │                   │
│         └────────────────┼────────────────┘                   │
│                          │                                    │
│  ┌─────────────────────────────────────────────────────────┐  │
│  │              Base Memory Interfaces                     │  │
│  │           (IMemoryPool, IBufferManager, etc.)          │  │
│  └─────────────────────────────────────────────────────────┘  │
│                                                                │
└─────────────────────────────────────────────────────────────────┘
                                 │
                                 ▼
         ┌─────────────────────────────────────────────┐
         │           Application Memory Usage           │
         │                                             │
         │  • Reduced GC pressure                      │
         │  • Improved performance                     │
         │  • Resource optimization                    │
         └─────────────────────────────────────────────┘
```

## Cross-Library Integration Points

```
                    ┌─────────────────────────────────────┐
                    │          Client Application          │
                    └─────────────┬───────────────────────┘
                                  │
                    ┌─────────────▼───────────────────────┐
                    │         API Middleware Layer         │
                    │  • Authentication                    │
                    │  • CORS handling                     │
                    │  • Rate limiting                     │
                    │  • Request/response logging          │
                    └─────────────┬───────────────────────┘
                                  │
                    ┌─────────────▼───────────────────────┐
                    │        Business Logic Layer         │
                    │  • Service implementations          │
                    │  • Domain logic                     │
                    │  • Validation                       │
                    └─────────────┬───────────────────────┘
                                  │
        ┌─────────────────────────┼─────────────────────────┐
        │                         │                         │
        ▼                         ▼                         ▼
┌─────────────┐         ┌─────────────┐         ┌─────────────┐
│   Logging   │         │   Memory    │         │  MongoDB    │
│   Service   │         │   Service   │         │ Repository  │
│             │         │             │         │             │
│ • Structured│         │ • Object    │         │ • CRUD ops  │
│   logging   │         │   pooling   │         │ • Queries   │
│ • Multiple  │         │ • Buffer    │         │ • Indexes   │
│   targets   │         │   mgmt      │         │ • Relations │
│ • Filtering │         │ • Caching   │         │ • Validation│
└─────────────┘         └─────────────┘         └─────────────┘
        │                         │                         │
        └─────────────────────────┼─────────────────────────┘
                                  │
                    ┌─────────────▼───────────────────────┐
                    │          Utilities Layer             │
                    │  • Extensions                        │
                    │  • Helpers                          │
                    │  • Validators                       │
                    │  • Converters                       │
                    └─────────────────────────────────────┘
```
---

**[← Back to Project Dictionary](./PROJECT_STRUCTURE_DICTIONARY.md)**
