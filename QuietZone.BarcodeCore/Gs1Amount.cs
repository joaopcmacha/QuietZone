namespace QuietZone
{
    /// <summary>An amount and its currency (AIs 391n and 393n).</summary>
    public readonly struct Gs1Amount
    {
        internal Gs1Amount(decimal value, string currency)
        {
            Value = value;
            Currency = currency;
        }

        /// <summary>The amount, with the number of decimal places of the data.</summary>
        public decimal Value { get; }

        /// <summary>The ISO 4217 code of the currency, in three digits: "978" is the euro.</summary>
        public string Currency { get; }
    }
}
