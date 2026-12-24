using System;

namespace QuietZone
{
    internal class Ean138Validator : ILinearValidator
    {
        /// <summary>
        /// Returns the digits without the check digit. A check digit in the text must be right, and a number that does not fit
        /// is an error: cutting it would give the number of another product.
        /// </summary>
        public string Parse(string text, Symbology symbology)
        {
            int length = symbology == Symbology.UpcA ? 11 : symbology == Symbology.Ean8 ? 7 : 12;
            string digits = LinearHelpers.GetOnlyNumeric(text, symbology);
            if (digits.Length == 0) return digits;

            // Extra zeros in front, as in a GTIN-14, are not part of the number.
            while (digits.Length > length + 1 && digits[0] == '0')
            {
                digits = digits.Substring(1);
            }

            if (digits.Length > length + 1)
                throw new ArgumentException("\"" + text + "\" has too many digits: " + symbology + " holds " + (length + 1) + ", with the check digit.");

            if (digits.Length <= length) return digits.PadLeft(length, '0');

            string data = digits.Substring(0, length);
            int checkDigit = LinearHelpers.GetUpcCheckDigit(data);
            if (digits[length] - '0' != checkDigit)
                throw new ArgumentException("The check digit of \"" + text + "\" is wrong: it should be " + checkDigit + ".");
            return data;
        }
    }
}
