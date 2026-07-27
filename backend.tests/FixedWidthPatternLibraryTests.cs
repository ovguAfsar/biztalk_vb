using MappingStudio.Api.Data;
using MappingStudio.Api.Models;
using MappingStudio.Api.Pipelines.FixedWidth;
using MappingStudio.Api.Services;
using Xunit;

namespace MappingStudio.Api.Tests;

public sealed class FixedWidthPatternLibraryTests
{
    public static TheoryData<FixedWidthPatternLibraryDocument>
        DefaultLibraries =>
        new()
        {
            FixedWidthPatternLibraryDefaults.CreateMaas(),
            FixedWidthPatternLibraryDefaults.CreateMtv(),
            FixedWidthPatternLibraryDefaults.CreateTos511(),
            FixedWidthPatternLibraryDefaults.CreateTos519()
        };

    [Theory]
    [MemberData(nameof(DefaultLibraries))]
    public void DefaultLibrary_DefinitionPassesValidation(
        FixedWidthPatternLibraryDocument library)
    {
        var validator = new FixedWidthPatternLibraryValidator();

        var errors = validator.Validate(library);

        Assert.Empty(errors);
    }

    [Fact]
    public void MaasParser_UsesOneBasedPositions()
    {
        var library = FixedWidthPatternLibraryDefaults.CreateMaas();
        var line = BuildLine(
            library.Layers.Data,
            new Dictionary<string, string>
            {
                ["subeKodu"] = "002",
                ["kurumKodu"] = "4C",
                ["hesapNo"] = "12345678901234567",
                ["tc"] = "12345678901",
                ["ayKodu"] = "08",
                ["tutar"] = "000000000001250.50",
                ["maasTuru"] = "M",
                ["iban"] = "TR120006200000000000000001"
            });

        var result = new FixedWidthParser().Parse(line, library);

        var record = Assert.Single(result.DataRecords);
        Assert.Equal("002", record["subeKodu"]);
        Assert.Equal("4C", record["kurumKodu"]);
        Assert.Equal("12345678901234567", record["hesapNo"]);
        Assert.Equal("M", record["maasTuru"]);
        Assert.Equal("4C", result.InstitutionCode);
    }

    [Fact]
    public void MaasParser_AllowsMissingInstitutionCode()
    {
        var library = FixedWidthPatternLibraryDefaults.CreateMaas();
        var line = BuildLine(
            library.Layers.Data,
            new Dictionary<string, string>
            {
                ["subeKodu"] = "002",
                ["kurumKodu"] = "  ",
                ["hesapNo"] = "12345678901234567",
                ["tc"] = "12345678901",
                ["ayKodu"] = "08",
                ["tutar"] = "000000000001250.50",
                ["maasTuru"] = "M",
                ["iban"] = "TR120006200000000000000001"
            });

        var result = new FixedWidthParser().Parse(line, library);

        Assert.Null(result.InstitutionCode);
        Assert.Single(result.DataRecords);
    }

    [Fact]
    public void MtvParser_ParsesHeaderDataAndFooter()
    {
        var library = FixedWidthPatternLibraryDefaults.CreateMtv();
        var header = BuildLine(
            library.Layers.Header!,
            new Dictionary<string, string>
            {
                ["kayitTipi"] = "H",
                ["subeKodu"] = "34718",
                ["kurumKodu"] = "36363",
                ["dosyaTarihi"] = "20260716",
                ["kurumHesapNo"] = "12345671234567889"
            });
        var data = BuildLine(
            library.Layers.Data,
            CreateMtvDataValues());
        var footer = BuildLine(
            library.Layers.Footer!,
            new Dictionary<string, string>
            {
                ["kayitTipi"] = "F",
                ["toplamKisi"] = "000001",
                ["toplamMiktar"] = "000000000000015000.00"
            });

        var result = new FixedWidthParser().Parse(
            string.Join('\n', header, data, footer),
            library);

        Assert.Single(result.HeaderRecords);
        Assert.Single(result.DataRecords);
        Assert.Single(result.FooterRecords);
        Assert.Equal("36363", result.InstitutionCode);
        Assert.Equal(
            "00158027321636102",
            result.DataRecords[0]["musteriHesapNo"]);
    }

