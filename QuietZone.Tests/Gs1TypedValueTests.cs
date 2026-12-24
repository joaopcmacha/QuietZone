using System.Globalization;
using QuietZone;

namespace QuietZone.Tests;

/// <summary>Reads and writes the values of a Gs1ElementString as decimal, int, amount and dates.</summary>
public class Gs1TypedValueTests
{
    private const int Year = 2026;

    private static Gs1ElementString Read(string text) => Gs1ElementString.Parse(text);

    private static string ErrorOf(Action action) => Assert.ThrowsAny<ArgumentException>(action).Message;

    private static string Text(decimal? value) => value?.ToString(CultureInfo.InvariantCulture);

    private static string Text(DateTime? value) => value?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    // The standard: 7.8.7, table 3-8 (394n) and 3.7.48 (temperatures).
    [Theory]
    [InlineData("3103", "001500", "1.500")]
    [InlineData("3100", "001500", "1500")]
    [InlineData("3105", "123456", "1.23456")]
    [InlineData("3943", "1020", "1.020")]
    [InlineData("3940", "0010", "10")]
    [InlineData("3941", "0055", "5.5")]
    [InlineData("3929", "300123456789", "300.123456789")]
    [InlineData("3923", "3000200", "3000.200")]
    [InlineData("3900", "123456789012345", "123456789012345")]
    [InlineData("3909", "999999999999999", "999999.999999999")]
    [InlineData("3922", "005", "0.05")]
    [InlineData("3952", "000199", "1.99")]
    [InlineData("4330", "023020", "230.20")]
    [InlineData("4330", "000250-", "-2.50")]
    [InlineData("4333", "000000-", "0.00")]
    public void Decimal_keeps_the_decimal_places(string ai, string value, string expected)
    {
        Assert.Equal(expected, Text(new Gs1ElementString().Add(ai, value).GetDecimal(ai)));
    }

    [Fact]
    public void Decimal_can_be_asked_by_family_and_enum()
    {
        Gs1ElementString item = Read("(01)09506000134352(3103)001500");
        Assert.Equal("1.500", Text(item.GetDecimal("310n")));
        Assert.Equal("1.500", Text(item.GetDecimal(Gs1Ai.NetWeightKg)));
        Assert.Null(item.GetDecimal("3102"));
        Assert.Null(item.GetDecimal(Gs1Ai.GrossWeightKg));
        Assert.Contains("repeated", ErrorOf(() => Read("(3103)001500(3102)000150").GetDecimal("310n")));
        Assert.Equal("1.500", Text(Read("(3103)001500(3103)001500").GetDecimal("310n")));
    }

    [Theory]
    [InlineData("3922", "05")]
    [InlineData("3929", "5")]
    [InlineData("3912", "97805")]
    public void Too_few_digits_for_the_decimal_places_is_an_error(string ai, string value)
    {
        Gs1ElementString item = new Gs1ElementString().Add(ai, value);
        Assert.True(item.Validate(Gs1Validation.Relaxed).IsValid);
        Assert.Contains("needs at least", ErrorOf(() => { if (ai == "3912") item.GetAmount(ai); else item.GetDecimal(ai); }));
    }

    // Table 3-5 of the standard.
    [Theory]
    [InlineData("3912", "7101230", "12.30", "710")]
    [InlineData("3911", "7101230", "123.0", "710")]
    [InlineData("3910", "978123", "123", "978")]
    [InlineData("3932", "978000", "0.00", "978")]
    public void Amount_has_the_currency(string ai, string value, string expected, string currency)
    {
        Gs1ElementString item = new Gs1ElementString().Add(ai, value);
        Gs1Amount amount = item.GetAmount(ai).Value;
        Assert.Equal(expected, Text(amount.Value));
        Assert.Equal(currency, amount.Currency);
        Assert.Equal(amount, item.GetAmount(ai.Substring(0, 3) + "n"));
    }

    [Fact]
    public void Count_is_an_int()
    {
        Assert.Equal(99999999, Read("(37)99999999").GetInt32("37"));
        Assert.Equal(5, Read("(30)0005").GetInt32(Gs1Ai.VariableCount));
        Assert.Null(Read("(30)5").GetInt32(Gs1Ai.ContainedCount));
    }

