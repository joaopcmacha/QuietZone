namespace QuietZone
{
    internal class Code39Validator : ILinearValidator
    {
        /// <summary>
        /// Returns the text to encode. The standard Code 39 has no lower case, so the letters become upper case.
        /// </summary>
        /// <exception cref="System.ArgumentException">The symbology has no code for one of the characters.</exception>
        public string Parse(string text, Symbology symbology)
        {
            if (symbology == Symbology.Code39Full || symbology == Symbology.Code39FullC)
            {
                LinearHelpers.CheckCharacters(text, symbology, c => c <= 127);
                return text;
            }

            LinearHelpers.CheckCharacters(text, symbology,
                c => c >= '0' && c <= '9' || c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || "-. $/+%".IndexOf(c) >= 0);
            return text.ToUpperInvariant(); // not ToUpper: in Turkish, the upper case of i is not I
        }
    }
}
