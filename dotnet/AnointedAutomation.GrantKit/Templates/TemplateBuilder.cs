// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.GrantKit.Mapping;

using static AnointedAutomation.Utility.Forms.FieldMessages;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>
    /// Turns a <see cref="TemplateNode"/> tree into a <see cref="ReportTemplate"/>. Every rule is checked here, before a
    /// model constructor runs, so the error names the cause and carries the file position.
    /// </summary>
    internal static class TemplateBuilder
    {

        private const string AaDuplicateLiteral1 = "schemaVersion";
        private const string AaDuplicateLiteral2 = "' must match ";
        private const string AaDuplicateLiteral3 = "Section '";

        private static readonly string[] FieldKeys =
        {
            "id",
            "label",
            "type",
            "required",
            "source",
            "bankTag",
            "transform",
            "limit",
        };

        private static readonly string[] LimitKeys = { "max", "unit" };

        private static readonly string[] SectionKeys = { "id", "title", "fields" };

        private static readonly string[] TemplateKeys = { AaDuplicateLiteral1, "id", "name", "sections" };

        /// <summary>Validates a template tree and builds the model.</summary>
        /// <param name="root">The root node of one template file. Not null.</param>
        /// <returns>The validated template.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="root"/> is null.</exception>
        /// <exception cref="GrantKitFormatException">The tree breaks a template rule.</exception>
        internal static ReportTemplate Build(TemplateNode root)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }
            RequireKind(root, TemplateNodeKind.Mapping, "The template");
            RequireKnownKeys(root, TemplateKeys, "template key");

            TemplateNode schemaNode = Require(root, AaDuplicateLiteral1, "The template needs schemaVersion.");
            int schemaVersion = Integer(schemaNode, AaDuplicateLiteral1);
            if (schemaVersion != 1)
            {
                throw Fail(
                    schemaNode,
                    "schemaVersion must be 1, not " + schemaVersion.ToString(CultureInfo.InvariantCulture) + ".");
            }

            TemplateNode idNode = Require(root, "id", "The template needs an id.");
            string id = Text(idNode, "The template id");
            if (!IdRules.IsValid(id))
            {
                throw Fail(idNode, "Template id '" + id + AaDuplicateLiteral2 + IdRules.DisplayPattern + ".");
            }

            TemplateNode nameNode = Require(root, "name", "The template needs a name.");
            string name = Text(nameNode, "The template name");

            TemplateNode sectionsNode = Require(root, "sections", "The template needs sections.");
            RequireKind(sectionsNode, TemplateNodeKind.Sequence, "The template sections");
            if (sectionsNode.Items.Count == 0)
            {
                throw Fail(sectionsNode, "The template needs at least one section.");
            }

            HashSet<string> fieldIds = new HashSet<string>(StringComparer.Ordinal);
            List<TemplateSection> sections = new List<TemplateSection>(sectionsNode.Items.Count);
            for (int i = 0; i < sectionsNode.Items.Count; i++)
            {
                sections.Add(BuildSection(sectionsNode.Items[i], fieldIds));
            }
            return new ReportTemplate(id, name, schemaVersion, sections);
        }

        private static bool Boolean(TemplateNode node, string what)
        {
            string value = Text(node, what);
            if (string.Equals(value, "true", StringComparison.Ordinal))
            {
                return true;
            }
            if (string.Equals(value, "false", StringComparison.Ordinal))
            {
                return false;
            }
            throw Fail(node, what + " must be true or false, not '" + value + "'.");
        }

        private static TemplateField BuildField(TemplateNode node, HashSet<string> fieldIds)
        {
            RequireKind(node, TemplateNodeKind.Mapping, "A template field");
            RequireKnownKeys(node, FieldKeys, "field key");

            TemplateNode idNode = Require(node, "id", "A template field needs an id.");
            string id = Text(idNode, "The field id");
            if (!IdRules.IsValid(id))
            {
                throw Fail(idNode, "Template field id '" + id + AaDuplicateLiteral2 + IdRules.DisplayPattern + ".");
            }
            if (!fieldIds.Add(id))
            {
                throw Fail(idNode, "Template field id '" + id + "' appears in more than one place.");
            }

            TemplateNode labelNode = Require(node, "label", FieldPrefix + id + "' needs a label.");
            string label = Text(labelNode, "The label of field '" + id + "'");

            TemplateNode typeNode = Require(node, "type", FieldPrefix + id + "' needs a type.");
            FieldType type = FieldTypeOf(typeNode, id);

            TemplateNode requiredNode = Require(node, "required", FieldPrefix + id + "' needs required; write true or false.");
            bool required = Boolean(requiredNode, FieldPrefix + id + "' required");

            (string? sourcePath, string? bankTag) = BuildSource(node, id);
            string? transform = BuildTransform(node, id, bankTag);

            Limit? limit = null;
            TemplateNode? limitNode = Present(node, "limit");
            if (limitNode != null)
            {
                limit = BuildLimit(limitNode, id);
            }
            return new TemplateField(id, label, type, required, (sourcePath, bankTag, transform), limit);
        }

        private static Limit BuildLimit(TemplateNode node, string fieldId)
        {
            RequireKind(node, TemplateNodeKind.Mapping, "The limit of field '" + fieldId + "'");
            RequireKnownKeys(node, LimitKeys, "limit key");

            TemplateNode maxNode = Require(node, "max", FieldPrefix + fieldId + "' limit needs max.");
            int max = Integer(maxNode, "The limit max");
            if (max < 1)
            {
                throw Fail(
                    maxNode,
                    "The limit max must be 1 or more, not " + max.ToString(CultureInfo.InvariantCulture) + ".");
            }

            TemplateNode unitNode = Require(node, "unit", FieldPrefix + fieldId + "' limit needs unit.");
            LimitUnit unit = UnitOf(unitNode, fieldId);
            return new Limit(max, unit);
        }

        private static TemplateSection BuildSection(TemplateNode node, HashSet<string> fieldIds)
        {
            RequireKind(node, TemplateNodeKind.Mapping, "A template section");
            RequireKnownKeys(node, SectionKeys, "section key");

            TemplateNode idNode = Require(node, "id", "A template section needs an id.");
            string id = Text(idNode, "The section id");
            if (!IdRules.IsValid(id))
            {
                throw Fail(idNode, "Template section id '" + id + AaDuplicateLiteral2 + IdRules.DisplayPattern + ".");
            }

            TemplateNode titleNode = Require(node, "title", AaDuplicateLiteral3 + id + "' needs a title.");
            string title = Text(titleNode, "The title of section '" + id + "'");

            TemplateNode fieldsNode = Require(node, "fields", AaDuplicateLiteral3 + id + "' needs fields.");
            RequireKind(fieldsNode, TemplateNodeKind.Sequence, "The fields of section '" + id + "'");
            if (fieldsNode.Items.Count == 0)
            {
                throw Fail(fieldsNode, AaDuplicateLiteral3 + id + "' needs at least one field.");
            }

            List<TemplateField> fields = new List<TemplateField>(fieldsNode.Items.Count);
            for (int i = 0; i < fieldsNode.Items.Count; i++)
            {
                fields.Add(BuildField(fieldsNode.Items[i], fieldIds));
            }
            return new TemplateSection(id, title, fields);
        }

        private static (string? Source, string? Tag) BuildSource(TemplateNode node, string id)
        {
            string? sourcePath = null;
            TemplateNode? sourceNode = Present(node, "source");
            if (sourceNode != null)
            {
                sourcePath = Text(sourceNode, FieldPrefix + id + "' source");
                DataPath? path;
                string? pathError;
                if (!DataPath.TryParse(sourcePath, out path, out pathError))
                {
                    throw Fail(
                        sourceNode,
                        FieldPrefix + id + "' source '" + sourcePath + "' is not a program data path: "
                            + pathError);
                }
            }

            string? bankTag = null;
            TemplateNode? tagNode = Present(node, "bankTag");
            if (tagNode != null)
            {
                bankTag = Text(tagNode, FieldPrefix + id + "' bankTag");
            }

            bool hasSource = sourcePath != null;
            bool hasTag = bankTag != null;
            if (hasSource && hasTag)
            {
                throw Fail(node, FieldPrefix + id + "' has both source and bankTag; keep exactly one.");
            }
            if (!hasSource && !hasTag)
            {
                throw Fail(node, FieldPrefix + id + "' has neither source nor bankTag; keep exactly one.");
            }
            return (sourcePath, bankTag);
        }

        private static string? BuildTransform(TemplateNode node, string id, string? bankTag)
        {
            string? transform = null;
            TemplateNode? transformNode = Present(node, "transform");
            if (transformNode != null)
            {
                transform = Text(transformNode, FieldPrefix + id + "' transform");
                if (bankTag != null)
                {
                    throw Fail(
                        transformNode,
                        FieldPrefix + id + "' has a transform with bankTag; a transform needs a source.");
                }
                TransformSpec? spec;
                string? transformError;
                if (!TransformRegistry.TryParse(transform, out spec, out transformError))
                {
                    throw Fail(
                        transformNode,
                        FieldPrefix + id + "' has transform '" + transform + "': " + transformError);
                }
            }
            return transform;
        }

        private static GrantKitFormatException Fail(TemplateNode node, string message)
        {
            return new GrantKitFormatException(message, node.line, node.column);
        }

        private static FieldType FieldTypeOf(TemplateNode node, string fieldId)
        {
            string value = Text(node, "The type of field '" + fieldId + "'");
            if (string.Equals(value, "text", StringComparison.Ordinal))
            {
                return FieldType.Text;
            }
            if (string.Equals(value, "number", StringComparison.Ordinal))
            {
                return FieldType.Number;
            }
            if (string.Equals(value, "date", StringComparison.Ordinal))
            {
                return FieldType.Date;
            }
            if (string.Equals(value, "list", StringComparison.Ordinal))
            {
                return FieldType.List;
            }
            if (string.Equals(value, "table", StringComparison.Ordinal))
            {
                return FieldType.Table;
            }
            throw Fail(node, "Unknown field type '" + value + "'; use text, number, date, list or table.");
        }

        private static int Integer(TemplateNode node, string what)
        {
            string value = Text(node, what);
            int number;
            bool parsed = int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number);
            if (!parsed)
            {
                throw Fail(node, what + " must be a whole number, not '" + value + "'.");
            }
            return number;
        }

        private static string KindName(TemplateNodeKind kind)
        {
            if (kind == TemplateNodeKind.Mapping)
            {
                return "a mapping";
            }
            if (kind == TemplateNodeKind.Sequence)
            {
                return "a sequence";
            }
            if (kind == TemplateNodeKind.Scalar)
            {
                return "one value";
            }
            return "nothing";
        }

        private static TemplateNode? Present(TemplateNode mapping, string key)
        {
            TemplateNode? node = TryGet(mapping, key);
            if (node == null)
            {
                return null;
            }
            if (node.kind == TemplateNodeKind.Scalar && node.Scalar == null)
            {
                return null;
            }
            return node;
        }

        private static TemplateNode Require(TemplateNode mapping, string key, string message)
        {
            TemplateNode? node = TryGet(mapping, key);
            if (node == null)
            {
                throw Fail(mapping, message);
            }
            return node;
        }

        private static void RequireKind(TemplateNode node, TemplateNodeKind kind, string what)
        {
            if (node.kind == kind)
            {
                return;
            }
            throw Fail(node, what + " must be " + KindName(kind) + ", not " + KindName(node.kind) + ".");
        }

        private static void RequireKnownKeys(TemplateNode mapping, string[] known, string what)
        {
            for (int i = 0; i < mapping.Entries.Count; i++)
            {
                string key = mapping.Entries[i].Key;
                bool found = false;
                for (int j = 0; j < known.Length; j++)
                {
                    if (string.Equals(key, known[j], StringComparison.Ordinal))
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    throw Fail(mapping.Entries[i].Value, "Unknown " + what + " '" + key + "'.");
                }
            }
        }

        private static string Text(TemplateNode node, string what)
        {
            RequireKind(node, TemplateNodeKind.Scalar, what);
            string? value = node.Scalar;
            if (value == null)
            {
                throw Fail(node, what + " must be a value, not null.");
            }
            if (value.Trim().Length == 0)
            {
                throw Fail(node, what + " must not be blank.");
            }
            return value;
        }

        private static TemplateNode? TryGet(TemplateNode mapping, string key)
        {
            for (int i = 0; i < mapping.Entries.Count; i++)
            {
                if (string.Equals(mapping.Entries[i].Key, key, StringComparison.Ordinal))
                {
                    return mapping.Entries[i].Value;
                }
            }
            return null;
        }

        private static LimitUnit UnitOf(TemplateNode node, string fieldId)
        {
            string value = Text(node, "The limit unit of field '" + fieldId + "'");
            if (string.Equals(value, "words", StringComparison.Ordinal))
            {
                return LimitUnit.Words;
            }
            if (string.Equals(value, "characters", StringComparison.Ordinal))
            {
                return LimitUnit.Characters;
            }
            throw Fail(node, "Unknown limit unit '" + value + "'; use words or characters.");
        }
    }
}
