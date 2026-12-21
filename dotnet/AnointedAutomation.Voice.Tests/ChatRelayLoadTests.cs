// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Voice;
using AnointedAutomation.Voice.Chat;
using Xunit;
using Xunit.Abstractions;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>Proves the relay fans out 10,000 envelopes to 200 connected devices within thirty seconds.</summary>
    public sealed class ChatRelayLoadTests : IAsyncLifetime
    {
        private const int DeviceCount = 200;
        private const int SendsPerDevice = 50;
        private static readonly X509Certificate2 Certificate = ChatTestSupport.CreateEcdsaCertificate();
        private static readonly RemoteCertificateValidationCallback Pin = ChatTestSupport.Pin(Certificate);
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
        private static readonly byte[] TokenSecret = Encoding.UTF8.GetBytes("chat-load-token-secret-0123456789abcdef");
        private readonly VoiceTokenIssuer _issuer = new VoiceTokenIssuer(TokenSecret);
        private readonly ChatRelayOptions _options;
        private readonly ITestOutputHelper _output;
        private readonly ChatRelayServer _server;

        public ChatRelayLoadTests(ITestOutputHelper output)
        {
            _output = output;
            _options = new ChatRelayOptions();
            _options.Port = 0;
            _options.PreAuthTimeout = TimeSpan.FromSeconds(10);
            _options.IdleTimeout = TimeSpan.FromSeconds(60);
            _options.WriteTimeout = TimeSpan.FromSeconds(10);
            _options.MaxConnections = 1000;
            _options.MaxConnectionsPerAddress = 500;
            _options.SendsPerSecond = 1000;
            _options.SendBurst = 1000;
            _options.FrankingServerKey = ChatTestSupport.Fill(0x66, 32);
            _server = new ChatRelayServer(_options, Certificate, new VoiceTokenValidator(TokenSecret), new InMemoryChatStore(_options));
            _server.Start();
        }

        public async Task DisposeAsync()
        {
            await _server.StopAsync();
            _server.Dispose();
        }

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        /// <summary>Proves 200 devices each sending 50 envelopes deliver all 10,000 exactly once within thirty seconds.</summary>
        [Fact]
        [Trait("Category", "Load")]
        public async Task TwoHundredDevicesFiftySendsEach_DeliverTenThousandExactlyOnceWithinThirtySeconds()
        {
            // Arrange
            ChatTestClient[] clients = new ChatTestClient[DeviceCount];
            Stopwatch setup = Stopwatch.StartNew();
            try
            {
                Task<ChatTestClient>[] connects = new Task<ChatTestClient>[DeviceCount];
                for (int index = 0; index < DeviceCount; index++)
                {
                    string token = _issuer.Issue("load-user-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture), Device(index), DateTimeOffset.UtcNow, TimeSpan.FromMinutes(5));
                    connects[index] = ChatTestClient.ConnectAsync(_server.LocalPort, token, Pin, Timeout);
                }

                ChatTestClient[] connected = await Task.WhenAll(connects);
                for (int index = 0; index < DeviceCount; index++)
                {
                    clients[index] = connected[index];
                    await connected[index].SendAsync(ChatFrameType.PublishBundle, ChatTestSupport.BundlePayload((byte)(index + 1), 0), Timeout);
                    ChatFrame result = await connected[index].ReceiveAsync(Timeout);
                    Assert.Equal(ChatStatus.Ok, (ChatStatus)result.Payload[0]);
                }

                _output.WriteLine("Connected " + DeviceCount.ToString(System.Globalization.CultureInfo.InvariantCulture) + " devices in "
                    + setup.Elapsed.TotalSeconds.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " seconds.");
                Stopwatch stopwatch = Stopwatch.StartNew();

                // Act
                int[][] targets = new int[DeviceCount][];
                int[] expected = new int[DeviceCount];
                for (int index = 0; index < DeviceCount; index++)
                {
                    Random random = new Random(index);
                    targets[index] = new int[SendsPerDevice];
                    for (int sequence = 0; sequence < SendsPerDevice; sequence++)
                    {
                        int target = random.Next(DeviceCount);
                        targets[index][sequence] = target;
                        expected[target]++;
                    }
                }

                Task<List<string>>[] runs = new Task<List<string>>[DeviceCount];
                for (int index = 0; index < DeviceCount; index++)
                {
                    runs[index] = RunClientAsync(clients[index], index, targets[index], expected[index]);
                }

                List<string>[] delivered = await Task.WhenAll(runs);
                stopwatch.Stop();

                HashSet<string> unique = new HashSet<string>(StringComparer.Ordinal);
                int total = 0;
                foreach (List<string> ids in delivered)
                {
                    total += ids.Count;
                    foreach (string id in ids)
                    {
                        unique.Add(id);
                    }
                }

                _output.WriteLine("Delivered " + total.ToString(System.Globalization.CultureInfo.InvariantCulture) + " envelopes in "
                    + stopwatch.Elapsed.TotalSeconds.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " seconds.");

                // Assert
                Assert.Equal(DeviceCount * SendsPerDevice, total);
                Assert.Equal(DeviceCount * SendsPerDevice, unique.Count);
                Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(30), "The load run took " + stopwatch.Elapsed.ToString());
            }
            finally
            {
                foreach (ChatTestClient client in clients)
                {
                    if (client != null)
                    {
                        await client.DisposeAsync();
                    }
                }
            }
        }

        private static string Device(int index)
        {
            return "device-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private static byte[] MessageId(int sender, int sequence)
        {
            byte[] id = new byte[16];
            id[0] = (byte)sender;
            id[1] = (byte)(sender >> 8);
            id[2] = (byte)sequence;
            id[3] = (byte)(sequence >> 8);
            return id;
        }

        private static async Task<List<string>> RunClientAsync(ChatTestClient client, int index, int[] targets, int expectedDeliveries)
        {
            for (int sequence = 0; sequence < SendsPerDevice; sequence++)
            {
                byte[] envelope = new byte[] { (byte)index, (byte)sequence, 0x5A };
                byte[] payload = ChatTestSupport.SendPayload(MessageId(index, sequence), ChatTestSupport.Fill(0x44, 32), new[] { Device(targets[sequence]) }, envelope);
                await client.SendAsync(ChatFrameType.Send, payload, Timeout).ConfigureAwait(false);
            }

            List<string> receivedIds = new List<string>(expectedDeliveries);
            int sendResults = 0;
            while (receivedIds.Count < expectedDeliveries || sendResults < SendsPerDevice)
            {
                ChatFrame frame = await client.ReceiveAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);

                if (frame.Type == ChatFrameType.Deliver)
                {
                    ChatQueuedMessage message = ChatTestSupport.ParseDeliver(frame.Payload);
                    receivedIds.Add(Convert.ToHexString(message.MessageId.Span));
                    continue;
                }

                if (frame.Type == ChatFrameType.SendResult)
                {
                    Assert.Equal(ChatStatus.Ok, (ChatStatus)frame.Payload[16]);
                    sendResults++;
                    continue;
                }

                Assert.Fail("Unexpected frame under load: " + frame.Type.ToString());
            }

            Assert.Equal(SendsPerDevice, sendResults);
            return receivedIds;
        }
    }
}
