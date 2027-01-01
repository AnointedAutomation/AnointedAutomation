// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.IO;
using System.Text.Json;
using AnointedAutomation.Logging;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// The settings of <c>fill</c>, read from a JSON file in which every key is required.
    /// </summary>
    public sealed class DocFillConfig
    {
        /// <summary>
        /// Gets where the answers are cached.
        /// </summary>
        public required string CachePath { get; init; }

        /// <summary>
        /// Gets how many attempts one call may take.
        /// </summary>
        public required int MaxAttempts { get; init; }

        /// <summary>
        /// Gets how many calls one run may plan.
        /// </summary>
        public required int MaxCallsPerRun { get; init; }

        /// <summary>
        /// Gets the longest prompt of one call, in characters.
        /// </summary>
        public required int MaxInputCharsPerCall { get; init; }

        /// <summary>
        /// Gets the most tokens one answer may take.
        /// </summary>
        public required int MaxTokens { get; init; }

        /// <summary>
        /// Gets the model id.
        /// </summary>
        public required string Model { get; init; }

        /// <summary>
        /// Gets where <c>--dry-run</c> writes its preview.
        /// </summary>
        public required string PreviewPath { get; init; }

        /// <summary>
        /// Gets the first delay between attempts.
        /// </summary>
        public required int RetryBaseDelayMilliseconds { get; init; }

        /// <summary>
        /// Gets how long one attempt may take.
        /// </summary>
        public required int TimeoutSeconds { get; init; }

        /// <summary>
        /// Reads the configuration file.
        /// </summary>
        /// <param name="path">The JSON file.</param>
        /// <returns>The settings.</returns>
        /// <exception cref="DocFillConfigException">The file cannot be read, or a key is missing or invalid; the message names it.</exception>
        public static DocFillConfig Load(string path)
        {
            using (JsonDocument document = Read(path))
            {
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    throw new DocFillConfigException("'" + path + "' is not a JSON object.");
                }

                return new DocFillConfig
                {
                    Model = Text(root, "model"),
                    MaxTokens = Positive(root, "maxTokens"),
                    TimeoutSeconds = Positive(root, "timeoutSeconds"),
                    MaxAttempts = Positive(root, "maxAttempts"),
                    RetryBaseDelayMilliseconds = Positive(root, "retryBaseDelayMilliseconds"),
                    MaxCallsPerRun = Positive(root, "maxCallsPerRun"),
                    MaxInputCharsPerCall = Positive(root, "maxInputCharsPerCall"),
                    CachePath = Text(root, "cachePath"),
                    PreviewPath = Text(root, "previewPath")
                };
            }
        }

        /// <summary>Gets a required whole number above zero.</summary>
        /// <param name="root">The configuration object.</param>
        /// <param name="key">The key.</param>
        /// <returns>The number.</returns>
        private static int Positive(JsonElement root, string key)
        {
            JsonElement value = Required(root, key);
            int number;
            if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out number) || number <= 0)
            {
                throw new DocFillConfigException("The configuration key '" + key + "' must be a whole number above zero.");
            }

            return number;
        }

        /// <summary>Parses the file.</summary>
        /// <param name="path">The file.</param>
        /// <returns>The document.</returns>
        private static JsonDocument Read(string path)
        {
            try
            {
                return JsonDocument.Parse(File.ReadAllText(path));
            }
            catch (IOException ex)
            {
                LogMessage.Warning("anointed-docfill: the configuration '" + path + "' cannot be read.", ex);
                throw new DocFillConfigException("The configuration '" + path + "' cannot be read.", ex);
            }
            catch (JsonException ex)
            {
                LogMessage.Warning("anointed-docfill: the configuration '" + path + "' is not JSON.", ex);
                throw new DocFillConfigException("The configuration '" + path + "' is not JSON.", ex);
            }
        }

        /// <summary>Gets a required key.</summary>
        /// <param name="root">The configuration object.</param>
        /// <param name="key">The key.</param>
        /// <returns>Its value.</returns>
        private static JsonElement Required(JsonElement root, string key)
        {
            JsonElement value;
            if (!root.TryGetProperty(key, out value))
            {
                throw new DocFillConfigException("The configuration is missing '" + key + "'.");
            }

            return value;
        }

        /// <summary>Gets a required text that is not blank.</summary>
        /// <param name="root">The configuration object.</param>
        /// <param name="key">The key.</param>
        /// <returns>The text.</returns>
        private static string Text(JsonElement root, string key)
        {
            JsonElement value = Required(root, key);
            string? text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new DocFillConfigException("The configuration key '" + key + "' must be a text that is not blank.");
            }

            return text;
        }
    }
}
