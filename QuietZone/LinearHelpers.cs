using System;

namespace QuietZone
{
    internal static class LinearHelpers
    {
        /// <summary>
        /// Returns the enum value with the given name, in any case.
        /// Not Enum.TryParse, which also accepts numbers and lists ("2", "Above,Below").
        /// </summary>
        /// <exception cref="ArgumentException">No value has this name.</exception>
        internal static T ParseName<T>(string name) where T : struct
        {
            string[] names = Enum.GetNames(typeof(T));
            foreach (string candidate in names)
            {
                if (string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase)) return (T)Enum.Parse(typeof(T), candidate);
            }
            throw new ArgumentException("\"" + name + "\" is not a " + typeof(T).Name + ". Use one of: " + string.Join(", ", names) + ".");
        }

        /// <exception cref="ArgumentException">The text has a character that the symbology cannot encode. Changing it would give a barcode with another value.</exception>
        internal static void CheckCharacters(string text, Symbology symbology, Func<char, bool> isAllowed)
        {
            for (int position = 0; position < text.Length; position++)
            {
                char character = text[position];
                if (isAllowed(character)) continue;
                string shown = char.IsControl(character) || char.IsSurrogate(character) ? "" : "\"" + character + "\" ";
                throw new ArgumentException(symbology + " cannot encode the character " + shown + "(U+" + ((int)character).ToString("X4") + "), at position " + (position + 1) + " of the value.");
            }
        }

        /// <summary>Returns the digits of the text. Spaces and hyphens between them are ignored.</summary>
        /// <exception cref="ArgumentException">The text has any other character.</exception>
        internal static string GetOnlyNumeric(string text, Symbology symbology)
        {
            CheckCharacters(text, symbology, c => c >= '0' && c <= '9' || c == ' ' || c == '-');
            return text.Replace(" ", "").Replace("-", "");
        }

        /// <summary>
        /// Returns a string containing only an even number of 
        /// numeric (0-9) characters.
        /// Spaces and hyphens are removed from the string
        /// and "0" prefixed to odd numbered numeric strings.
        /// </summary>
        /// <param name="text">Text to remove non numeric from and make even character count.</param>
        /// <param name="symbology">Symbology for the error message.</param>
        /// <returns>Even numbered character count, numeric only version of input text.</returns>
        internal static string GetEvenNumeric(string text, Symbology symbology)
        {
            string returnString = GetOnlyNumeric(text, symbology);

            if (returnString.Length % 2 == 1)
            {
                returnString = "0" + returnString;
            }

            return returnString;
        }

        /// <summary>
        /// Returns a string containing only an odd number of 
        /// numeric (0-9) characters.
        /// Spaces and hyphens are removed from the string
        /// and "0" prefixed to even numbered numeric strings.
        /// </summary>
        /// <param name="text">Text to remove non numeric from and make odd character count.</param>
        /// <param name="symbology">Symbology for the error message.</param>
        /// <returns>Odd numbered character count, numeric only version of input text.</returns>
        internal static string GetOddNumeric(string text, Symbology symbology)
        {
            string returnString = GetOnlyNumeric(text, symbology);

            if (returnString.Length > 0 && returnString.Length % 2 != 1)
            {
                returnString = "0" + returnString;
            }

            return returnString;
        }

        internal static int GetUpcCheckDigit(string digits)
        {
            int checkDigitRunning = 0;
            int oddEven = digits.Length % 2;

            for (int position = 0; position < digits.Length; position++)
            {
                checkDigitRunning += (digits[position] - '0') * (position % 2 == oddEven ? 1 : 3);
            }
            return (10 - checkDigitRunning % 10) % 10;
        }
    }
}
