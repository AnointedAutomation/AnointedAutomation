// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;

namespace AnointedAutomation.Algorithms.Verification
{
    /// <summary>
    /// A candidate finding, written so it can be refuted: a core claim apart from its auxiliary assumptions (Lakatos),
    /// the evidence and warrant behind it (Toulmin), a prediction fixed before any test runs (Peirce), and the
    /// observation that would refute it (Popper). Subclass it to carry a consumer's own data.
    /// </summary>
    public class Finding
    {
        private readonly object gate = new object();
        private int auxiliaryRescueCount;
        private int predictionLocked;
        private string prediction;

        /// <summary>
        /// Creates the finding and checks it.
        /// </summary>
        /// <param name="claim">The core claim. Required.</param>
        /// <param name="auxiliaries">The auxiliary assumptions the claim leans on; may be empty, no blank entries.</param>
        /// <param name="evidence">The evidence for the claim. Required.</param>
        /// <param name="warrant">Why the evidence supports the claim. Required.</param>
        /// <param name="prediction">What must be true if the claim holds, written before testing. Required.</param>
        /// <param name="refutedIf">The observation that would refute the claim. Required: a finding no observation could
        /// refute is not a finding.</param>
        /// <param name="statisticalTest">The hypothesis test a data-based finding rests on, or null when the finding is
        /// not statistical.</param>
        /// <exception cref="ArgumentException">A required text is null or white space, or an auxiliary is blank.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="auxiliaries"/> is null.</exception>
        public Finding(
            string claim,
            IReadOnlyList<string> auxiliaries,
            string evidence,
            string warrant,
            string prediction,
            string refutedIf,
            StatisticalTest? statisticalTest)
        {
            Claim = Required(claim, nameof(claim));
            if (auxiliaries == null)
            {
                throw new ArgumentNullException(nameof(auxiliaries));
            }

            string[] copy = new string[auxiliaries.Count];
            for (int i = 0; i < copy.Length; i++)
            {
                copy[i] = Required(auxiliaries[i], nameof(auxiliaries));
            }

            Auxiliaries = Array.AsReadOnly(copy);
            Evidence = Required(evidence, nameof(evidence));
            Warrant = Required(warrant, nameof(warrant));
            this.prediction = Required(prediction, nameof(prediction));
            RefutedIf = Required(refutedIf, nameof(refutedIf));
            StatisticalTest = statisticalTest;
        }

        /// <summary>Gets the auxiliary assumptions.</summary>
        public IReadOnlyList<string> Auxiliaries { get; }

        /// <summary>Gets how many times only an auxiliary broke while the core claim was kept (Lakatos rescues).</summary>
        public int auxiliaryRescues
        {
            get { return Volatile.Read(ref auxiliaryRescueCount); }
        }

        /// <summary>Gets the core claim.</summary>
        public string Claim { get; }

        /// <summary>Gets the evidence.</summary>
        public string Evidence { get; }

        /// <summary>Gets whether the prediction is locked because a refutation has started.</summary>
        public bool isPredictionLocked
        {
            get { return Volatile.Read(ref predictionLocked) == 1; }
        }

        /// <summary>Gets the prediction.</summary>
        public string Prediction
        {
            get { return Volatile.Read(ref prediction); }
        }

        /// <summary>Gets the observation that would refute the claim.</summary>
        public string RefutedIf { get; }

        /// <summary>Gets the hypothesis test, or null when the finding is not statistical.</summary>
        public StatisticalTest? StatisticalTest { get; }

        /// <summary>Gets why the evidence supports the claim.</summary>
        public string Warrant { get; }

        /// <summary>
        /// Replaces the prediction. Allowed only before a refutation starts, so the test cannot be bent to fit the result.
        /// </summary>
        /// <param name="revised">The new prediction. Required.</param>
        /// <exception cref="ArgumentException"><paramref name="revised"/> is null or white space.</exception>
        /// <exception cref="InvalidOperationException">A refutation has already started.</exception>
        public void RevisePrediction(string revised)
        {
            string checkedText = Required(revised, nameof(revised));
            lock (gate)
            {
                if (isPredictionLocked)
                {
                    throw new InvalidOperationException(
                        "The prediction of '" + Claim + "' is locked because its refutation has started.");
                }

                Volatile.Write(ref prediction, checkedText);
            }
        }

        /// <summary>Counts one auxiliary rescue and returns the new total.</summary>
        /// <returns>The number of rescues so far.</returns>
        internal int AddAuxiliaryRescue()
        {
            return Interlocked.Increment(ref auxiliaryRescueCount);
        }

        /// <summary>Locks the prediction for good.</summary>
        internal void LockPrediction()
        {
            lock (gate)
            {
                Volatile.Write(ref predictionLocked, 1);
            }
        }

        /// <summary>Returns the text, rejecting a blank one.</summary>
        /// <param name="text">The value to check.</param>
        /// <param name="parameterName">The argument name used in the error.</param>
        /// <returns>The same text.</returns>
        private static string Required(string text, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("A finding needs a non-blank " + parameterName + ".", parameterName);
            }

            return text;
        }
    }
}