    [Theory]
    [InlineData("17", "261231", "2026-12-31")]
    [InlineData("11", "130200", "2013-02-28")]
    [InlineData("15", "160200", "2016-02-29")]
    [InlineData("17", "760100", "2076-01-31")]
    [InlineData("17", "770101", "1977-01-01")]
    [InlineData("7006", "000229", "2000-02-29")]
    [InlineData("7250", "18991231", "1899-12-31")]
    [InlineData("4324", "2602009999", "2026-02-28")]
    [InlineData("7003", "2612312359", "2026-12-31")]
    [InlineData("7251", "199001022359", "1990-01-02")]
    [InlineData("8008", "26123123", "2026-12-31")]
    public void Date_follows_the_century_and_day_00_rules(string ai, string value, string expected)
    {
        DateTime date = Gs1TypedValue.ToDate(ai, value, Year);
        Assert.Equal(expected + " 00:00:00", Text(date));
        Assert.Equal(DateTimeKind.Unspecified, date.Kind);
    }

    [Theory]
    [InlineData(2026, 77, 1977)]
    [InlineData(2026, 76, 2076)]
    [InlineData(2026, 0, 2000)]
    [InlineData(2049, 0, 2000)]
    [InlineData(2050, 0, 2100)]
    [InlineData(2050, 1, 2001)]
    [InlineData(2099, 50, 2050)]
    [InlineData(2099, 49, 2149)]
    public void Century_is_49_years_back_to_50_ahead(int currentYear, int twoDigits, int expected)
    {
        Assert.Equal(expected, Gs1TypedValue.FullYear(twoDigits, currentYear));
    }

    [Fact]
    public void Century_covers_every_two_digit_year_in_the_period()
    {
        for (int currentYear = 1990; currentYear <= 2150; currentYear++)
            for (int yy = 0; yy < 100; yy++)
            {
                int year = Gs1TypedValue.FullYear(yy, currentYear);
                Assert.Equal(yy, year % 100);
                Assert.InRange(year, currentYear - 49, currentYear + 50);
            }
    }

    [Theory]
    [InlineData("7003", "2612312359", "2026-12-31 23:59:00")]
    [InlineData("4324", "2602001430", "2026-02-28 14:30:00")]
    [InlineData("4325", "2612310000", "2026-12-31 00:00:00")]
    [InlineData("4325", "2612319999", null)]
    [InlineData("7011", "261231", null)]
    [InlineData("7011", "2612310800", "2026-12-31 08:00:00")]
    [InlineData("7251", "199001022359", "1990-01-02 23:59:00")]
    [InlineData("8008", "26123123", "2026-12-31 23:00:00")]
    [InlineData("8008", "2612312358", "2026-12-31 23:58:00")]
    [InlineData("8008", "261231235859", "2026-12-31 23:58:59")]
    public void Date_and_time_is_null_without_a_time(string ai, string value, string expected)
    {
        Assert.Equal(expected, Text(Gs1TypedValue.ToDateTime(ai, value, Year)));
    }

    [Fact]
    public void Dates_are_read_from_the_item()
    {
        string yy = (DateTime.Now.Year % 100).ToString("00", CultureInfo.InvariantCulture);
        Gs1ElementString item = Read("(17)" + yy + "0131(7003)" + yy + "01312359(4324)" + yy + "01319999(7007)" + yy + "0130" + yy + "0131");
        var day = new DateTime(DateTime.Now.Year, 1, 31);

        Assert.Equal(day, item.GetDate("17"));
        Assert.Equal(day, item.GetDate(Gs1Ai.ExpirationDate));
        Assert.Equal(day, item.GetDate("7003"));
        Assert.Equal(day.AddMinutes(1439), item.GetDateTime("7003"));
        Assert.Equal(day.AddMinutes(1439), item.GetDateTime(Gs1Ai.ExpirationDateTime));
        Assert.Equal(day, item.GetDate("4324"));
        Assert.Null(item.GetDateTime("4324"));
        Assert.Equal(day.AddDays(-1), item.GetDateRange("7007").Value.Start);
        Assert.Equal(day, item.GetDateRange(Gs1Ai.HarvestDate).Value.End);
        Assert.Null(item.GetDate("11"));
        Assert.Null(item.GetDateTime("7011"));
        Assert.Null(new Gs1ElementString().GetDateRange("7007"));
    }

