// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnointedAutomation.DataMapper;
using AnointedAutomation.Logging;
using AnointedAutomation.RulesEngine;

namespace AnointedAutomation.ETL
{

    /// <summary>A compiled filter condition that evaluates a RulesEngine rule against typed row facts.</summary>
    internal sealed class CompiledCondition
    {
        private int nextId;
        private readonly Rule rule;
        private readonly DataSchema schema;

        private CompiledCondition(DataSchema schema, Rule rule)
        {
            this.schema = schema;
            this.rule = rule;
        }

        public static CompiledCondition Compile(ConditionSpec spec, DataSchema schema, string stepName)
        {
            CompiledCondition compiler = new CompiledCondition(schema, new Rule("condition", new NullCheck("placeholder", "placeholder")));
            RuleExpression expression = compiler.CompileNode(spec, stepName);
            return new CompiledCondition(schema, new Rule("condition", expression));
        }

        public RuleResult Evaluate(JsonObject row)
        {
            Dictionary<string, object?> facts = new Dictionary<string, object?>(StringComparer.Ordinal);
            for (int index = 0; index < schema.Fields.Count; index++)
            {
                FieldSchema field = schema.Fields[index];
                JsonNode? node;
                if (!row.TryGetPropertyValue(field.Name, out node))
                {
                    continue;
                }

                facts[field.Name] = TransformationValues.LenientFactValue(node, field);
            }

            return RuleEvaluator.Evaluate(rule, new FactSet(facts));
        }

        private RuleExpression CompileNode(ConditionSpec spec, string stepName)
        {
            nextId++;
            string id = "e" + nextId.ToString(CultureInfo.InvariantCulture);
            switch (spec.Kind)
            {
                case ConditionNodeKind.Comparison:
                    return CompileComparison(spec, id, stepName);
                case ConditionNodeKind.NullCheck:
                    TransformationValues.RequireField(schema, spec.FactField!, stepName);
                    return new NullCheck(id, spec.FactField!);
                case ConditionNodeKind.Not:
                    return new Not(id, CompileNode(spec.Children![0], stepName));
                case ConditionNodeKind.All:
                    return new AllOf(id, CompileChildren(spec, stepName));
                case ConditionNodeKind.Any:
                    return new AnyOf(id, CompileChildren(spec, stepName));
                default:
                    throw new TransformationException("Step '" + stepName + "' has an unsupported condition node kind " + spec.Kind + ".");
            }
        }

        private IReadOnlyList<RuleExpression> CompileChildren(ConditionSpec spec, string stepName)
        {
            List<RuleExpression> children = new List<RuleExpression>();
            for (int index = 0; index < spec.Children!.Count; index++)
            {
                children.Add(CompileNode(spec.Children[index], stepName));
            }

            return children;
        }

        private RuleExpression CompileComparison(ConditionSpec spec, string id, string stepName)
        {
            FieldSchema field = TransformationValues.RequireField(schema, spec.FactField!, stepName);
            if (spec.Value == null)
            {
                throw new TransformationException("Step '" + stepName + "' comparison on field '" + field.Name + "' has no value.");
            }

            object value = TransformationValues.ConditionValue(spec.Value, field, stepName);
            return new Comparison(id, field.Name, spec.Operator!.Value, value);
        }
    }
}
