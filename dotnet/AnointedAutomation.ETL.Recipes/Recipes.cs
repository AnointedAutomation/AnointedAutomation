// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// A recipe spec paired with the implementation that executes it.
    /// </summary>
    public sealed class RecipeDefinition
    {
        /// <summary>
        /// Creates a definition.
        /// </summary>
        /// <param name="spec">The recipe spec.</param>
        /// <param name="recipe">The implementation.</param>
        public RecipeDefinition(RecipeSpec spec, IRecipe recipe)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (recipe == null)
            {
                throw new ArgumentNullException(nameof(recipe));
            }

            if (!object.ReferenceEquals(spec, recipe.Spec))
            {
                throw new ArgumentException("The implementation must serve the same spec instance it was given.", nameof(recipe));
            }

            Spec = spec;
            Recipe = recipe;
        }

        /// <summary>Gets the recipe spec.</summary>
        public RecipeSpec Spec { get; }

        /// <summary>Gets the implementation.</summary>
        public IRecipe Recipe { get; }
    }

    /// <summary>
    /// The set of editable recipe specs and their implementations. Specs are loaded from JSON files so an operator
    /// can change a mapping or threshold and re-approve the exact plan; the implementation id must remain known.
    /// </summary>
    public sealed class RecipeLibrary
    {
        private readonly List<RecipeDefinition> definitions;

        private RecipeLibrary(string baseDirectory, List<RecipeDefinition> definitions)
        {
            BaseDirectory = baseDirectory;
            this.definitions = definitions;
        }

        /// <summary>
        /// Loads every recipe JSON file in a directory, sorted by file name for deterministic ids.
        /// </summary>
        /// <param name="directory">The directory containing recipe JSON files.</param>
        /// <returns>The library.</returns>
        /// <exception cref="RecipeInputException">The directory is missing, a file is invalid, an id is unknown or ids repeat.</exception>
        public static RecipeLibrary Load(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                throw new RecipeInputException("The recipe directory must not be empty.");
            }

            if (!Directory.Exists(directory))
            {
                throw new RecipeInputException("The recipe directory '" + directory + "' does not exist.");
            }

            string[] files = Directory.GetFiles(directory, "*.json");
            Array.Sort(files, StringComparer.Ordinal);
            List<RecipeDefinition> definitions = new List<RecipeDefinition>(files.Length);
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string file in files)
            {
                RecipeSpec spec = RecipeSpec.LoadFromFile(file);
                if (!ids.Add(spec.Id))
                {
                    throw new RecipeInputException("The recipe id '" + spec.Id + "' appears more than once in '" + directory + "'.");
                }

                definitions.Add(new RecipeDefinition(spec, RecipeFactory.Create(spec.Id, spec)));
            }

            return new RecipeLibrary(Path.GetFullPath(directory), definitions);
        }

        /// <summary>
        /// Creates a library from explicit definitions, for tests and hosts that embed their own specs.
        /// </summary>
        /// <param name="definitions">The definitions.</param>
        /// <returns>The library.</returns>
        public static RecipeLibrary From(IReadOnlyList<RecipeDefinition> definitions)
        {
            if (definitions == null)
            {
                throw new ArgumentNullException(nameof(definitions));
            }

            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (RecipeDefinition definition in definitions)
            {
                if (!ids.Add(definition.Spec.Id))
                {
                    throw new RecipeInputException("The recipe id '" + definition.Spec.Id + "' appears more than once.");
                }
            }

            return new RecipeLibrary(AppContext.BaseDirectory, definitions.ToList().AsReadOnly());
        }

        /// <summary>
        /// Gets the directory relative to which relative input paths are resolved.
        /// </summary>
        public string BaseDirectory { get; }

        /// <summary>Gets the definitions in deterministic order.</summary>
        public IReadOnlyList<RecipeDefinition> Definitions => definitions.AsReadOnly();

        /// <summary>
        /// Finds a recipe by id.
        /// </summary>
        /// <param name="id">The recipe id.</param>
        /// <returns>The definition.</returns>
        /// <exception cref="RecipeInputException">The recipe id is not in the library.</exception>
        public RecipeDefinition Find(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new RecipeInputException("The recipe id must not be empty.");
            }

            for (int index = 0; index < definitions.Count; index++)
            {
                if (string.Equals(definitions[index].Spec.Id, id, StringComparison.Ordinal))
                {
                    return definitions[index];
                }
            }

            throw new RecipeInputException("The recipe '" + id + "' is not available. Available recipes: " + string.Join(", ", definitions.Select(definition => definition.Spec.Id)) + ".");
        }

        internal void SetDefinitions(IReadOnlyList<RecipeDefinition> value)
        {
            Definitions = value;
        }
    }

    internal static class RecipeFactory
    {
        /// <summary>
        /// Creates the implementation for a recipe id.
        /// </summary>
        /// <param name="id">The recipe id.</param>
        /// <returns>The implementation.</returns>
        /// <exception cref="RecipeInputException">The id is not a known recipe.</exception>
        public static IRecipe Create(string id)
        {
            return id switch
            {
                "supplier-price-cleanup" => new SupplierPriceCleanupRecipe(),
                "contact-dedupe" => new ContactDedupeRecipe(),
                "invoice-payment-reconciliation" => new InvoicePaymentReconciliationRecipe(),
                "monthly-sales-inventory-rollup" => new MonthlySalesInventoryRollupRecipe(),
                _ => throw new RecipeInputException("The recipe '" + id + "' is not implemented. Known recipes: supplier-price-cleanup, contact-dedupe, invoice-payment-reconciliation, monthly-sales-inventory-rollup.")
            };
        }
    }
}