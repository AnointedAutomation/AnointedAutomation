// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-11-28 Jesus is King ✝️
using System;
using System.Globalization;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;
using AnointedAutomation.Voice;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AnointedAutomation.Voice.Host
{
    /// <summary>
    /// Runnable voice server for Railway (TCP proxy to VOICE_TCP_PORT; HTTP health and metrics on PORT).
    /// Every setting is required: a missing variable stops startup with its name. No recording, no storage.
    /// </summary>
    public static class Program
    {
        /// <summary>Entry point.</summary>
        public static async Task Main(string[] args)
        {
            LogMessage.MessageSourceSetter = "AnointedVoice";
            LogMessage.LogAdded += (sender, e) =>
            {
                Console.Out.WriteLine(JsonSerializer.Serialize(new
                {
                    time = e.log.timeStamp.ToString("O", CultureInfo.InvariantCulture),
                    level = e.log.messageType.ToString(),
                    operation = e.log.localOperationName,
                    message = e.log.message,
                    // Ids only (connectionId, userId, roomId, reason, error, counts): the server never passes audio or tokens.
                    properties = e.log.structuredProperties,
                    exceptionType = e.log.exceptionType
                }));
            };

            int httpPort = RequireInt("PORT");
            VoiceServerOptions options = new VoiceServerOptions();
            options.Port = RequireInt("VOICE_TCP_PORT");
            byte[] tokenSecret = Encoding.UTF8.GetBytes(Require("VOICE_TOKEN_SECRET"));
            byte[] controlSecret = Encoding.UTF8.GetBytes(Require("VOICE_CONTROL_SECRET"));
            X509Certificate2 certificate = LoadCertificate(Require("VOICE_TLS_CERT_PEM"), Require("VOICE_TLS_KEY_PEM"));

            using (VoiceServer server = new VoiceServer(options, certificate, new VoiceTokenValidator(tokenSecret), controlSecret))
            {
                server.Start();

                WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
                builder.Logging.ClearProviders();
                builder.WebHost.UseUrls("http://0.0.0.0:" + httpPort.ToString(CultureInfo.InvariantCulture));
                WebApplication app = builder.Build();
                app.MapGet("/health", () => Results.Text("ok"));
                app.MapGet("/metrics", () => Results.Json(new
                {
                    connectionsAccepted = server.Metrics.ConnectionsAccepted,
                    connectionsActive = server.Metrics.ConnectionsActive,
                    authFailures = server.Metrics.AuthFailures,
                    framesIn = server.Metrics.FramesIn,
                    bytesIn = server.Metrics.BytesIn,
                    framesForwarded = server.Metrics.FramesForwarded,
                    framesDroppedQueue = server.Metrics.FramesDroppedQueue,
                    framesDroppedRate = server.Metrics.FramesDroppedRate,
                    controlCommands = server.Metrics.ControlCommands,
                    kicks = server.Metrics.Kicks,
                    invalidations = server.Metrics.Invalidations,
                    rooms = server.Registry.RoomCount
                }));
                await app.RunAsync().ConfigureAwait(false);
                await server.StopAsync().ConfigureAwait(false);
            }
        }

        private static string Require(string name)
        {
            string? value = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException("Missing required environment variable " + name + ".");
            }
            return value;
        }

        private static int RequireInt(string name)
        {
            int value;
            if (!int.TryParse(Require(name), NumberStyles.None, CultureInfo.InvariantCulture, out value) || value < 1 || value > 65535)
            {
                throw new InvalidOperationException("Environment variable " + name + " must be a port number.");
            }
            return value;
        }

        private static X509Certificate2 LoadCertificate(string certificatePem, string keyPem)
        {
            using (X509Certificate2 ephemeral = X509Certificate2.CreateFromPem(certificatePem, keyPem))
            {
                // SslStream on Windows needs a persisted key; a PKCS#12 round trip gives one on every platform.
                return X509CertificateLoader.LoadPkcs12(ephemeral.Export(X509ContentType.Pkcs12), null);
            }
        }
    }
}
