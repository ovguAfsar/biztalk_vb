using MappingStudio.Api.Models;
using MongoDB.Bson;

namespace MappingStudio.Api.Data;

/// <summary>
/// Mevcut çalışan sabit genişlikli şemalardan Library kayıtları üretir.
/// Bütün fiziksel başlangıç pozisyonları 1-based olarak tanımlanır.
/// </summary>
public static class FixedWidthPatternLibraryDefaults
{
    public static FixedWidthPatternLibraryDocument CreateMaas()
    {
        var now = DateTime.UtcNow;

        return new FixedWidthPatternLibraryDocument
        {
            Id = ObjectId.GenerateNewId().ToString(),
            PatternType = "maas",
            Variant = "standard-81",
            DisplayName = "Maaş Standart 81",
            Version = 1,
            IsActive = true,
            PositionUnit = "character",
            Encoding = "utf-8",
            LineEnding = "lf",
            LayoutMode = "data-only",
            Layers = new FixedWidthPatternLayersDocument
            {
                Header = null,
                Data = new FixedWidthLayerDocument
                {
                    Length = 81,
                    MinOccurrences = 1,
                    MaxOccurrences = null,
                    Fields =
                    [
                        Field(
                            name: "subeKodu",
                            displayName: "Şube Kodu",
                            startPosition: 1,
                            length: 3,
                            required: false,
                            align: "right",
                            padChar: "0"),
                        Field(
                            name: "kurumKodu",
                            displayName: "Kurum Kodu",
                            startPosition: 4,
                            length: 2,
                            required: true,
                            align: "left",
                            padChar: " "),
                        Field(
                            name: "hesapNo",
                            displayName: "Müşteri Hesap Numarası",
                            startPosition: 6,
                            length: 17,
                            required: true,
                            align: "right",
                            padChar: "0"),
                        Field(
                            name: "tc",
                            displayName: "TC Kimlik Numarası",
                            startPosition: 23,
                            length: 11,
                            required: true,
                            align: "right",
                            padChar: "0"),
                        Field(
                            name: "ayKodu",
                            displayName: "Ay Kodu",
                            startPosition: 35,
                            length: 2,
                            required: false,
                            align: "right",
                            padChar: "0"),
                        Field(
                            name: "tutar",
                            displayName: "Maaş Tutarı",
                            startPosition: 37,
                            length: 18,
                            type: "number",
                            required: true,
                            align: "right",
                            padChar: "0",
                            format: "amount-18-2"),
                        Field(
                            name: "maasTuru",
                            displayName: "Maaş Türü",
                            startPosition: 55,
                            length: 1,
                            required: true,
                            fixedValue: "M",
                            isDiscriminator: true),
                        Field(
                            name: "iban",
                            displayName: "IBAN No",
                            startPosition: 56,
                            length: 26,
                            required: false,
                            align: "left",
                            padChar: " ")
                    ]
                },
                Footer = null
            },
            InstitutionCodeLocator = new FixedWidthFieldLocatorDocument
            {
                Layer = "data",
                FieldName = "kurumKodu"
            },
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public static FixedWidthPatternLibraryDocument CreateMtv()
    {
        var now = DateTime.UtcNow;

        return new FixedWidthPatternLibraryDocument
        {
            Id = ObjectId.GenerateNewId().ToString(),
            PatternType = "vergi_mtv",
            Variant = "standard-237",
            DisplayName = "MTV Standart 237",
            Version = 1,
            IsActive = true,
            PositionUnit = "character",
            Encoding = "utf-8",
            LineEnding = "lf",
            LayoutMode = "separate-lines",
            Layers = new FixedWidthPatternLayersDocument
            {
                Header = new FixedWidthLayerDocument
                {
                    Length = 36,
                    MinOccurrences = 1,
                    MaxOccurrences = 1,
                    Fields =
                    [
                        Field(
                            name: "kayitTipi",
                            displayName: "Kayıt Tipi",
                            startPosition: 1,
                            length: 1,
                            required: true,
                            fixedValue: "H",
                            isDiscriminator: true),
                        Field(
                            name: "subeKodu",
                            displayName: "Şube Kodu",
                            startPosition: 2,
                            length: 5,
                            required: true,
                            align: "right",
                            padChar: "0"),
                        Field(
                            name: "kurumKodu",
                            displayName: "Kurum Kodu",
                            startPosition: 7,
                            length: 5,
                            required: true,
                            align: "right",
                            padChar: "0"),
                        Field(
                            name: "dosyaTarihi",
                            displayName: "Dosya Tarihi",
                            startPosition: 12,
                            length: 8,
                            type: "date",
                            required: true,
                            align: "right",
                            padChar: "0",
                            format: "yyyyMMdd"),
                        Field(
                            name: "kurumHesapNo",
                            displayName: "Kurum Hesap Numarası",
                            startPosition: 20,
                            length: 17,
                            required: true,
                            align: "right",
                            padChar: "0")
                    ]
                },
                Data = new FixedWidthLayerDocument
                {
                    Length = 237,
                    MinOccurrences = 1,
                    MaxOccurrences = null,
                    Fields =
                    [
                        Field(
                            name: "kayitTipi",
                            displayName: "Kayıt Tipi",
                            startPosition: 1,
                            length: 1,
                            required: true,
                            fixedValue: "D",
                            isDiscriminator: true),
                        Field(
                            name: "musteriHesapNo",
                            displayName: "Müşteri Hesap No",
                            startPosition: 2,
                            length: 17,
                            required: true,
                            align: "right",
                            padChar: "0"),
                        Field(
                            name: "kurumMusteriAdi",
                            displayName: "Kurum Müşteri Adı",
                            startPosition: 19,
                            length: 30,
                            required: false,
                            align: "left",
                            padChar: " "),
                        Field(
                            name: "vergiNoTCKimlik",
                            displayName: "Vergi No / TC Kimlik",
                            startPosition: 49,
                            length: 11,
                            required: true,
                            align: "right",
                            padChar: "0"),
                        Field(
                            name: "plakaNo",
                            displayName: "Plaka No",
                            startPosition: 60,
                            length: 10,
                            required: true,
                            align: "left",
                            padChar: " "),
                        Field(
                            name: "vergiYili",
                            displayName: "Vergi Yılı",
                            startPosition: 70,
                            length: 4,
                            required: true,
                            align: "right",
                            padChar: "0"),
                        Field(
                            name: "taksitNo",
                            displayName: "Taksit No",
                            startPosition: 74,
                            length: 2,
                            required: true,
                            align: "right",
                            padChar: "0"),
                        Field(
                            name: "tutar",
                            displayName: "Tutar",
                            startPosition: 76,
                            length: 21,
                            type: "number",
                            required: true,
                            align: "right",
                            padChar: "0",
                            format: "amount-21-2"),
                        Field(
                            name: "aciklama",
                            displayName: "Açıklama",
                            startPosition: 97,
                            length: 50,
                            required: false,
                            align: "left",
                            padChar: " "),
                        Field(
                            name: "adres",
                            displayName: "Adres",
                            startPosition: 147,
                            length: 50,
                            required: false,
                            align: "left",
                            padChar: " "),
                        Field(
                            name: "telefon",
                            displayName: "Telefon",
                            startPosition: 197,
                            length: 10,
                            required: false,
                            align: "left",
                            padChar: " "),
                        Field(
                            name: "subeKodu",
                            displayName: "Şube Kodu",
                            startPosition: 207,
                            length: 5,
                            required: false,
                            align: "right",
                            padChar: "0"),
                        Field(
                            name: "tahakkukFisNo",
                            displayName: "Tahakkuk Fiş No",
                            startPosition: 212,
                            length: 20,
                            required: false,
                            align: "left",
                            padChar: " "),
                        Field(
                            name: "vergiDairesiKodu",
                            displayName: "Vergi Dairesi Kodu",
                            startPosition: 232,
                            length: 6,
                            required: false,
                            align: "right",
                            padChar: "0")
                    ]
                },
                Footer = new FixedWidthLayerDocument
                {
                    Length = 28,
                    MinOccurrences = 1,
                    MaxOccurrences = 1,
                    Fields =
                    [
                        Field(
                            name: "kayitTipi",
                            displayName: "Kayıt Tipi",
                            startPosition: 1,
                            length: 1,
                            required: true,
                            fixedValue: "F",
                            isDiscriminator: true),
                        Field(
                            name: "toplamKisi",
                            displayName: "Toplam Kişi",
                            startPosition: 2,
                            length: 6,
                            type: "number",
                            required: true,
                            align: "right",
                            padChar: "0"),
                        Field(
                            name: "toplamMiktar",
                            displayName: "Toplam Miktar",
                            startPosition: 8,
                            length: 21,
                            type: "number",
                            required: true,
                            align: "right",
                            padChar: "0",
                            format: "amount-21-2")
                    ]
                }
            },
            InstitutionCodeLocator = new FixedWidthFieldLocatorDocument
            {
                Layer = "header",
                FieldName = "kurumKodu"
            },
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    // Resmî TÖS dokümanı bulunmadığı için bu iki tanım mevcut frontend
    // şeması ve backend writer davranışından taşınmıştır.
    public static FixedWidthPatternLibraryDocument CreateTos511()
    {
        return CreateTos(
            variant: "satir-bazli-511",
            displayName: "TÖS Satır Bazlı 511",
            dataLength: 511,
            layoutMode: "inline-envelope",
            variantFields:
            [
                Field("kaynakHesapNo", "Kaynak Hesap No", 443, 26, true),
                Field("durumKodu", "Durum Kodu", 480, 2, false),
                Field("eftReference", "EFT Referans No", 482, 30, false)
            ]);
    }

    public static FixedWidthPatternLibraryDocument CreateTos519()
    {
        return CreateTos(
            variant: "aad-519",
            displayName: "TÖS Geniş AAD 519",
            dataLength: 519,
            layoutMode: "separate-lines",
            variantFields:
            [
                Field("durumKodu", "Durum Kodu", 488, 2, false),
                Field("eftReference", "EFT Referans No", 490, 30, false)
            ]);
    }

    private static FixedWidthPatternLibraryDocument CreateTos(
        string variant,
        string displayName,
        int dataLength,
        string layoutMode,
        IReadOnlyList<FixedWidthFieldDocument> variantFields)
    {
        var now = DateTime.UtcNow;
        var dataFields = CreateTosCommonDataFields();
        dataFields.AddRange(variantFields);

        return new FixedWidthPatternLibraryDocument
        {
            Id = ObjectId.GenerateNewId().ToString(),
            PatternType = "tos",
            Variant = variant,
            DisplayName = displayName,
            Version = 1,
            IsActive = true,
            PositionUnit = "character",
            Encoding = "utf-8",
            LineEnding = "lf",
            LayoutMode = layoutMode,
            Layers = new FixedWidthPatternLayersDocument
            {
                Header = CreateTosHeaderLayer(),
                Data = new FixedWidthLayerDocument
                {
                    Length = dataLength,
                    MinOccurrences = 1,
                    MaxOccurrences = null,
                    Fields = dataFields
                },
                Footer = CreateTosFooterLayer()
            },
            InstitutionCodeLocator = new FixedWidthFieldLocatorDocument
            {
                Layer = "header",
                FieldName = "kurumKodu"
            },
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    private static FixedWidthLayerDocument CreateTosHeaderLayer()
    {
        return new FixedWidthLayerDocument
        {
            Length = 49,
            MinOccurrences = 1,
            MaxOccurrences = 1,
            Fields =
            [
                Field("kayitTipi", "Kayıt Tipi", 1, 1, true,
                    fixedValue: "H", isDiscriminator: true),
                Field("dosyaTarihi", "Dosya Tarihi", 2, 8, true,
                    type: "date", align: "right", padChar: "0",
                    format: "yyyyMMdd"),
                Field("bankaKodu", "Banka Kodu", 10, 4, true,
                    align: "right", padChar: "0", fixedValue: "0015"),
                Field("kurumKodu", "Kurum Kodu", 14, 5, true,
                    align: "right", padChar: "0"),
                Field("kurumHesapNo", "Kurum Hesap Numarası", 19, 26, true,
                    align: "left", padChar: " "),
                Field("subeKodu", "Şube Kodu", 45, 5, true,
                    align: "right", padChar: "0")
            ]
        };
    }

    private static List<FixedWidthFieldDocument> CreateTosCommonDataFields()
    {
        return
        [
            Field("kayitTipi", "Kayıt Tipi", 1, 1, true,
                fixedValue: "D", allowedValues: ["D", "I"],
                isDiscriminator: true),
            Field("odemeTarihi", "Ödeme Tarihi", 2, 8, true,
                type: "date", format: "yyyyMMdd"),
            Field("alacakliBanka", "Alacaklı Banka Kodu", 10, 4, false),
            Field("alacakliSube", "Alacaklı Şube Kodu", 14, 5, false),
            Field("alacakliHesap", "Alacaklı Hesap Numarası", 19, 26, true),
            Field("miktar", "Ödeme Miktarı", 45, 21, true,
                type: "number", align: "right", padChar: "0",
                format: "amount-21-2"),
            Field("dovizCinsi", "Döviz Cinsi", 66, 3, true),
            Field("aciklama", "Hareket Açıklaması", 69, 100, false),
            Field("alacakliAdSoyadi", "Alacaklı Adı Soyadı", 169, 40, true),
            Field("alacakliAdresi", "Alacaklı Adresi", 209, 50, false),
            Field("alacakliTelefonu", "Alacaklı Telefonu", 259, 20, false),
            Field("alacakliVergiNo", "Alacaklı Vergi No / TCKN", 279, 11, false),
            Field("alacakliVergiDairesi", "Alacaklı Vergi Dairesi", 290, 15, false),
            Field("alacakliMusteriNo", "Alacaklı Müşteri No", 305, 10, false),
            Field("alacakliBabaAdi", "Alacaklı Baba Adı", 315, 20, false),
            Field("alacakliEmail", "Alacaklı E-posta", 335, 50, false),
            Field("referans", "Referans No", 385, 16, false),
            Field("parametre", "Parametre", 401, 40, false),
            Field("islemKodu", "İşlem Kodu", 441, 2, false,
                fixedValue: "00")
        ];
    }

    private static FixedWidthLayerDocument CreateTosFooterLayer()
    {
        return new FixedWidthLayerDocument
        {
            Length = 32,
            MinOccurrences = 1,
            MaxOccurrences = 1,
            Fields =
            [
                Field("kayitTipi", "Kayıt Tipi", 1, 1, true,
                    fixedValue: "F", isDiscriminator: true),
                Field("bankaKodu", "Banka Kodu", 2, 4, true,
                    align: "right", padChar: "0", fixedValue: "0015"),
                Field("toplamIslemAdedi", "Toplam İşlem Adedi", 6, 6, true,
                    type: "number", align: "right", padChar: "0"),
                Field("toplamTutar", "Toplam Tutar", 12, 21, true,
                    type: "number", align: "right", padChar: "0",
                    format: "amount-21-2")
            ]
        };
    }

    private static FixedWidthFieldDocument Field(
        string name,
        string displayName,
        int startPosition,
        int length,
        bool required,
        string type = "text",
        string? align = null,
        string? padChar = null,
        string? format = null,
        string? fixedValue = null,
        List<string>? allowedValues = null,
        bool isDiscriminator = false)
    {
        return new FixedWidthFieldDocument
        {
            Name = name,
            DisplayName = displayName,
            StartPosition = startPosition,
            Length = length,
            Type = type,
            Required = required,
            Align = align,
            PadChar = padChar,
            TrimMode = align == "left" ? "right" : "both",
            Format = format,
            FixedValue = fixedValue,
            AllowedValues = allowedValues,
            IsDiscriminator = isDiscriminator
        };
    }
}
