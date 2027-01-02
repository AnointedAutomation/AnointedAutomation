// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for the generic REST/JSON source and bounded target adapters.</summary>
    public sealed class RestJsonConnectorTests
    {
        private static readonly IPAddress PublicAddress = IPAddress.Parse("93.184.216.34");

        /// <summary>Proves a versioned profile round-trips through canonical JSON with a stable hash and contains no secret.</summary>
        [Fact]
        public void Profile_RoundTripsCanonicalJson_StableHash()
        {
            RestJsonProfile profile = CreateProfile(RestJsonPagingKind.Cursor, null);
            string json = profile.ToJson();
            RestJsonProfile restored = RestJsonProfile.FromJson(json);

            Assert.Equal(profile.ComputeHash(), restored.ComputeHash());
            Assert.Equal(json, restored.ToJson());
            Assert.Equal("1.0", restored.ProfileVersion);
            Assert.False(json.Contains("s3cr3t", StringComparison.Ordinal));

            RestJsonProfileSpec httpSpec = BaseSpec(RestJsonPagingKind.None);
            httpSpec.BaseUrl = "http://api.example.com/api/";
            Assert.Throws<ArgumentException>("BaseUrl", () => new RestJsonProfile(httpSpec));

            RestJsonProfileSpec traversal = BaseSpec(RestJsonPagingKind.None);
            traversal.SourcePath = "../admin";
            Assert.Throws<ArgumentException>("sourcePath", () => new RestJsonProfile(traversal));

            RestJsonProfileSpec wrongVersion = BaseSpec(RestJsonPagingKind.None);
            wrongVersion.ProfileVersion = "2.0";
            Assert.Throws<ArgumentException>("spec", () => new RestJsonProfile(wrongVersion));

            RestJsonProfileSpec postWithoutIdempotency = BaseSpec(RestJsonPagingKind.None);
            postWithoutIdempotency.Write = new RestJsonWriteSpec
            {
                InsertMethod = RestJsonWriteMethod.Post,
                WritePathTemplate = "v1/contacts",
                AllowedFields = new[] { "id", "name" }
            };
            Assert.Throws<ArgumentException>("source", () => new RestJsonProfile(postWithoutIdempotency));
        }

        /// <summary>Proves nested JSON is read from the declared record path with nested stable ids and exact accounting.</summary>
        [Fact]
        public async Task Source_NestedJson_ReadsStableRecordsAndStats()
        {
            RestJsonProfileSpec spec = BaseSpec(RestJsonPagingKind.None);
            spec.KeyFieldPath = "profile.id";
            spec.RecordPath = "data.items";
            RestJsonProfile profile = new RestJsonProfile(spec);
            FakeHandler handler = new FakeHandler((request, ct) =>
            {
                string body = "{\"data\":{\"items\":[{\"profile\":{\"id\":\"1\",\"name\":\"Alice\"},\"meta\":{\"tier\":\"gold\"}},{\"profile\":{\"id\":\"2\",\"name\":\"Bob\"},\"meta\":{\"tier\":\"silver\"}}]}}";
                return Task.FromResult(JsonResponse(body));
            });
            RestJsonSourceAdapter adapter = new RestJsonSourceAdapter(profile, CreateLimits(), CreateTransport(), new HttpClient(handler), new StubCredentialProvider("s3cr3t-token"));

            List<SourceRecord> records = new List<SourceRecord>();
            await foreach (SourceRecord record in adapter.ReadAsync(CancellationToken.None))
            {
                records.Add(record);
            }

            Assert.Equal(2, records.Count);
            Assert.Equal("1", records[0].SourceId);
            Assert.Equal("gold", records[0].Data["meta"]!["tier"]!.GetValue<string>());
            Assert.Equal(1, adapter.Stats.PagesFetched);
            Assert.Equal(2, adapter.Stats.RowsYielded);
            Assert.True(adapter.Stats.BytesReceived > 0);
            Assert.Equal("rest-json:" + profile.ComputeHash(), await adapter.GetFingerprintAsync(CancellationToken.None));
            Assert.Equal("contacts", (await adapter.DiscoverSchemaAsync(CancellationToken.None)).Name);

            string? authHeader = handler.Requests[0].Headers.Authorization!.ToString();
            Assert.Equal("Bearer s3cr3t-token", authHeader);
        }

        /// <summary>Proves a 401 refreshes the credential once and succeeds without printing the secret.</summary>
        [Fact]
        public async Task Source_AuthExpiry_RefreshesOnceAndDoesNotLeakSecret()
        {
            RestJsonProfile profile = CreateProfile(RestJsonPagingKind.None, null);
            StubCredentialProvider credentials = new StubCredentialProvider(new[] { "expired-token", "fresh-token" });
            int calls = 0;
            FakeHandler handler = new FakeHandler((request, ct) =>
            {
                calls++;
                if (calls == 1)
                {
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
                }

                Assert.Equal("Bearer fresh-token", request.Headers.Authorization!.ToString());
                return Task.FromResult(JsonResponse("{\"data\":{\"items\":[{\"id\":\"1\"}]},\"next_cursor\":null}"));
            });
            RestJsonSourceAdapter adapter = new RestJsonSourceAdapter(profile, CreateLimits(), CreateTransport(), new HttpClient(handler), credentials);

            List<SourceRecord> records = new List<SourceRecord>();
            await foreach (SourceRecord record in adapter.ReadAsync(CancellationToken.None))
            {
                records.Add(record);
            }

            Assert.Single(records);
            Assert.Equal(1, adapter.Stats.AuthRefreshes);
            Assert.Equal(2, credentials.ResolveCalls);
        }

        /// <summary>Proves a 401 that persists fails safe and the error message contains no secret or response body.</summary>
        [Fact]
        public async Task Source_PersistentAuthFailure_SafeMessage()
        {
            RestJsonProfile profile = CreateProfile(RestJsonPagingKind.None, null);
            FakeHandler handler = new FakeHandler((request, ct) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)));
            RestJsonSourceAdapter adapter = new RestJsonSourceAdapter(profile, CreateLimits(), CreateTransport(), new HttpClient(handler), new StubCredentialProvider("s3cr3t-token"));

            RestJsonException error = await Assert.ThrowsAsync<RestJsonException>(async () =>
            {
                await foreach (SourceRecord record in adapter.ReadAsync(CancellationToken.None))
                {
                    Assert.NotNull(record);
                }
            });

            Assert.Equal("http-401", error.Code);
            Assert.False(error.Message.Contains("s3cr3t", StringComparison.Ordinal));
        }

        /// <summary>Proves a repeated cursor is detected as a pagination loop and never fetched twice.</summary>
        [Fact]
        public async Task Source_RepeatedCursor_DetectedAsLoop()
        {
            RestJsonProfile profile = CreateProfile(RestJsonPagingKind.Cursor, null);
            FakeHandler handler = new FakeHandler((request, ct) =>
            {
                return Task.FromResult(JsonResponse("{\"data\":{\"items\":[{\"id\":\"" + HandlerId(request) + "\",\"name\":\"N\"}]},\"next_cursor\":\"same\"}"));
            });
            RestJsonSourceAdapter adapter = new RestJsonSourceAdapter(profile, CreateLimits(), CreateTransport(), new HttpClient(handler), new StubCredentialProvider("token"));

            RestJsonException error = await Assert.ThrowsAsync<RestJsonException>(async () =>
            {
                await foreach (SourceRecord record in adapter.ReadAsync(CancellationToken.None))
                {
                    Assert.NotNull(record);
                }
            });

            Assert.Equal("pagination-loop", error.Code);
        }

        /// <summary>Proves an offset shift that returns only already-seen rows is detected as a loop.</summary>
        [Fact]
        public async Task Source_OffsetShift_DetectedAsLoop()
        {
            RestJsonProfileSpec spec = BaseSpec(RestJsonPagingKind.Offset);
            spec.Paging = new RestJsonPagingSpec
            {
                Kind = RestJsonPagingKind.Offset,
                OffsetParameter = "offset",
                OffsetStart = 0,
                OffsetStep = 2,
                PageSizeParameter = "limit",
                PageSize = 2
            };
            RestJsonProfile profile = new RestJsonProfile(spec);
            int page = 0;
            FakeHandler handler = new FakeHandler((request, ct) =>
            {
                page++;
                if (page == 1)
                {
                    return Task.FromResult(JsonResponse("{\"data\":{\"items\":[{\"id\":\"1\"},{\"id\":\"2\"}]}}"));
                }

                return Task.FromResult(JsonResponse("{\"data\":{\"items\":[{\"id\":\"1\"},{\"id\":\"2\"}]}}"));
            });
            RestJsonSourceAdapter adapter = new RestJsonSourceAdapter(profile, CreateLimits(), CreateTransport(), new HttpClient(handler), new StubCredentialProvider("token"));

            RestJsonException error = await Assert.ThrowsAsync<RestJsonException>(async () =>
            {
                await foreach (SourceRecord record in adapter.ReadAsync(CancellationToken.None))
                {
                    Assert.NotNull(record);
                }
            });

            Assert.Equal("pagination-loop", error.Code);
        }

        /// <summary>Proves page paging stops on a short page and enforces the configured page limit.</summary>
        [Fact]
        public async Task Source_PagePaging_StopsAndHonoursMaxPages()
        {
            RestJsonProfileSpec spec = BaseSpec(RestJsonPagingKind.Page);
            spec.Paging = new RestJsonPagingSpec
            {
                Kind = RestJsonPagingKind.Page,
                PageParameter = "page",
                PageStart = 1,
                PageSizeParameter = "limit",
                PageSize = 2
            };
            RestJsonProfile profile = new RestJsonProfile(spec);
            int page = 0;
            FakeHandler handler = new FakeHandler((request, ct) =>
            {
                page++;
                if (page == 1)
                {
                    return Task.FromResult(JsonResponse("{\"data\":{\"items\":[{\"id\":\"1\"},{\"id\":\"2\"}]}}"));
                }

                return Task.FromResult(JsonResponse("{\"data\":{\"items\":[{\"id\":\"3\"}]}}"));
            });
            RestJsonSourceAdapter adapter = new RestJsonSourceAdapter(profile, CreateLimits(), CreateTransport(), new HttpClient(handler), new StubCredentialProvider("token"));
            List<string> ids = new List<string>();
            await foreach (SourceRecord record in adapter.ReadAsync(CancellationToken.None))
            {
                ids.Add(record.SourceId);
            }

            Assert.Equal(new[] { "1", "2", "3" }, ids);
            Assert.Equal(2, adapter.Stats.PagesFetched);

            int loopPage = 0;
            FakeHandler endless = new FakeHandler((request, ct) =>
            {
                loopPage++;
                return Task.FromResult(JsonResponse("{\"data\":{\"items\":[{\"id\":\"a" + loopPage + "\"},{\"id\":\"b" + loopPage + "\"}]}}"));
            });
            RestJsonLimits limited = new RestJsonLimits(2, 100, 100000, TimeSpan.FromSeconds(5), new RestJsonRetryPolicy(0, TimeSpan.Zero, TimeSpan.Zero), new RestJsonRateQuota(1000, TimeSpan.FromMinutes(1)));
            RestJsonSourceAdapter bounded = new RestJsonSourceAdapter(profile, limited, CreateTransport(), new HttpClient(endless), new StubCredentialProvider("token"));
            RestJsonException error = await Assert.ThrowsAsync<RestJsonException>(async () =>
            {
                await foreach (SourceRecord record in bounded.ReadAsync(CancellationToken.None))
                {
                    Assert.NotNull(record);
                }
            });
            Assert.Equal("max-pages-exceeded", error.Code);
        }

        /// <summary>Proves 429 Retry-After and 503 backoff are honoured with exact retry accounting.</summary>
        [Fact]
        public async Task Source_429And503_RetriesWithDelayAccounting()
        {
            RestJsonProfile profile = CreateProfile(RestJsonPagingKind.None, null);
            int calls = 0;
            FakeHandler handler = new FakeHandler((request, ct) =>
            {
                calls++;
                if (calls == 1)
                {
                    HttpResponseMessage limited = new HttpResponseMessage((HttpStatusCode)429);
                    limited.Headers.TryAddWithoutValidation("Retry-After", "2");
                    return Task.FromResult(limited);
                }

                if (calls == 2)
                {
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
                }

                return Task.FromResult(JsonResponse("{\"data\":{\"items\":[{\"id\":\"1\"}]}}"));
            });
            FakeTimeProvider clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            List<TimeSpan> delays = new List<TimeSpan>();
            RestJsonTransportOptions transport = new RestJsonTransportOptions(false, Resolver, (delay, ct) =>
            {
                delays.Add(delay);
                clock.Advance(delay);
                return Task.CompletedTask;
            }, clock);
            RestJsonLimits limits = new RestJsonLimits(10, 100, 100000, TimeSpan.FromSeconds(5), new RestJsonRetryPolicy(3, TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(10)), new RestJsonRateQuota(1000, TimeSpan.FromMinutes(1)));
            RestJsonSourceAdapter adapter = new RestJsonSourceAdapter(profile, limits, transport, new HttpClient(handler), new StubCredentialProvider("token"));

            List<SourceRecord> rows = new List<SourceRecord>();
            await foreach (SourceRecord record in adapter.ReadAsync(CancellationToken.None))
            {
                rows.Add(record);
            }

            Assert.Single(rows);
            Assert.Equal(2, adapter.Stats.Retries);
            Assert.Equal(2, delays.Count);
            Assert.Equal(TimeSpan.FromSeconds(2), delays[0]);
            Assert.Equal(TimeSpan.FromMilliseconds(500), delays[1]);
        }

        /// <summary>Proves an oversized body and malformed JSON fail with clear bounded errors.</summary>
        [Fact]
        public async Task Source_OversizedAndMalformedBody_FailClearly()
        {
            RestJsonProfile profile = CreateProfile(RestJsonPagingKind.None, null);
            FakeHandler large = new FakeHandler((request, ct) => Task.FromResult(JsonResponse("{\"data\":{\"items\":[{\"id\":\"" + new string('x', 500) + "\"}]}}")));
            RestJsonLimits small = new RestJsonLimits(10, 100, 50, TimeSpan.FromSeconds(5), new RestJsonRetryPolicy(0, TimeSpan.Zero, TimeSpan.Zero), new RestJsonRateQuota(1000, TimeSpan.FromMinutes(1)));
            RestJsonSourceAdapter oversized = new RestJsonSourceAdapter(profile, small, CreateTransport(), new HttpClient(large), new StubCredentialProvider("token"));
            RestJsonException tooLarge = await Assert.ThrowsAsync<RestJsonException>(async () =>
            {
                await foreach (SourceRecord record in oversized.ReadAsync(CancellationToken.None))
                {
                    Assert.NotNull(record);
                }
            });
            Assert.Equal("response-too-large", tooLarge.Code);

            FakeHandler malformed = new FakeHandler((request, ct) => Task.FromResult(JsonResponse("{not-json")));
            RestJsonSourceAdapter bad = new RestJsonSourceAdapter(profile, CreateLimits(), CreateTransport(), new HttpClient(malformed), new StubCredentialProvider("token"));
            RestJsonException badJson = await Assert.ThrowsAsync<RestJsonException>(async () =>
            {
                await foreach (SourceRecord record in bad.ReadAsync(CancellationToken.None))
                {
                    Assert.NotNull(record);
                }
            });
            Assert.Equal("malformed-body", badJson.Code);
        }

        /// <summary>Proves a cross-host next-link, an unapproved same-host path and a redirect are refused without sending credentials.</summary>
        [Fact]
        public async Task Source_CrossHostNextLinkAndRedirect_AreRefused()
        {
            RestJsonProfileSpec spec = BaseSpec(RestJsonPagingKind.NextLink);
            RestJsonProfile profile = new RestJsonProfile(spec);
            FakeHandler crossHost = new FakeHandler((request, ct) =>
                Task.FromResult(JsonResponse("{\"data\":{\"items\":[{\"id\":\"1\"}]},\"next\":\"https://evil.example/steal\"}")));
            RestJsonSourceAdapter adapter = new RestJsonSourceAdapter(profile, CreateLimits(), CreateTransport(), new HttpClient(crossHost), new StubCredentialProvider("s3cr3t-token"));
            RestJsonException crossError = await Assert.ThrowsAsync<RestJsonException>(async () =>
            {
                await foreach (SourceRecord record in adapter.ReadAsync(CancellationToken.None))
                {
                    Assert.NotNull(record);
                }
            });
            Assert.Equal("cross-host", crossError.Code);
            Assert.Single(crossHost.Requests);
            Assert.True(crossHost.Requests.All(r => string.Equals(r.RequestUri!.Host, "api.example.com", StringComparison.Ordinal)));

            FakeHandler unapprovedPath = new FakeHandler((request, ct) =>
                Task.FromResult(JsonResponse("{\"data\":{\"items\":[{\"id\":\"1\"}]},\"next\":\"/api/v1/admin\"}")));
            RestJsonSourceAdapter pathAdapter = new RestJsonSourceAdapter(profile, CreateLimits(), CreateTransport(), new HttpClient(unapprovedPath), new StubCredentialProvider("s3cr3t-token"));
            RestJsonException pathError = await Assert.ThrowsAsync<RestJsonException>(async () =>
            {
                await foreach (SourceRecord record in pathAdapter.ReadAsync(CancellationToken.None))
                {
                    Assert.NotNull(record);
                }
            });
            Assert.Equal("unapproved-path", pathError.Code);
            Assert.Single(unapprovedPath.Requests);

            FakeHandler redirect = new FakeHandler((request, ct) =>
            {
                HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.Found);
                response.Headers.Location = new Uri("https://evil.example/steal");
                return Task.FromResult(response);
            });
            RestJsonSourceAdapter redirectAdapter = new RestJsonSourceAdapter(CreateProfile(RestJsonPagingKind.None, null), CreateLimits(), CreateTransport(), new HttpClient(redirect), new StubCredentialProvider("s3cr3t-token"));
            RestJsonException redirectError = await Assert.ThrowsAsync<RestJsonException>(async () =>
            {
                await foreach (SourceRecord record in redirectAdapter.ReadAsync(CancellationToken.None))
                {
                    Assert.NotNull(record);
                }
            });
            Assert.Equal("redirect-blocked", redirectError.Code);
            Assert.Single(redirect.Requests);
        }

        /// <summary>Proves a host resolving to a loopback address is refused by egress validation.</summary>
        [Fact]
        public async Task Source_PrivateDnsAnswer_IsRefused()
        {
            RestJsonProfile profile = CreateProfile(RestJsonPagingKind.None, null);
            FakeHandler handler = new FakeHandler((request, ct) => Task.FromResult(JsonResponse("{\"data\":{\"items\":[]}}")));
            RestJsonTransportOptions transport = new RestJsonTransportOptions(false, (host, ct) => Task.FromResult<IReadOnlyList<IPAddress>>(new[] { IPAddress.Loopback }), (delay, ct) => Task.CompletedTask, TimeProvider.System);
            RestJsonSourceAdapter adapter = new RestJsonSourceAdapter(profile, CreateLimits(), transport, new HttpClient(handler), new StubCredentialProvider("token"));
            RestJsonException error = await Assert.ThrowsAsync<RestJsonException>(async () =>
            {
                await foreach (SourceRecord record in adapter.ReadAsync(CancellationToken.None))
                {
                    Assert.NotNull(record);
                }
            });
            Assert.Equal("blocked-egress", error.Code);
            Assert.Empty(handler.Requests);
        }

        /// <summary>Proves an approved idempotent update writes once, verifies by readback and skips a repeated apply.</summary>
        [Fact]
        public async Task Target_ApprovedIdempotentUpdate_AppliesAndSkipsRepeat()
        {
            RestJsonProfile profile = CreateWriteProfile(RestJsonWriteMethod.Patch, RestJsonWriteMethod.Post);
            SyntheticTargetServer server = new SyntheticTargetServer();
            FakeHandler handler = new FakeHandler(server.HandleAsync);
            RestJsonTargetAdapter target = new RestJsonTargetAdapter(profile, new RestJsonWriteApproval(profile.ComputeHash(), DateTimeOffset.UtcNow), CreateLimits(), CreateTransport(), new HttpClient(handler), new StubCredentialProvider("s3cr3t-token"));

            Assert.True(target.Capabilities.CanWrite);
            Assert.True(target.Capabilities.CanUpsert);
            Assert.True(target.Capabilities.CanReadBack);

            JsonObject row = new JsonObject { ["id"] = "1", ["name"] = "Alice" };
            WriteReceipt first = await target.WriteAsync("1", row, ApplyMode.Upsert, CancellationToken.None);
            Assert.Equal(WriteStatus.Applied, first.Status);
            Assert.Equal("Alice", server.Records["1"]["name"]!.GetValue<string>());
            Assert.True(handler.Requests[0].Headers.Contains("Idempotency-Key"));
            string firstKey = handler.Requests[0].Headers.GetValues("Idempotency-Key").First();

            JsonObject? found = await target.FindByKeyAsync("1", CancellationToken.None);
            Assert.NotNull(found);
            Assert.Equal("Alice", found["name"]!.GetValue<string>());
            Assert.Null(await target.FindByKeyAsync("999", CancellationToken.None));

            WriteReceipt second = await target.WriteAsync("1", row, ApplyMode.Upsert, CancellationToken.None);
            Assert.Equal(WriteStatus.Applied, second.Status);
            string secondKey = handler.Requests[handler.Requests.Count - 1].Headers.GetValues("Idempotency-Key").First();
            Assert.Equal(firstKey, secondKey);
            Assert.Single(server.Records);

            JsonObject unapproved = new JsonObject { ["id"] = "1", ["secret"] = "x" };
            WriteReceipt rejected = await target.WriteAsync("1", unapproved, ApplyMode.Upsert, CancellationToken.None);
            Assert.Equal(WriteStatus.Failed, rejected.Status);
            Assert.Contains("approved", rejected.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a changed profile invalidates the write approval and prevents any target construction.</summary>
        [Fact]
        public void Target_ChangedProfile_RejectsStaleApproval()
        {
            RestJsonProfile profile = CreateWriteProfile(RestJsonWriteMethod.Put, RestJsonWriteMethod.Put);
            RestJsonWriteApproval approval = new RestJsonWriteApproval(profile.ComputeHash(), DateTimeOffset.UtcNow);
            Assert.True(approval.IsCurrentFor(profile));

            RestJsonProfileSpec changed = WriteSpec(RestJsonWriteMethod.Put, RestJsonWriteMethod.Put);
            changed.SourcePath = "v1/other";
            RestJsonProfile changedProfile = new RestJsonProfile(changed);
            Assert.False(approval.IsCurrentFor(changedProfile));
            Assert.Throws<InvalidOperationException>(() => new RestJsonTargetAdapter(changedProfile, approval, CreateLimits(), CreateTransport(), new HttpClient(new FakeHandler((r, c) => Task.FromResult(JsonResponse("{}")))), new StubCredentialProvider("token")));

            RestJsonProfile readOnly = CreateProfile(RestJsonPagingKind.None, null);
            Assert.Throws<InvalidOperationException>(() => new RestJsonTargetAdapter(readOnly, approval, CreateLimits(), CreateTransport(), new HttpClient(new FakeHandler((r, c) => Task.FromResult(JsonResponse("{}")))), new StubCredentialProvider("token")));
        }

        /// <summary>Proves POST is not retried when the outcome is unknown and a lost response after commit is reconciled by readback.</summary>
        [Fact]
        public async Task Target_LostResponseAfterCommit_IsUnknownThenReconciledByEngine()
        {
            RestJsonProfile profile = CreateWriteProfile(RestJsonWriteMethod.Put, RestJsonWriteMethod.Post);
            SyntheticTargetServer server = new SyntheticTargetServer { DropResponseAfterCommit = true };
            FakeHandler handler = new FakeHandler(server.HandleAsync);
            RestJsonTargetAdapter target = new RestJsonTargetAdapter(profile, new RestJsonWriteApproval(profile.ComputeHash(), DateTimeOffset.UtcNow), CreateLimits(), CreateTransport(), new HttpClient(handler), new StubCredentialProvider("s3cr3t-token"));

            WriteReceipt receipt = await target.WriteAsync("1", new JsonObject { ["id"] = "1", ["name"] = "Alice" }, ApplyMode.Insert, CancellationToken.None);
            Assert.Equal(WriteStatus.UnknownOutcome, receipt.Status);
            Assert.Single(handler.Requests);
            Assert.Single(server.Records);

            JsonObject? found = await target.FindByKeyAsync("1", CancellationToken.None);
            Assert.NotNull(found);
            Assert.Equal("Alice", found["name"]!.GetValue<string>());
        }

        /// <summary>Proves a lost response after commit is reconciled by the engine readback and never retried.</summary>
        [Fact]
        public async Task Engine_WithRestTarget_ReconcilesLostResponse()
        {
            var scenario = CreateLostResponseTarget();
            RestJsonTargetAdapter target = scenario.Target;
            SyntheticTargetServer server = scenario.Server;
            FakeHandler handler = scenario.Handler;
            RestSourceFixture source = CreateLostResponseSource();
            MigrationPlan plan = CreatePlan();

            RunSummary summary = await RunLostResponseMigration(plan, source, target);

            Assert.Equal(1, summary.Written);
            Assert.Equal(0, summary.Unresolved);
            Assert.Equal("reconciled-after-unknown", summary.Rows[0].ReasonCode);
            Assert.Single(server.Records);
            Assert.Equal(1, handler.Requests.Count(r => string.Equals(r.Method.Method, "PUT", StringComparison.Ordinal)));
        }

        private static (RestJsonTargetAdapter Target, SyntheticTargetServer Server, FakeHandler Handler) CreateLostResponseTarget()
        {
            RestJsonProfile profile = CreateWriteProfile(RestJsonWriteMethod.Put, RestJsonWriteMethod.Put);
            SyntheticTargetServer server = new SyntheticTargetServer { DropResponseAfterCommit = true };
            FakeHandler handler = new FakeHandler(server.HandleAsync);
            RestJsonTargetAdapter target = new RestJsonTargetAdapter(profile, new RestJsonWriteApproval(profile.ComputeHash(), DateTimeOffset.UtcNow), CreateLimits(), CreateTransport(), new HttpClient(handler), new StubCredentialProvider("s3cr3t-token"));
            return (target, server, handler);
        }

        private static RestSourceFixture CreateLostResponseSource()
        {
            List<SourceRecord> rows = new List<SourceRecord> { new SourceRecord("1", new JsonObject { ["id"] = "1", ["name"] = "Alice" }) };
            return new RestSourceFixture(rows);
        }

        private static Task<RunSummary> RunLostResponseMigration(MigrationPlan plan, RestSourceFixture source, RestJsonTargetAdapter target)
        {
            return new MigrationEngine(new InMemoryCheckpointStore()).RunAsync(plan, source, target, new MigrationRunOptions(false, false, "fp:1", plan.ComputePlanHash()), CancellationToken.None);
        }

        /// <summary>Proves a 503 on a POST write is treated as unknown, never retried, and carries no secret in the message.</summary>
        [Fact]
        public async Task Target_PostUncertainOutcome_NotRetried_NoSecretLeak()
        {
            RestJsonProfile profile = new RestJsonProfile(WriteSpec(RestJsonWriteMethod.Put, RestJsonWriteMethod.Post));
            FakeHandler handler = new FakeHandler((request, ct) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));
            RestJsonTargetAdapter target = new RestJsonTargetAdapter(profile, new RestJsonWriteApproval(profile.ComputeHash(), DateTimeOffset.UtcNow), CreateLimits(), CreateTransport(), new HttpClient(handler), new StubCredentialProvider("s3cr3t-token"));

            WriteReceipt receipt = await target.WriteAsync("7", new JsonObject { ["id"] = "7", ["name"] = "N" }, ApplyMode.Insert, CancellationToken.None);
            Assert.Equal(WriteStatus.UnknownOutcome, receipt.Status);
            Assert.Single(handler.Requests);
            Assert.False(receipt.Message.Contains("s3cr3t", StringComparison.Ordinal));
        }

        /// <summary>Proves a 429 on a write is retried with the same idempotency key up to the retry bound.</summary>
        [Fact]
        public async Task Target_429Retried_WithSameIdempotencyKey()
        {
            RestJsonProfile profile = new RestJsonProfile(WriteSpec(RestJsonWriteMethod.Put, RestJsonWriteMethod.Post));
            int calls = 0;
            List<string> keys = new List<string>();
            FakeHandler handler = new FakeHandler((request, ct) =>
            {
                calls++;
                keys.Add(request.Headers.GetValues("Idempotency-Key").First());
                if (calls == 1)
                {
                    HttpResponseMessage limited = new HttpResponseMessage((HttpStatusCode)429);
                    limited.Headers.TryAddWithoutValidation("Retry-After", "1");
                    return Task.FromResult(limited);
                }

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created));
            });
            FakeTimeProvider clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            RestJsonTransportOptions transport = new RestJsonTransportOptions(false, Resolver, (delay, ct) =>
            {
                clock.Advance(delay);
                return Task.CompletedTask;
            }, clock);
            RestJsonTargetAdapter target = new RestJsonTargetAdapter(profile, new RestJsonWriteApproval(profile.ComputeHash(), DateTimeOffset.UtcNow), CreateLimits(), transport, new HttpClient(handler), new StubCredentialProvider("token"));

            WriteReceipt receipt = await target.WriteAsync("7", new JsonObject { ["id"] = "7", ["name"] = "N" }, ApplyMode.Insert, CancellationToken.None);
            Assert.Equal(WriteStatus.Applied, receipt.Status);
            Assert.Equal(2, calls);
            Assert.Equal(keys[0], keys[1]);
            Assert.Equal(1, target.Stats.Retries);
        }

        private static Task<IReadOnlyList<IPAddress>> Resolver(string host, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<IPAddress>>(new[] { PublicAddress });
        }

        private static RestJsonTransportOptions CreateTransport()
        {
            return new RestJsonTransportOptions(false, Resolver, (delay, ct) => Task.CompletedTask, TimeProvider.System);
        }

        private static RestJsonLimits CreateLimits()
        {
            return new RestJsonLimits(10, 100, 100000, TimeSpan.FromSeconds(5), new RestJsonRetryPolicy(2, TimeSpan.FromMilliseconds(100), TimeSpan.FromSeconds(5)), new RestJsonRateQuota(1000, TimeSpan.FromMinutes(1)));
        }

        private static RestJsonProfile CreateProfile(RestJsonPagingKind kind, RestJsonWriteSpec? write)
        {
            RestJsonProfileSpec spec = BaseSpec(kind);
            spec.Write = write;
            return new RestJsonProfile(spec);
        }

        private static RestJsonProfileSpec BaseSpec(RestJsonPagingKind kind)
        {
            RestJsonProfileSpec spec = new RestJsonProfileSpec();
            spec.ProfileVersion = RestJsonProfile.SupportedProfileVersion;
            spec.Name = "contacts-api";
            spec.BaseUrl = "https://api.example.com/api/";
            spec.SourcePath = "v1/contacts";
            spec.KeyFieldPath = "id";
            spec.RecordPath = "data.items";
            spec.Schema = new DataSchema("contacts", new[]
            {
                new FieldSchema("id", FieldType.String, true, null),
                new FieldSchema("name", FieldType.String, false, null)
            });
            spec.Query = new Dictionary<string, string> { { "view", "full" } };
            spec.Auth = new RestJsonAuthSpec { Credential = new CredentialRef("vault", "contacts-read"), HeaderName = "Authorization", Scheme = "Bearer" };
            if (kind == RestJsonPagingKind.Cursor)
            {
                spec.Paging = new RestJsonPagingSpec { Kind = kind, CursorParameter = "cursor", CursorPath = "next_cursor" };
            }
            else if (kind == RestJsonPagingKind.NextLink)
            {
                spec.Paging = new RestJsonPagingSpec { Kind = kind, NextLinkPath = "next" };
            }
            else if (kind == RestJsonPagingKind.Page)
            {
                spec.Paging = new RestJsonPagingSpec { Kind = kind, PageParameter = "page", PageStart = 1, PageSizeParameter = "limit", PageSize = 2 };
            }
            else if (kind == RestJsonPagingKind.Offset)
            {
                spec.Paging = new RestJsonPagingSpec { Kind = kind, OffsetParameter = "offset", OffsetStart = 0, OffsetStep = 2, PageSizeParameter = "limit", PageSize = 2 };
            }
            else
            {
                spec.Paging = new RestJsonPagingSpec { Kind = kind };
            }

            return spec;
        }

        private static RestJsonProfileSpec WriteSpec(RestJsonWriteMethod upsertMethod, RestJsonWriteMethod insertMethod)
        {
            RestJsonProfileSpec spec = BaseSpec(RestJsonPagingKind.None);
            spec.Write = new RestJsonWriteSpec
            {
                InsertMethod = insertMethod,
                UpsertMethod = upsertMethod,
                WritePathTemplate = "v1/contacts/{id}",
                FindPathTemplate = "v1/contacts/{id}",
                AllowedFields = new[] { "id", "name" },
                IdempotencyHeader = "Idempotency-Key"
            };
            return spec;
        }

        private static RestJsonProfile CreateWriteProfile(RestJsonWriteMethod upsertMethod, RestJsonWriteMethod insertMethod)
        {
            return new RestJsonProfile(WriteSpec(upsertMethod, insertMethod));
        }

        private static MigrationPlan CreatePlan()
        {
            return new MigrationPlan(new MigrationPlanSpec
            {
                PlanVersion = "1.0",
                Name = "contacts-rest",
                SourceSchemaName = "contacts",
                TargetSchemaName = "contacts",
                SourceKeyField = "id",
                TargetKeyField = "id",
                ApplyMode = ApplyMode.Insert,
                DuplicatePolicy = DuplicatePolicy.Error,
                BatchSize = 10,
                Mappings = new[] { AnointedAutomation.DataMapper.FieldMapping.Create("id", "id").Required(), AnointedAutomation.DataMapper.FieldMapping.Create("name", "name") },
                TargetSchema = new[]
                {
                    new FieldSchema("id", FieldType.String, true, null),
                    new FieldSchema("name", FieldType.String, false, null)
                }
            });
        }

        private static string HandlerId(HttpRequestMessage request)
        {
            return request.RequestUri!.Query.Contains("cursor=", StringComparison.Ordinal) ? "2" : "1";
        }

        private static HttpResponseMessage JsonResponse(string json)
        {
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }

        private sealed class FakeHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder;

            public FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
            {
                this.responder = responder;
            }

            public List<HttpRequestMessage> Requests { get; } = new List<HttpRequestMessage>();

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests.Add(request);
                return responder(request, cancellationToken);
            }
        }

        private sealed class StubCredentialProvider : ICredentialProvider
        {
            private readonly string[] secrets;
            private int index;

            public StubCredentialProvider(string secret)
                : this(new[] { secret })
            {
            }

            public StubCredentialProvider(string[] secrets)
            {
                this.secrets = secrets;
            }

            public int ResolveCalls { get; private set; }

            public string ProviderId
            {
                get { return "vault"; }
            }

            public Task<string> ResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
            {
                ResolveCalls++;
                string secret = secrets[Math.Min(index, secrets.Length - 1)];
                index++;
                return Task.FromResult(secret);
            }

            public ValueTask<(bool success, string? secret)> TryResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
            {
                return new ValueTask<(bool, string?)>((true, secrets[0]));
            }
        }

        private sealed class FakeTimeProvider : TimeProvider
        {
            private DateTimeOffset now;

            public FakeTimeProvider(DateTimeOffset now)
            {
                this.now = now;
            }

            public void Advance(TimeSpan delta)
            {
                now = now.Add(delta);
            }

            public override DateTimeOffset GetUtcNow()
            {
                return now;
            }
        }

        private sealed class SyntheticTargetServer
        {
            public Dictionary<string, JsonObject> Records { get; } = new Dictionary<string, JsonObject>(StringComparer.Ordinal);

            public bool DropResponseAfterCommit { get; set; }

            public async Task<HttpResponseMessage> HandleAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string key = request.RequestUri!.Segments[request.RequestUri.Segments.Length - 1].Trim('/');
                if (string.Equals(request.Method.Method, "GET", StringComparison.Ordinal))
                {
                    if (!Records.TryGetValue(key, out JsonObject? existing))
                    {
                        return new HttpResponseMessage(HttpStatusCode.NotFound);
                    }

                    JsonObject wrapper = new JsonObject();
                    JsonArray items = new JsonArray();
                    items.Add(existing.DeepClone());
                    wrapper["data"] = new JsonObject { ["items"] = items };
                    return JsonResponse(wrapper.ToJsonString());
                }

                string body = await request.Content!.ReadAsStringAsync(cancellationToken);
                JsonObject record = JsonNode.Parse(body)!.AsObject();
                Records[key] = (JsonObject)record.DeepClone();
                if (DropResponseAfterCommit)
                {
                    throw new HttpRequestException("connection dropped after commit");
                }

                return new HttpResponseMessage(HttpStatusCode.OK);
            }
        }

        private sealed class RestSourceFixture : ISourceAdapter
        {
            private readonly IReadOnlyList<SourceRecord> rows;

            public RestSourceFixture(IReadOnlyList<SourceRecord> rows)
            {
                this.rows = rows;
            }

            public ProviderCapabilities Capabilities
            {
                get { return new ProviderCapabilities(true, false, false, false, false); }
            }

            public string Name
            {
                get { return "fixture"; }
            }

            public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(new DataSchema("contacts", new[]
                {
                    new FieldSchema("id", FieldType.String, true, null),
                    new FieldSchema("name", FieldType.String, false, null)
                }));
            }

            public Task<string> GetFingerprintAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult("fp:" + rows.Count);
            }

            public async IAsyncEnumerable<SourceRecord> ReadAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
            {
                await Task.CompletedTask;
                for (int i = 0; i < rows.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    yield return rows[i];
                }
            }
        }
    }
}
