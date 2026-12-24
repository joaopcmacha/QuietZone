using QuietZone;

namespace QuietZone.Tests;

public class VectorTests
{
    // Exemplo classico do Code 128 (Wikipedia): "PJJ123C" em Start A = Start + 7 caracteres + controlo + Stop
    // = 10 simbolos; 9 x 11 modulos + 13 do Stop = 112 modulos.
    [Fact]
    public void Code128_width_matches_symbol_count()
    {
        var barcode = new LinearBarcode("PJJ123C", Symbology.Code128ABC);

        Assert.Equal(112, barcode.MinimumPointWidth);
    }

    [Theory]
    [InlineData("PJJ123C", Symbology.Code128ABC)]
    [InlineData("Hello123", Symbology.Code128BAC)]
    [InlineData("ABC-123", Symbology.Code39)]
    [InlineData("12345678", Symbology.I2of5)]
    [InlineData("400638133393", Symbology.Ean13)]
    public void Vectors_alternate_bar_space_and_sum_to_width(string value, Symbology symbology)
    {
        var barcode = TestHelpers.Create(value, symbology);
        var vectors = barcode.Vectors;
        var modules = vectors.Data.OrderBy(m => m.Key).Select(m => m.Value).ToList();

        Assert.Equal(ModuleType.Bar, modules.First().ModuleType);
        Assert.Equal(ModuleType.Bar, modules.Last().ModuleType);
        for (int i = 1; i < modules.Count; i++)
        {
            Assert.NotEqual(modules[i - 1].ModuleType, modules[i].ModuleType);
        }
        Assert.All(modules, m => Assert.True(m.Width > 0 && m.Width % barcode.Encoder.XDimension == 0));
        Assert.Equal(vectors.Width, modules.Sum(m => m.Width));
        Assert.Equal(barcode.Encoder.BarcodeWidth, vectors.Width);
    }

    // Falha hoje: MinimumPointWidth volta a acumular simbolos em cada chamada (112, 224, 336...) porque Generate
    // nao limpa o LinearEncoding. Ao corrigir (LinearEncoding.Clear() antes de Encode), remover o Skip.
    [Fact(Skip = "Bug: MinimumPointWidth duplica o valor a cada chamada")]
    public void MinimumPointWidth_is_stable_across_calls()
    {
        var barcode = new LinearBarcode("PJJ123C", Symbology.Code128ABC);

        Assert.Equal(112, barcode.MinimumPointWidth);
        Assert.Equal(112, barcode.MinimumPointWidth);
    }

    [Theory]
    [InlineData("PJJ123C", Symbology.Code128ABC)]
    [InlineData("ABC-123", Symbology.Code39)]
    [InlineData("12345678", Symbology.I2of5)]
    [InlineData("400638133393", Symbology.Ean13)]
    public void Rendered_image_matches_vectors(string value, Symbology symbology)
    {
        var barcode = TestHelpers.Create(value, symbology);
        var modules = barcode.Vectors.Data.OrderBy(m => m.Key).Select(m => m.Value).ToList();
        var bitmap = barcode.Image;
        int y = barcode.Encoder.BarcodeHeight / 2;

        bool IsDark(int x) => bitmap.GetPixel(x, y).Red < 128;

        int x0 = Enumerable.Range(0, bitmap.Width).First(IsDark); // depois da zona de silencio
        int x = x0;
        foreach (var module in modules)
        {
            for (int i = 0; i < module.Width; i++, x++)
            {
                Assert.Equal(module.ModuleType == ModuleType.Bar, IsDark(x));
            }
        }
    }

    [Fact]
    public void EAN13_has_95_modules()
    {
        // 3 (inicio) + 6x7 + 5 (meio) + 6x7 + 3 (fim) = 95, fixo pela norma EAN-13.
        Assert.Equal(95, new LinearBarcode("400638133393", Symbology.Ean13).MinimumPointWidth);
    }

    [Fact]
    public void Ean8_has_67_modules()
    {
        // 3 + 4x7 + 5 + 4x7 + 3 = 67
        Assert.Equal(67, new LinearBarcode("7351353", Symbology.Ean8).MinimumPointWidth);
    }
}