    [Fact]
    public void Tos511Parser_ParsesInlineEnvelope()
    {
        var library = FixedWidthPatternLibraryDefaults.CreateTos511();
        var header = BuildLine(
            library.Layers.Header!,
            CreateTosHeaderValues());
        var data = BuildLine(
            library.Layers.Data,
            CreateTosDataValues());
        var footer = BuildLine(
            library.Layers.Footer!,
            CreateTosFooterValues());

        var result = new FixedWidthParser().Parse(
            header + data + footer,
            library);

        Assert.Single(result.HeaderRecords);
        Assert.Single(result.DataRecords);
        Assert.Single(result.FooterRecords);
        Assert.Equal("12345", result.InstitutionCode);
        Assert.Equal("D", result.DataRecords[0]["kayitTipi"]);
    }

    [Fact]
    public void Parser_RejectsWrongPhysicalLength()
    {
        var library = FixedWidthPatternLibraryDefaults.CreateMtv();

        var exception = Assert.Throws<FixedWidthParseException>(
            () => new FixedWidthParser().Parse("Hwrong", library));

        Assert.NotEmpty(exception.Errors);
    }

    private static string BuildLine(
        FixedWidthLayerDocument layer,
        IReadOnlyDictionary<string, string> values)
    {
        var characters = Enumerable.Repeat(' ', layer.Length).ToArray();

        foreach (var field in layer.Fields)
        {
            var value = values.TryGetValue(field.Name, out var supplied)
                ? supplied
                : field.FixedValue ?? string.Empty;
            var padCharacter = string.IsNullOrEmpty(field.PadChar)
                ? ' '
                : field.PadChar[0];
            var normalized = string.Equals(
                field.Align,
                "right",
                StringComparison.OrdinalIgnoreCase)
                ? value.PadLeft(field.Length, padCharacter)
                : value.PadRight(field.Length, padCharacter);

            Assert.True(normalized.Length <= field.Length);
            normalized = normalized[..field.Length];

            for (var index = 0; index < normalized.Length; index++)
            {
                characters[field.StartPosition - 1 + index] =
                    normalized[index];
            }
        }

        return new string(characters);
    }

    private static Dictionary<string, string> CreateMtvDataValues()
    {
        return new Dictionary<string, string>
        {
            ["kayitTipi"] = "D",
            ["musteriHesapNo"] = "00158027321636102",
            ["kurumMusteriAdi"] = "ZEHRA YILMAZ",
            ["vergiNoTCKimlik"] = "10852295775",
            ["plakaNo"] = "34ABC123",
            ["vergiYili"] = "2026",
            ["taksitNo"] = "01",
            ["tutar"] = "000000000000015000.00",
            ["aciklama"] = "MTV Odemesi",
            ["adres"] = "ANKARA CANKAYA",
            ["telefon"] = "5321234567",
            ["subeKodu"] = "00002",
            ["tahakkukFisNo"] = "THK2026000000000001",
            ["vergiDairesiKodu"] = "034001"
        };
    }

    private static Dictionary<string, string> CreateTosHeaderValues()
    {
        return new Dictionary<string, string>
        {
            ["kayitTipi"] = "H",
            ["dosyaTarihi"] = "20260723",
            ["bankaKodu"] = "0015",
            ["kurumKodu"] = "12345",
            ["kurumHesapNo"] = "12345678901234567890123456",
            ["subeKodu"] = "00001"
        };
    }

    private static Dictionary<string, string> CreateTosDataValues()
    {
        return new Dictionary<string, string>
        {
            ["kayitTipi"] = "D",
            ["odemeTarihi"] = "20260723",
            ["alacakliHesap"] = "12345678901234567890123456",
            ["miktar"] = "000000000000001250.50",
            ["dovizCinsi"] = "TRY",
            ["alacakliAdSoyadi"] = "ZEHRA YILMAZ",
            ["islemKodu"] = "00",
            ["kaynakHesapNo"] = "98765432109876543210987654"
        };
    }

    private static Dictionary<string, string> CreateTosFooterValues()
    {
        return new Dictionary<string, string>
        {
            ["kayitTipi"] = "F",
            ["bankaKodu"] = "0015",
            ["toplamIslemAdedi"] = "000001",
            ["toplamTutar"] = "000000000000001250.50"
        };
    }
}
