// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Algorithms.QrCode
{
    /// <summary>
    /// A square grid of QR modules. Tracks which modules are dark and which are "function"
    /// modules (finder/timing/alignment/format/version) that data and masking must not touch.
    /// </summary>
    public sealed class QrMatrix
    {
        private readonly bool[,] _dark;
        private readonly bool[,] _function;

        /// <summary>Creates an all-light grid.</summary>
        /// <param name="size">Modules per side.</param>
        internal QrMatrix(int size)
        {
            Size = size;
            _dark = new bool[size, size];
            _function = new bool[size, size];
        }

        /// <summary>Module count along one side.</summary>
        public int Size { get; }

        /// <summary>True if the module at (x, y) is dark.</summary>
        /// <param name="x">Column.</param>
        /// <param name="y">Row.</param>
        /// <returns>The module's colour: true for dark.</returns>
        public bool IsDark(int x, int y)
        {
            return _dark[y, x];
        }

        /// <summary>Says whether a module belongs to a function pattern or reserved area.</summary>
        /// <param name="x">Column.</param>
        /// <param name="y">Row.</param>
        /// <returns>True when data and masking must leave it alone.</returns>
        internal bool IsFunction(int x, int y)
        {
            return _function[y, x];
        }

        /// <summary>Colours a data module.</summary>
        /// <param name="x">Column.</param>
        /// <param name="y">Row.</param>
        /// <param name="dark">True for dark.</param>
        internal void Set(int x, int y, bool dark)
        {
            _dark[y, x] = dark;
        }

        /// <summary>Colours a module and marks it as a function module.</summary>
        /// <param name="x">Column.</param>
        /// <param name="y">Row.</param>
        /// <param name="dark">True for dark.</param>
        internal void SetFunction(int x, int y, bool dark)
        {
            _dark[y, x] = dark;
            _function[y, x] = true;
        }

        /// <summary>Flips a module's colour.</summary>
        /// <param name="x">Column.</param>
        /// <param name="y">Row.</param>
        internal void Toggle(int x, int y)
        {
            _dark[y, x] = !_dark[y, x];
        }
    }
}
