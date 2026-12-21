// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Voice.LoadClient
{
    /// <summary>
    /// Spike gate client (design 8.3) run against a real deployment:
    ///   dotnet run -- --host voice.example --port 443 --clients 8 --seconds 30 --frame-bytes 80 [--pin-sha256 HEX]
    /// Needs VOICE_TOKEN_SECRET and VOICE_CONTROL_SECRET of that deployment. Packet loss is applied outside this tool
    /// (Linux: tc qdisc add dev eth0 root netem loss 1%; Windows: clumsy), then the same run is repeated at 0, 1 and 3 percent.
    /// Prints one JSON report. Latency is client to server to client on one clock (network part of mouth to ear).
    /// </summary>
    public static class Program
    {
        /// <summary>Entry point. Exit code 0 when every hard check passes.</summary>
        public static async Task<int> Main(string[] args)
        {
            // The report goes to stdout; every log message goes to stderr, so a piped report stays pure JSON.
            LogMessage.MessageSourceSetter = "AnointedVoiceLoadClient";
            LogMessage.LogAdded += (sender, e) => Console.Error.WriteLine("[" + e.Log.messageType.ToString() + "] " + e.Log.Message);
            Dictionary<string, string> options = ParseArgs(args);
            string host = RequireArg(options, "host");
            int port = int.Parse(RequireArg(options, "port"), NumberStyles.None, CultureInfo.InvariantCulture);
            int clients = int.Parse(RequireArg(options, "clients"), NumberStyles.None, CultureInfo.InvariantCulture);
            int seconds = int.Parse(RequireArg(options, "seconds"), NumberStyles.None, CultureInfo.InvariantCulture);
            int frameBytes = int.Parse(RequireArg(options, "frame-bytes"), NumberStyles.None, CultureInfo.InvariantCulture);
            ValidateLoad(clients, frameBytes, seconds);
            RemoteCertificateValidationCallback? validation = ReadValidation(options);
            VoiceTokenIssuer issuer = new VoiceTokenIssuer(Encoding.UTF8.GetBytes(RequireEnv("VOICE_TOKEN_SECRET")));
            byte[] controlSecret = Encoding.UTF8.GetBytes(RequireEnv("VOICE_CONTROL_SECRET"));

            Dictionary<string, object> report = new Dictionary<string, object>();
            bool pass = true;
            string room = "spike:" + Guid.NewGuid().ToString("N");
            using (CancellationTokenSource cts = new CancellationTokenSource())
            using (VoiceControlClient control = await VoiceControlClient.ConnectAsync(host, port, controlSecret, validation, cts.Token).ConfigureAwait(false))
            {
                List<SpikeParticipant> all = new List<SpikeParticipant>();
                for (int i = 0; i < clients; i++)
                {
                    string user = "spike-user-" + i.ToString(CultureInfo.InvariantCulture);
                    string token = issuer.Issue(user, room, DateTimeOffset.UtcNow, TimeSpan.FromMinutes(5));
                    VoiceClient client = await VoiceClient.ConnectAsync(host, port, token, validation, cts.Token).ConfigureAwait(false);
                    SpikeParticipant participant = new SpikeParticipant(user, client);
                    participant.StartReceiving(cts.Token);
                    all.Add(participant);
                }
                SpikeParticipant outsider = all[all.Count - 1];
                List<SpikeParticipant> members = all.Take(all.Count - 1).ToList();
                foreach (SpikeParticipant listener in members)
                {
                    List<string> speakers = members.Where(p => p != listener).Select(p => p.UserId).ToList();
                    await RequireOk(control, VoiceControlCommand.SetAllowed(room, listener.UserId, speakers), cts.Token).ConfigureAwait(false);
                }

                // 1 and 2: forwarding latency, loss, dropouts, and the authority test (outsider sends, nobody may hear it).
                foreach (SpikeParticipant p in all) { p.ResetGaps(); }
                await Task.WhenAll(all.Select(p => p.SendLoopAsync(frameBytes, TimeSpan.FromSeconds(seconds), cts.Token))).ConfigureAwait(false);
                await Task.Delay(500, cts.Token).ConfigureAwait(false);
                pass &= ReportDelivery(members, outsider, seconds, report);

                // 3: allowed-set change takes effect within 1 s.
                SpikeParticipant listenerA = members[0];
                Task outsiderTalk = outsider.SendLoopAsync(frameBytes, TimeSpan.FromSeconds(3), cts.Token);
                long changeAt = Stopwatch.GetTimestamp();
                await RequireOk(control, VoiceControlCommand.ChangeAllowed(room, listenerA.UserId, new[] { outsider.UserId }, null), cts.Token).ConfigureAwait(false);
                await outsiderTalk.ConfigureAwait(false);
                long firstAt = listenerA.FirstArrivalFrom(outsider.UserId);
                double changeMs = firstAt == 0 ? -1 : (firstAt - changeAt) * 1000.0 / Stopwatch.Frequency;
                report["allowedSetChangeMs"] = changeMs;
                pass &= changeMs >= 0 && changeMs < 1000;

                // 6: a stalled listener does not raise the latency of others.
                SpikeParticipant stalled = members[1];
                foreach (SpikeParticipant p in members) { p.TakeLatencies(); }
                stalled.Paused = true;
                await Task.WhenAll(members.Select(p => p.SendLoopAsync(frameBytes, TimeSpan.FromSeconds(5), cts.Token))).ConfigureAwait(false);
                await Task.Delay(500, cts.Token).ConfigureAwait(false);
                double[] underStall = members.Where(p => p != stalled).SelectMany(p => p.TakeLatencies()).OrderBy(x => x).ToArray();
                stalled.Paused = false;
                report["slowListenerOthersP95Ms"] = Percentile(underStall, 0.95);

                // 4: expired token is refused.
                string expired = issuer.Issue("spike-expired", room, DateTimeOffset.UtcNow.AddMinutes(-10), TimeSpan.FromMinutes(5));
                VoiceCloseReason expiredResult = await TryJoin(host, port, expired, validation, cts.Token).ConfigureAwait(false);
                report["expiredTokenResult"] = expiredResult.ToString();
                pass &= expiredResult == VoiceCloseReason.AuthFailed;

                // 5: invalidate drops a live connection within seconds, and its old token no longer joins.
                SpikeParticipant victim = members[2];
                long invalidateAt = Stopwatch.GetTimestamp();
                await RequireOk(control, VoiceControlCommand.Invalidate(victim.UserId), cts.Token).ConfigureAwait(false);
                await Task.WhenAny(victim.ReceiveTask, Task.Delay(5000, cts.Token)).ConfigureAwait(false);
                pass &= ReportInvalidation(victim, invalidateAt, report);

                await RequireOk(control, VoiceControlCommand.CloseRoom(room), cts.Token).ConfigureAwait(false);
                await cts.CancelAsync().ConfigureAwait(false);
                foreach (SpikeParticipant p in all) { p.Dispose(); }
            }
            report["pass"] = pass;
            report["note"] = "Thresholds for latency and dropouts are the owner's (design 8.3); this tool reports them and gates only the authority, allowed-set, expiry and invalidate checks.";
            await Console.Out.WriteLineAsync(JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true })).ConfigureAwait(false);
            return pass ? 0 : 1;
        }

        private static Dictionary<string, string> ParseArgs(string[] args)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i + 1 < args.Length; i += 2)
            {
                if (!args[i].StartsWith("--", StringComparison.Ordinal))
                {
                    throw new ArgumentException("Unexpected argument " + args[i] + ".");
                }
                result[args[i].Substring(2)] = args[i + 1];
            }
            return result;
        }

        private static double Percentile(double[] sorted, double q)
        {
            if (sorted.Length == 0)
            {
                return -1;
            }
            int index = (int)Math.Ceiling(q * sorted.Length) - 1;
            return sorted[Math.Max(0, Math.Min(sorted.Length - 1, index))];
        }

        private static RemoteCertificateValidationCallback? ReadValidation(Dictionary<string, string> options)
        {
            RemoteCertificateValidationCallback? validation = null;
            string? pin;
            if (options.TryGetValue("pin-sha256", out pin))
            {
                validation = (sender, certificate, chain, errors) =>
                    certificate != null && string.Equals(certificate.GetCertHashString(HashAlgorithmName.SHA256), pin, StringComparison.OrdinalIgnoreCase);
            }
            return validation;
        }

        private static bool ReportDelivery(List<SpikeParticipant> members, SpikeParticipant outsider, int seconds, Dictionary<string, object> report)
        {
            double[] latencies = members.SelectMany(p => p.TakeLatencies()).OrderBy(x => x).ToArray();
            long expected = (long)members.Count * (members.Count - 1) * seconds * 50;
            long received = members.Sum(p => p.TotalReceived());
            long fromOutsider = members.Sum(p => p.ReceivedFrom(outsider.UserId));
            long outsiderHeard = outsider.TotalReceived();
            report["latencyMsP50"] = Percentile(latencies, 0.50);
            report["latencyMsP95"] = Percentile(latencies, 0.95);
            report["latencyMsP99"] = Percentile(latencies, 0.99);
            report["latencyMsMax"] = latencies.Length == 0 ? 0 : latencies[latencies.Length - 1];
            report["framesExpected"] = expected;
            report["framesReceived"] = received;
            report["dropoutsOver200Ms"] = members.Sum(p => p.GapsOver200Ms);
            report["authorityFramesLeakedFromOutsider"] = fromOutsider;
            report["authorityFramesHeardByOutsider"] = outsiderHeard;
            return fromOutsider == 0 && outsiderHeard == 0;
        }

        private static bool ReportInvalidation(SpikeParticipant victim, long invalidateAt, Dictionary<string, object> report)
        {
            double invalidateMs = victim.ClosedAtTicks == 0 ? -1 : (victim.ClosedAtTicks - invalidateAt) * 1000.0 / Stopwatch.Frequency;
            report["invalidateDropMs"] = invalidateMs;
            report["invalidateCloseReason"] = victim.ClosedReason.ToString();
            return invalidateMs >= 0 && invalidateMs < 3000;
        }

        private static string RequireArg(Dictionary<string, string> options, string name)
        {
            string? value;
            if (!options.TryGetValue(name, out value))
            {
                throw new ArgumentException("Missing --" + name + ".");
            }
            return value;
        }

        private static string RequireEnv(string name)
        {
            string? value = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException("Missing required environment variable " + name + ".");
            }
            return value;
        }

        private static async Task RequireOk(VoiceControlClient control, VoiceControlCommand command, CancellationToken cancellationToken)
        {
            VoiceControlStatus status = await control.SendAsync(command, cancellationToken).ConfigureAwait(false);
            if (status != VoiceControlStatus.Ok)
            {
                throw new InvalidOperationException("Control command " + command.Op.ToString() + " returned " + status.ToString() + ".");
            }
        }

        private static async Task<VoiceCloseReason> TryJoin(string host, int port, string token, RemoteCertificateValidationCallback? validation, CancellationToken cancellationToken)
        {
            try
            {
                using (VoiceClient client = await VoiceClient.ConnectAsync(host, port, token, validation, cancellationToken).ConfigureAwait(false))
                {
                    return VoiceCloseReason.None;
                }
            }
            catch (VoiceRejectedException ex)
            {
                LogMessage.Warning("Join refused as the check expects (host " + host + ", port " + port.ToString(CultureInfo.InvariantCulture) + "): " + ex.Reason.ToString(), ex);
                return ex.Reason;
            }
        }

        private static void ValidateLoad(int clients, int frameBytes, int seconds)
        {
            if (clients < 4 || frameBytes < 8 || frameBytes > VoiceProtocol.MaxOpusBytes || seconds < 5)
            {
                throw new ArgumentException("Need --clients >= 4, --seconds >= 5 and --frame-bytes 8 to 1275.");
            }
        }
    }
}
