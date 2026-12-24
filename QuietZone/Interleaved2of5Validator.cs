namespace QuietZone
{
    internal class Interleaved2Of5Validator : ILinearValidator
    {
        public string Parse(string text, Symbology symbology)
        {
            switch (symbology)
            {
                case Symbology.I2of5:
                    return LinearHelpers.GetEvenNumeric(text, symbology);

                default:
                    return LinearHelpers.GetOddNumeric(text, symbology);
            }
        }
    }
}
