// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Concepts.Reasoning.Language;
using Microsoft.Extensions.DependencyInjection;

namespace AnointedAutomation.AiUseGuard.Guarding
{
    /// <summary>
    /// Turns the guard on with one line: it wraps the last <see cref="ILanguageModel"/> the container registered (the
    /// adapter's own registration) in a <see cref="RedactingLanguageModel"/> with the same lifetime, so every consumer
    /// that asks for the port gets the guarded model. It reads only the port, so it needs no adapter reference.
    /// </summary>
    public static class AiUseGuardServiceCollectionExtensions
    {
        /// <summary>
        /// Decorates the last registered <see cref="ILanguageModel"/> with the guard. Keyed registrations are left
        /// alone: they are not the plain port, and wrapping one would lose its key.
        /// </summary>
        /// <param name="services">The container. Not null.</param>
        /// <param name="optionsFactory">
        /// Builds the decorator options from the container, once per resolution. Not null.
        /// </param>
        /// <returns>The same container, so the call chains.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="optionsFactory"/> is null.</exception>
        /// <exception cref="InvalidOperationException">
        /// No <see cref="ILanguageModel"/> is registered, so there is nothing to wrap.
        /// </exception>
        public static IServiceCollection AddAiUseGuard(
            this IServiceCollection services,
            Func<IServiceProvider, RedactingLanguageModelOptions> optionsFactory)
        {
            if (services == null)
            {
                throw new ArgumentNullException(nameof(services));
            }
            if (optionsFactory == null)
            {
                throw new ArgumentNullException(nameof(optionsFactory));
            }

            ServiceDescriptor? last = null;
            for (int i = services.Count - 1; i >= 0; i--)
            {
                ServiceDescriptor candidate = services[i];
                if (candidate.ServiceType == typeof(ILanguageModel) && !candidate.IsKeyedService)
                {
                    last = candidate;
                    break;
                }
            }

            if (last == null)
            {
                throw new InvalidOperationException(
                    "AddAiUseGuard must be called after a language model adapter is registered.");
            }

            ServiceDescriptor adapter = last;
            services.Remove(adapter);
            services.Add(new ServiceDescriptor(
                typeof(ILanguageModel),
                provider => new RedactingLanguageModel(BuildInner(adapter, provider), optionsFactory(provider)),
                adapter.Lifetime));
            return services;
        }

        /// <summary>Builds the model the descriptor describes, as the container would have.</summary>
        /// <param name="descriptor">The adapter's descriptor. Not null.</param>
        /// <param name="provider">The container. Not null.</param>
        /// <returns>The inner model.</returns>
        /// <exception cref="InvalidOperationException">The descriptor names no implementation, or it is not a model.</exception>
        private static ILanguageModel BuildInner(ServiceDescriptor descriptor, IServiceProvider provider)
        {
            object? instance;
            if (descriptor.ImplementationFactory != null)
            {
                instance = descriptor.ImplementationFactory(provider);
            }
            else if (descriptor.ImplementationInstance != null)
            {
                instance = descriptor.ImplementationInstance;
            }
            else
            {
                Type? implementationType = descriptor.ImplementationType;
                if (implementationType == null)
                {
                    throw new InvalidOperationException(
                        "The registered language model names no implementation, so it cannot be guarded.");
                }

                instance = ActivatorUtilities.CreateInstance(provider, implementationType);
            }

            ILanguageModel? inner = instance as ILanguageModel;
            if (inner == null)
            {
                throw new InvalidOperationException(
                    "The registered language model is not an ILanguageModel, so it cannot be guarded.");
            }

            return inner;
        }
    }
}