    [Fact]
    public void Range_with_one_date_starts_and_ends_on_it()
    {
        Gs1DateRange range = Gs1TypedValue.ToDateRange("7007", "261231", Year);
        Assert.Equal(new DateTime(2026, 12, 31), range.Start);
        Assert.Equal(range.Start, range.End);
        Assert.Equal(new DateTime(2027, 1, 1), Gs1TypedValue.ToDateRange("7007", "261231270101", Year).End);

        foreach (string wrong in new[] { "261231261201", "261231261231" })
            Assert.Contains("end of the range", ErrorOf(() => Read("(7007)" + wrong).GetDateRange("7007")));
    }

    [Fact]
    public void Year_0000_is_valid_data_but_not_a_date()
    {
        Gs1ElementString item = Read("(7250)00000101");
        Assert.True(item.Validate(Gs1Validation.Relaxed).IsValid);
        Assert.Contains("0000", ErrorOf(() => item.GetDate("7250")));
    }

    [Fact]
    public void Wrong_type_names_the_right_method()
    {
        Gs1ElementString empty = new Gs1ElementString();
        Assert.Contains("Use GetAmount", ErrorOf(() => empty.GetDecimal("391n")));
        Assert.Contains("Use GetDecimal", ErrorOf(() => empty.GetAmount("3902")));
        Assert.Contains("Use GetValue", ErrorOf(() => empty.GetInt32("10")));
        Assert.Contains("Use GetValue", ErrorOf(() => empty.GetDecimal(Gs1Ai.PricePerUnit)));
        Assert.Contains("Use GetDate.", ErrorOf(() => empty.GetDateTime("17")));
        Assert.Contains("Use GetDateTime", ErrorOf(() => empty.GetDateRange("7003")));
        Assert.Contains("Use GetDateRange", ErrorOf(() => empty.GetDate("7007")));
        Assert.Contains("Use GetDecimal", ErrorOf(() => empty.GetValue("310n")));
        Assert.Contains("Use GetAmount", ErrorOf(() => empty.GetValue(Gs1Ai.PriceWithCurrency)));
        Assert.Contains("does not exist", ErrorOf(() => empty.GetDecimal("3109")));
        Assert.Contains("does not exist", ErrorOf(() => empty.GetDecimal("380n")));
        Assert.Throws<ArgumentNullException>(() => empty.GetDate(null));
    }

    [Theory]
    [InlineData("17", "261332")]
    [InlineData("17", "2612")]
    [InlineData("4326", "261200")]
    [InlineData("7003", "2612319999")]
    [InlineData("4324", "2612312400")]
    public void Invalid_value_is_an_error(string ai, string value)
    {
        Assert.Contains("AI " + ai, ErrorOf(() => new Gs1ElementString().Add(ai, value).GetDate(ai)));
    }

    // The table of types in CR-005, written here again. Everything else is text.
    [Fact]
    public void Every_ai_has_the_expected_type()
    {
        var expected = new Dictionary<string, Gs1ValueKind>
        {
            { "30", Gs1ValueKind.Int32 }, { "37", Gs1ValueKind.Int32 }, { "7007", Gs1ValueKind.DateRange },
            { "4330", Gs1ValueKind.Decimal }, { "4331", Gs1ValueKind.Decimal }, { "4332", Gs1ValueKind.Decimal }, { "4333", Gs1ValueKind.Decimal },
        };
        foreach (string ai in new[] { "11", "12", "13", "15", "16", "17", "4326", "7006", "7250" }) expected.Add(ai, Gs1ValueKind.Date);
        foreach (string ai in new[] { "4324", "4325", "7003", "7011", "7251", "8008" }) expected.Add(ai, Gs1ValueKind.DateTime);

        foreach (Gs1AiDefinition def in Gs1SyntaxDictionary.All)
        {
            Gs1ValueKind kind = expected.TryGetValue(def.Ai, out Gs1ValueKind known) ? known
                : def.Ai.Length != 4 || def.Ai[0] != '3' ? Gs1ValueKind.Value
                : def.Ai.StartsWith("391", StringComparison.Ordinal) || def.Ai.StartsWith("393", StringComparison.Ordinal) ? Gs1ValueKind.Amount : Gs1ValueKind.Decimal;
            Assert.True(kind == Gs1TypedValue.KindOf(def), def.Ai + " is " + Gs1TypedValue.KindOf(def));
        }
    }

