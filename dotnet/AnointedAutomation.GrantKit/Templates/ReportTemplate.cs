// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>
    /// A funder report template: named sections of fields, in the order the funder asks for them. Field ids are
    /// unique across the whole template, so a finding always names one field.
    /// </summary>
    public sealed class ReportTemplate
    {
        /// <summary>Creates a report template.</summary>
        /// <param name="Id">The stable template id, matching <c>^[a-z0-9][a-z0-9-]{0,63}$</c>.</param>
        /// <param name="Name">The template name. Not blank.</param>
        /// <param name="schemaVersion">The format version. Only 1 is supported.</param>
        /// <param name="Sections">The sections, at least one, with unique field ids.</param>
        /// <exception cref="ArgumentException">An id, name, version, section or field rule is broken.</exception>
        public ReportTemplate(string Id, string Name, int schemaVersion, IReadOnlyList<TemplateSection> Sections)
        {
            if (Id == null)
            {
                throw new ArgumentNullException(nameof(Id));
            }
            if (!IdRules.IsValid(Id))
            {
                throw new ArgumentException(
                    "Template id '" + Id + "' must match " + IdRules.Pattern + ".",
                    nameof(Id));
            }
            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new ArgumentException("A report template needs a name.", nameof(Name));
            }
            if (schemaVersion != 1)
            {
                throw new ArgumentException(
                    "A report template needs schema version 1, not " + schemaVersion + ".",
                    nameof(schemaVersion));
            }
            if (Sections == null)
            {
                throw new ArgumentNullException(nameof(Sections));
            }
            if (Sections.Count == 0)
            {
                throw new ArgumentException("A report template needs at least one section.", nameof(Sections));
            }

            List<TemplateSection> copy = new List<TemplateSection>(Sections.Count);
            HashSet<string> fieldIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < Sections.Count; i++)
            {
                TemplateSection section = Sections[i];
                if (section == null)
                {
                    throw new ArgumentException("A template section must not be null.", nameof(Sections));
                }
                for (int j = 0; j < section.Fields.Count; j++)
                {
                    string fieldId = section.Fields[j].Id;
                    if (!fieldIds.Add(fieldId))
                    {
                        throw new ArgumentException(
                            "Template field id '" + fieldId + "' appears in more than one place.",
                            nameof(Sections));
                    }
                }
                copy.Add(section);
            }

            this.Id = Id;
            this.Name = Name;
            this.schemaVersion = schemaVersion;
            this.Sections = copy.AsReadOnly();
        }

        /// <summary>The stable template id.</summary>
        public string Id { get; }

        /// <summary>The template name.</summary>
        public string Name { get; }

        /// <summary>The format version, always 1.</summary>
        public int schemaVersion { get; }

        /// <summary>The sections, in funder order.</summary>
        public IReadOnlyList<TemplateSection> Sections { get; }

        /// <summary>
        /// Writes the template as JSON in a fixed order. The same input gives the same bytes on every run.
        /// </summary>
        /// <returns>The JSON text, with LF line endings.</returns>
        public string ToJson()
        {
            JsonWriterOptions options = new JsonWriterOptions
            {
                Indented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                NewLine = "\n",
            };
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, options))
                {
                    writer.WriteStartObject();
                    writer.WriteString("id", Id);
                    writer.WriteString("name", Name);
                    writer.WriteNumber("schemaVersion", schemaVersion);
                    writer.WriteStartArray("sections");
                    for (int i = 0; i < Sections.Count; i++)
                    {
                        WriteSection(writer, Sections[i]);
                    }
                    writer.WriteEndArray();
                    writer.WriteEndObject();
                }
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        private static void WriteSection(Utf8JsonWriter writer, TemplateSection section)
        {
            writer.WriteStartObject();
            writer.WriteString("id", section.Id);
            writer.WriteString("title", section.Title);
            writer.WriteStartArray("fields");
            for (int i = 0; i < section.Fields.Count; i++)
            {
                WriteField(writer, section.Fields[i]);
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        private static void WriteField(Utf8JsonWriter writer, TemplateField field)
        {
            writer.WriteStartObject();
            writer.WriteString("id", field.Id);
            writer.WriteString("label", field.Label);
            writer.WriteString("type", EnumName.Of(field.type));
            writer.WriteBoolean("required", field.required);
            if (field.SourcePath == null)
            {
                writer.WriteNull("sourcePath");
            }
            else
            {
                writer.WriteString("sourcePath", field.SourcePath);
            }
            if (field.BankTag == null)
            {
                writer.WriteNull("bankTag");
            }
            else
            {
                writer.WriteString("bankTag", field.BankTag);
            }
            if (field.Transform == null)
            {
                writer.WriteNull("transform");
            }
            else
            {
                writer.WriteString("transform", field.Transform);
            }
            if (field.Limit == null)
            {
                writer.WriteNull("limit");
            }
            else
            {
                writer.WriteStartObject("limit");
                writer.WriteNumber("max", field.Limit.max);
                writer.WriteString("unit", EnumName.Of(field.Limit.unit));
                writer.WriteEndObject();
            }
            writer.WriteEndObject();
        }
    }

    /// <summary>Writes enum values as stable lower-case JSON names.</summary>
    internal static class EnumName
    {
        /// <summary>Writes a field type as its lower-case name.</summary>
        /// <param name="value">The value to write.</param>
        /// <returns>The lower-case name.</returns>
        internal static string Of(FieldType value)
        {
            return value.ToString().ToLowerInvariant();
        }

        /// <summary>Writes a limit unit as its lower-case name.</summary>
        /// <param name="value">The value to write.</param>
        /// <returns>The lower-case name.</returns>
        internal static string Of(LimitUnit value)
        {
            return value.ToString().ToLowerInvariant();
        }
    }
}
