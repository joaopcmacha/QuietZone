using System;
using System.Collections.Generic;

namespace QuietZone
{
    internal class LinearEncoding
    {
        public Dictionary<int, LinearSymbol> Symbols { get; } = new Dictionary<int, LinearSymbol>();
        
        public string HumanReadablePrefix { get; internal set; }

        public string HumanReadableSuffix { get; internal set; }

        public int MinimumWidth { get; private set; }

        internal void Add(string character, int characterType, LinearPattern pattern)
        {
            int position = Symbols.Count;
            Add(position, character, characterType, pattern);
        }

        internal void Add(int position, string character, int characterType, LinearPattern pattern)
        {
            int width = pattern.GetWidth();
            LinearSymbol symbol = new LinearSymbol(character, characterType, pattern, width);
            Symbols.Add(position, symbol);
            MinimumWidth += width;
            // Here, to stop before a very long value uses all the stack or the memory.
            if (MinimumWidth > LinearRenderer.MaximumPixelWidth)
                throw new ArgumentException("The value is too long: the bars would be wider than " + LinearRenderer.MaximumPixelWidth + " pixels, the maximum, even with the thinnest bars.");
        }

        public void Clear()
        {
            MinimumWidth = 0;
            Symbols.Clear();
        }

        /// <summary>
        /// Gets the greatest width of all encoded symbols 
        /// </summary>
        /// <returns>Widest symbol width</returns>
        public int GetWidestSymbol()
        {
            int widestSymbol = 0;

            for (int symbol = 0; symbol <= Symbols.Count - 1; symbol++)
            {
                widestSymbol = Math.Max(Symbols[symbol].Width, widestSymbol);
            }
            return widestSymbol;
        }
    }
}