    [Fact]
    public void Time_with_nines_is_valid_only_in_4324_and_4325()
    {
        Assert.True(Read("(00)395060001343520001(4324)2612319999(4325)2612319999").Validate().IsValid);
        Assert.False(Read("(4324)2612319998").Validate(Gs1Validation.Relaxed).IsValid);
        foreach (string text in new[] { "(7003)2612319999", "(7011)2612319999", "(7251)199001029999" })
            Assert.False(Read(text).Validate(Gs1Validation.Relaxed).IsValid, text);
    }

    [Theory]
    [InlineData("3102", "12.5", "001250")]
    [InlineData("3103", "1.500", "001500")]
    [InlineData("3103", "1.5000", "001500")]
    [InlineData("3100", "0", "000000")]
    [InlineData("3105", "9.99999", "999999")]
    [InlineData("3922", "0.05", "005")]
    [InlineData("3929", "0", "0000000000")]
    [InlineData("3900", "999999999999999", "999999999999999")]
    [InlineData("3941", "5.5", "0055")]
    [InlineData("3952", "1.99", "000199")]
    [InlineData("4330", "230.2", "023020")]
    [InlineData("4331", "-2.5", "000250-")]
    [InlineData("4332", "0", "000000")]
    public void Decimal_is_written_and_read_back(string ai, string value, string expected)
    {
        decimal number = decimal.Parse(value, CultureInfo.InvariantCulture);
        Gs1ElementString item = new Gs1ElementString().SetDecimal(ai, number);
        Assert.Equal(expected, item.GetValue(ai));
        Assert.Equal(number, item.GetDecimal(ai));
    }

    [Theory]
    [InlineData("3102", "1.555", "more than 2 decimal places")]
    [InlineData("3103", "1000", "does not fit in 6 digits")]
    [InlineData("3103", "-1", "negative")]
    [InlineData("3900", "1000000000000000", "does not fit in 15 digits")]
    [InlineData("3900", "79228162514264337593543950335", "does not fit in 15 digits")]
    [InlineData("3941", "1000", "does not fit in 4 digits")]
    [InlineData("4330", "10000", "does not fit in 6 digits")]
    [InlineData("4330", "-1.005", "more than 2 decimal places")]
    [InlineData("310n", "1", "310n needs the number of decimal places")]
    [InlineData("3106", "1", "does not exist")]
    [InlineData("3912", "1", "Use SetAmount")]
    [InlineData("8005", "1", "Use Set.")]
    public void Decimal_that_does_not_fit_is_an_error_and_changes_nothing(string ai, string value, string expected)
    {
        Gs1ElementString item = Read("(01)09506000134352(3103)001500");
        Assert.Contains(expected, ErrorOf(() => item.SetDecimal(ai, decimal.Parse(value, CultureInfo.InvariantCulture))));
        Assert.Equal("(01)09506000134352(3103)001500", item.ToString());
    }

    [Fact]
    public void Enum_takes_the_number_of_decimal_places()
    {
        Assert.Equal("(3102)001250(10)A", Read("(3103)001500(10)A").SetDecimal(Gs1Ai.NetWeightKg, 12.5m, 2).ToString());
        Assert.Equal("(4331)000250-", new Gs1ElementString().SetDecimal(Gs1Ai.MaximumTemperatureCelsius, -2.5m).ToString());
        Assert.Equal("(3912)9781230", new Gs1ElementString().SetAmount(Gs1Ai.AmountPayableWithCurrency, 12.3m, "978", 2).ToString());

        Gs1ElementString empty = new Gs1ElementString();
        Assert.Contains("parameter decimals of SetDecimal", ErrorOf(() => empty.SetDecimal(Gs1Ai.NetWeightKg, 1m)));
        Assert.Contains("Do not give decimals", ErrorOf(() => empty.SetDecimal(Gs1Ai.MaximumTemperatureCelsius, 1m, 2)));
        Assert.Contains("3106 does not exist", ErrorOf(() => empty.SetDecimal(Gs1Ai.NetWeightKg, 1m, 6)));
        Assert.Contains("between 0 and 9", ErrorOf(() => empty.SetDecimal(Gs1Ai.NetWeightKg, 1m, 10)));
        Assert.Contains("between 0 and 9", ErrorOf(() => empty.SetDecimal(Gs1Ai.NetWeightKg, 1m, -1)));
        Assert.Contains("Use SetDecimal", ErrorOf(() => empty.SetAmount(Gs1Ai.NetWeightKg, 1m, "978", 2)));
        Assert.Contains("parameter decimals of SetAmount", ErrorOf(() => empty.Set(Gs1Ai.PriceWithCurrency, "1")));
    }

