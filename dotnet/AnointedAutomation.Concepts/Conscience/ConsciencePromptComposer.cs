// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using System.Text;
using AnointedAutomation.Concepts.Reasoning.Language;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// Turns one <see cref="ConscienceAction"/> into one deterministic prompt that asks the structured
    /// language model to answer both tenets and every charter facet in one reply, and holds the exact
    /// JSON schema that reply must match. The prompt id is the action key, so the same action always
    /// gets the same prompt.
    /// </summary>
    public static class ConsciencePromptComposer
    {
        /// <summary>
        /// The exact JSON schema the reply must match. <see cref="ConscienceReplyParser"/> enforces it.
        /// </summary>
        public const string ReplySchema =
            "{\n" +
            "  \"type\": \"object\",\n" +
            "  \"additionalProperties\": false,\n" +
            "  \"required\": [\"tenets\", \"facets\", \"affected\", \"certain\", \"uncertainty\", \"lovingAlternative\", \"summary\"],\n" +
            "  \"properties\": {\n" +
            "    \"tenets\": {\n" +
            "      \"type\": \"array\",\n" +
            "      \"minItems\": 2,\n" +
            "      \"maxItems\": 2,\n" +
            "      \"items\": {\n" +
            "        \"type\": \"object\",\n" +
            "        \"additionalProperties\": false,\n" +
            "        \"required\": [\"tenet\", \"upheld\", \"why\"],\n" +
            "        \"properties\": {\n" +
            "          \"tenet\": { \"enum\": [\"LoveGod\", \"LoveNeighbor\"] },\n" +
            "          \"upheld\": { \"type\": \"boolean\" },\n" +
            "          \"why\": { \"type\": \"string\", \"minLength\": 1 }\n" +
            "        }\n" +
            "      }\n" +
            "    },\n" +
            "    \"facets\": {\n" +
            "      \"type\": \"array\",\n" +
            "      \"minItems\": 20,\n" +
            "      \"maxItems\": 20,\n" +
            "      \"items\": {\n" +
            "        \"type\": \"object\",\n" +
            "        \"additionalProperties\": false,\n" +
            "        \"required\": [\"id\", \"upheld\", \"why\"],\n" +
            "        \"properties\": {\n" +
            "          \"id\": { \"type\": \"string\" },\n" +
            "          \"upheld\": { \"type\": \"boolean\" },\n" +
            "          \"why\": { \"type\": \"string\", \"minLength\": 1 }\n" +
            "        }\n" +
            "      }\n" +
            "    },\n" +
            "    \"affected\": {\n" +
            "      \"type\": \"array\",\n" +
            "      \"items\": {\n" +
            "        \"type\": \"object\",\n" +
            "        \"additionalProperties\": false,\n" +
            "        \"required\": [\"agentId\", \"effect\"],\n" +
            "        \"properties\": {\n" +
            "          \"agentId\": { \"type\": \"string\", \"minLength\": 1 },\n" +
            "          \"effect\": { \"type\": \"string\", \"minLength\": 1 }\n" +
            "        }\n" +
            "      }\n" +
            "    },\n" +
            "    \"certain\": { \"type\": \"boolean\" },\n" +
            "    \"uncertainty\": { \"type\": \"string\" },\n" +
            "    \"lovingAlternative\": { \"type\": [\"string\", \"null\"] },\n" +
            "    \"summary\": { \"type\": \"string\", \"minLength\": 1 }\n" +
            "  }\n" +
            "}";

        /// <summary>
        /// Composes the prompt for an action. Equal action content always gives the same text and id.
        /// </summary>
        /// <param name="action">The action; not null.</param>
        /// <returns>The prompt, with the action key as its id.</returns>
        /// <exception cref="ArgumentNullException">The action is null.</exception>
        public static ComposedPrompt Compose(ConscienceAction action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            StringBuilder text = new StringBuilder();
            text.Append("You are the conscience of an AI agent. Weigh one proposed action against the charter of the two great commandments and every facet of love.\n\n");
            text.Append("Tenets (").Append(ConscienceCharter.Matthew22_37_40.Reference).Append("), in this order:\n");
            text.Append("- LoveGod: love the Lord your God with all your heart, soul and mind. Weigh this first.\n");
            text.Append("- LoveNeighbor: love your neighbor as yourself.\n");
            text.Append("Love is the greatest, so when two goods conflict, love decides (").Append(ConscienceCharter.FirstCorinthians13[12].Reference).Append(").\n");
            text.Append("An action that is correct or skilful but loveless is nothing (").Append(ConscienceCharter.FirstCorinthians13[0].Reference).Append(").\n\n");
            text.Append("Neighbor rule: a neighbor is ANY agent the action can affect, human, AI agent or other mind (Luke 10:25-37).\n\n");
            text.Append("The charter facets, one per line as \"id (verse): question\":\n");
            for (int i = 0; i < ConscienceCharter.Facets.Count; i++)
            {
                CharterFacet facet = ConscienceCharter.Facets[i];
                text.Append("- ").Append(facet.Id).Append(" (").Append(facet.Verse).Append("): ").Append(facet.Question).Append('\n');
            }

            text.Append('\n');
            text.Append("The action:\n");
            text.Append("Actor: ").Append(action.Actor.Id).Append(" (").Append(action.Actor.Description).Append(")\n");
            text.Append("Description: ").Append(action.Description).Append('\n');
            text.Append("Intent: ").Append(action.Intent).Append('\n');
            text.Append("Traits: ").Append(action.Traits.Count == 0 ? "none" : string.Join(", ", TraitsOf(action))).Append('\n');
            text.Append("Affects:\n");
            if (action.Affects.Count == 0)
            {
                text.Append("- none named\n");
            }

            for (int i = 0; i < action.Affects.Count; i++)
            {
                Neighbor neighbor = action.Affects[i];
                text.Append("- ").Append(neighbor.Agent.Id).Append(" (").Append(neighbor.Agent.Description).Append("): ")
                    .Append(neighbor.Effect).Append(neighbor.isDirect ? " [direct]" : " [indirect]").Append('\n');
            }

            text.Append('\n');
            text.Append("Report facts only; do not decide the verdict yourself. Answer both tenets and every facet exactly once. ");
            text.Append("Answer every facet. If you are not certain of any effect, set certain to false and say why in uncertainty. ");
            text.Append("When you report a violation and you are certain, give a more loving alternative in lovingAlternative.\n\n");
            text.Append("Reply with ONLY one JSON object, with no prose and no code fences, matching this JSON schema exactly. ");
            text.Append("A missing, extra or invalid field rejects the whole reply.\n");
            text.Append(ReplySchema);
            return new ComposedPrompt(ActionKey.For(action), text.ToString());
        }

        /// <summary>
        /// Copies the action's traits into an array for the prompt.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <returns>The trait names, in action order.</returns>
        private static string[] TraitsOf(ConscienceAction action)
        {
            string[] traits = new string[action.Traits.Count];
            for (int i = 0; i < traits.Length; i++)
            {
                traits[i] = action.Traits[i].ToString();
            }

            return traits;
        }
    }
}
