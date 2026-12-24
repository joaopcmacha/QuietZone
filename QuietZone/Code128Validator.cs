namespace QuietZone
{
    internal class Code128Validator : ILinearValidator
    {
        public string Parse(string text, Symbology symbology)
        {
            LinearHelpers.CheckCharacters(text, symbology, c => c <= 127);
            return text;
        }
    }
}