    [Fact]
    public void Amount_is_written_and_read_back()
    {
        Gs1ElementString item = new Gs1ElementString().SetAmount("3932", 0.05m, "978");
        Assert.Equal("(3932)978005", item.ToString());
        Assert.Equal(0.05m, item.GetAmount("3932").Value.Value);
        Assert.Equal("978", item.GetAmount("3932").Value.Currency);

        foreach (string currency in new[] { "", "97", "9781", "EUR", "000" })
            Assert.Contains("AI 3932", ErrorOf(() => item.SetAmount("3932", 81230m, currency)));
        Assert.Throws<ArgumentNullException>(() => item.SetAmount("3932", 1m, null));
        Assert.Contains("negative", ErrorOf(() => item.SetAmount("3932", -1m, "978")));
        Assert.Equal("(3932)978005", item.ToString());
    }

    [Fact]
    public void Count_is_written_and_read_back()
    {
        foreach (int count in new[] { 0, 1, 99999999 })
        {
            Assert.Equal(count, new Gs1ElementString().SetInt32("37", count).GetInt32("37"));
            Assert.Equal(count, new Gs1ElementString().SetInt32(Gs1Ai.VariableCount, count).GetInt32("30"));
        }
        foreach (int count in new[] { -1, 100000000, int.MinValue, int.MaxValue })
            Assert.Contains("AI 37", ErrorOf(() => new Gs1ElementString().SetInt32("37", count)));
    }

    [Theory]
    [InlineData("17", "2026-12-31", "261231")]
    [InlineData("11", "1977-01-01", "770101")]
    [InlineData("15", "2076-12-31", "761231")]
    [InlineData("4326", "2028-02-29", "280229")]
    [InlineData("7006", "2000-01-01", "000101")]
    [InlineData("7250", "1899-12-31", "18991231")]
    [InlineData("4324", "2026-12-31", "2612319999")]
    [InlineData("4325", "2026-12-31", "2612319999")]
    [InlineData("7011", "2026-12-31", "261231")]
    public void Date_is_written_and_read_back(string ai, string date, string expected)
    {
        DateTime day = DateTime.Parse(date, CultureInfo.InvariantCulture);
        string text = Gs1TypedValue.FromDate(Gs1SyntaxDictionary.Find(ai), day, Year);
        Assert.Equal(expected, text);
        Assert.Equal(day, Gs1TypedValue.ToDate(ai, text, Year));
        Assert.True(new Gs1ElementString().Add(ai, text).Validate(Gs1Validation.Relaxed).IsValid);
    }

    [Theory]
    [InlineData("7003", "2026-12-31 23:59:00", "2612312359")]
    [InlineData("4324", "2026-12-31 00:00:00", "2612310000")]
    [InlineData("7011", "2026-12-31 08:05:00", "2612310805")]
    [InlineData("7251", "1899-01-02 23:59:00", "189901022359")]
    [InlineData("8008", "2026-12-31 23:58:59", "261231235859")]
    [InlineData("8008", "2026-12-31 23:00:00", "261231230000")]
    public void Date_and_time_is_written_and_read_back(string ai, string value, string expected)
    {
        DateTime time = DateTime.Parse(value, CultureInfo.InvariantCulture);
        string text = Gs1TypedValue.FromDateTime(Gs1SyntaxDictionary.Find(ai), time, Year);
        Assert.Equal(expected, text);
        Assert.Equal(time, Gs1TypedValue.ToDateTime(ai, text, Year));
        Assert.True(new Gs1ElementString().Add(ai, text).Validate(Gs1Validation.Relaxed).IsValid);
    }

