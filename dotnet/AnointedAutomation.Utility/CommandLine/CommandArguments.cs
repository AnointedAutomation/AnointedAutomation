// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Utility.CommandLine
{
    /// <summary>Common command-line parsing operations.</summary>
    public static class CommandArguments
    {
        /// <summary>Reads the value of an option.</summary>
        /// <param name="args">The command line.</param>
        /// <param name="index">The option's index; advanced past the value.</param>
        /// <param name="option">The option name, for the message.</param>
        /// <returns>The value.</returns>
        /// <exception cref="ArgumentException">The option has no value.</exception>
        public static string Next(string[] args, ref int index, string option)
        {
            if (index + 1 >= args.Length)
            {
                throw new ArgumentException(option + " needs a value.");
            }
            index++;
            return args[index];
        }
    }
}