    [Fact]
    public void Date_that_does_not_fit_is_an_error()
    {
        Gs1ElementString empty = new Gs1ElementString();
        var day = new DateTime(DateTime.Now.Year, 1, 31);

        foreach (int year in new[] { 1976, 2077, 1, 9999 })
            Assert.Contains("between 1977 and 2076", ErrorOf(() => Gs1TypedValue.FromDate(Gs1SyntaxDictionary.Find("17"), new DateTime(year, 1, 1), Year)));
        foreach (string ai in new[] { "7003", "7251", "8008" })
            Assert.Contains("Use SetDateTime", ErrorOf(() => empty.SetDate(ai, day)));
        Assert.Contains("has a time", ErrorOf(() => empty.SetDate("17", day.AddHours(1))));
        Assert.Contains("Use SetDate.", ErrorOf(() => empty.SetDateTime("17", day)));
        Assert.Contains("hours and minutes", ErrorOf(() => empty.SetDateTime("7003", day.AddSeconds(1))));
        Assert.Contains("and seconds", ErrorOf(() => empty.SetDateTime("8008", day.AddMilliseconds(1))));
        Assert.Contains("Use SetDateRange", ErrorOf(() => empty.SetDate("7007", day)));
        Assert.Contains("before the start", ErrorOf(() => empty.SetDateRange("7007", day, day.AddDays(-1))));
        Assert.Contains("has a time", ErrorOf(() => empty.SetDateRange("7007", day, day.AddHours(1))));
        Assert.Throws<ArgumentNullException>(() => empty.SetDate(null, day));
        Assert.Empty(empty.Elements);
    }

    [Fact]
    public void Dates_are_written_in_the_item_with_text_and_enum()
    {
        var day = new DateTime(DateTime.Now.Year, 1, 31);
        Gs1ElementString text = new Gs1ElementString().SetDate("17", day).SetDateTime("7003", day.AddHours(9)).SetDateRange("7007", day, day.AddDays(1));
        Gs1ElementString names = new Gs1ElementString().SetDate(Gs1Ai.ExpirationDate, day).SetDateTime(Gs1Ai.ExpirationDateTime, day.AddHours(9))
            .SetDateRange(Gs1Ai.HarvestDate, day, day.AddDays(1));

        Assert.Equal(text.ToString(), names.ToString());
        Assert.Equal(day, text.GetDate("17"));
        Assert.Equal(day.AddHours(9), text.GetDateTime("7003"));
        Assert.Equal(day.AddDays(1), text.GetDateRange("7007").Value.End);
        Assert.Equal(6, text.SetDateRange("7007", day, day).GetValue("7007").Length);
    }

    // The example of CR-005.
    [Fact]
    public void Item_that_was_read_is_changed_with_typed_values()
    {
        Gs1ElementString item = Read("(01)09506000134352(3103)001500(17)260200(10)ABC123");
        item.SetDecimal("3102", 12.5m).SetDate("17", new DateTime(2027, 1, 31)).Remove("10").Set("21", "S1");
        Assert.Equal("(01)09506000134352(3102)001250(17)270131(21)S1", item.ToString());
    }

    // Decimal comma, and a calendar where 2026 is another year.
    [Theory]
    [InlineData("pt-PT")]
    [InlineData("th-TH")]
    [InlineData("ar-SA")]
    public void Culture_does_not_change_the_result(string culture)
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);
            var day = new DateTime(DateTime.Now.Year, 1, 31);
            Gs1ElementString item = new Gs1ElementString().SetDecimal("3102", 12.5m).SetDecimal("4331", -2.5m).SetInt32("30", 7).SetDate("17", day).SetDateTime("8008", day.AddHours(13));
            string yy = (DateTime.Now.Year % 100).ToString("00", CultureInfo.InvariantCulture);
            Assert.Equal("(3102)001250(4331)000250-(30)7(17)" + yy + "0131(8008)" + yy + "0131130000", item.ToString());
            Assert.Equal(12.5m, item.GetDecimal("3102"));
            Assert.Equal(-2.5m, item.GetDecimal("4331"));
            Assert.Equal(day, item.GetDate("17"));
        }
        finally { CultureInfo.CurrentCulture = before; }
    }
}
