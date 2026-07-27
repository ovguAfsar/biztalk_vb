using MappingStudio.Api.Models;

namespace MappingStudio.Api.Services;

// Library belgesinin genel bilgilerini, katmanlarını ve 1-based
// fiziksel alan pozisyonlarını doğrular.
public sealed class FixedWidthPatternLibraryValidator
    : IFixedWidthPatternLibraryValidator
{
    private static readonly HashSet<string> SupportedPositionUnits =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "character"
        };

    private static readonly HashSet<string> SupportedLineEndings =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "crlf",
            "lf"
        };

    private static readonly HashSet<string> SupportedLayoutModes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "data-only",
            "separate-lines",
            "inline-envelope"
        };

    private static readonly HashSet<string> SupportedAlignments =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "left",
            "right"
        };

    private static readonly HashSet<string> SupportedTrimModes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "none",
            "left",
            "right",
            "both"
        };

    public IReadOnlyList<string> Validate(
        FixedWidthPatternLibraryDocument library)
    {
        var errors = new List<string>();

        ValidateGeneralInformation(library, errors);

        ValidateLayer(
            "header",
            library.Layers.Header,
            required: false,
            errors);

        ValidateLayer(
            "data",
            library.Layers.Data,
            required: true,
            errors);

        ValidateLayer(
            "footer",
            library.Layers.Footer,
            required: false,
            errors);

        ValidateInstitutionCodeLocator(library, errors);

        return errors;
    }

    // Pattern seviyesindeki zorunlu alanları ve desteklenen ortak değerleri kontrol eder.
    private static void ValidateGeneralInformation(
        FixedWidthPatternLibraryDocument library,
        ICollection<string> errors)
    {
        if (string.IsNullOrWhiteSpace(library.PatternType))
        {
            errors.Add("PatternType cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(library.Variant))
        {
            errors.Add("Variant cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(library.DisplayName))
        {
            errors.Add("DisplayName cannot be empty.");
        }

        if (library.Version < 1)
        {
            errors.Add("Version must be 1 or greater.");
        }

        if (!SupportedPositionUnits.Contains(library.PositionUnit))
        {
            errors.Add(
                $"PositionUnit '{library.PositionUnit}' is not supported.");
        }

        if (string.IsNullOrWhiteSpace(library.Encoding))
        {
            errors.Add("Encoding cannot be empty.");
        }

        if (!SupportedLineEndings.Contains(library.LineEnding))
        {
            errors.Add(
                $"LineEnding '{library.LineEnding}' is not supported.");
        }

        if (!SupportedLayoutModes.Contains(library.LayoutMode))
        {
            errors.Add(
                $"LayoutMode '{library.LayoutMode}' is not supported.");
        }

        if (library.CreatedAt == default)
        {
            errors.Add("CreatedAt must be specified.");
        }

        if (library.UpdatedAt == default)
        {
            errors.Add("UpdatedAt must be specified.");
        }

        if (library.CreatedAt != default
            && library.UpdatedAt != default
            && library.UpdatedAt < library.CreatedAt)
        {
            errors.Add("UpdatedAt cannot be earlier than CreatedAt.");
        }
    }

    // Bir katmanın satır uzunluğunu, tekrar sınırlarını,
    // alanlarını ve alan çakışmalarını kontrol eder.
    private static void ValidateLayer(
        string layerName,
        FixedWidthLayerDocument? layer,
        bool required,
        ICollection<string> errors)
    {
        if (layer is null)
        {
            if (required)
            {
                errors.Add($"Layer '{layerName}' is required.");
            }

            return;
        }

        if (layer.Length < 1)
        {
            errors.Add(
                $"Layer '{layerName}' length must be 1 or greater.");
        }

        if (layer.MinOccurrences < 0)
        {
            errors.Add(
                $"Layer '{layerName}' MinOccurrences cannot be negative.");
        }

        if (layer.MaxOccurrences.HasValue
            && layer.MaxOccurrences.Value < layer.MinOccurrences)
        {
            errors.Add(
                $"Layer '{layerName}' MaxOccurrences cannot be smaller "
                + "than MinOccurrences.");
        }

        if (layer.Fields is null || layer.Fields.Count == 0)
        {
            errors.Add(
                $"Layer '{layerName}' must contain at least one field.");

            return;
        }

        ValidateFields(layerName, layer, errors);
        ValidateFieldOverlaps(layerName, layer, errors);
    }

    // Alan adlarını, 1-based pozisyonları, uzunlukları ve
    // padding/trim gibi fiziksel format ayarlarını doğrular.
        private static void ValidateFields(
        string layerName,
        FixedWidthLayerDocument layer,
        ICollection<string> errors)
    {
        var fieldNames = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < layer.Fields.Count; index++)
        {
            FixedWidthFieldDocument field = layer.Fields[index];
            string fieldPath = $"{layerName}.fields[{index}]";

            if (string.IsNullOrWhiteSpace(field.Name))
            {
                errors.Add($"{fieldPath}.name cannot be empty.");
            }
            else if (!fieldNames.Add(field.Name.Trim()))
            {
                errors.Add(
                    $"Layer '{layerName}' contains duplicate field "
                    + $"name '{field.Name}'.");
            }

            if (field.StartPosition < 1)
            {
                errors.Add(
                    $"{fieldPath}.startPosition must be 1 or greater.");
            }

            if (field.Length < 1)
            {
                errors.Add(
                    $"{fieldPath}.length must be 1 or greater.");
            }

            if (field.StartPosition >= 1 && field.Length >= 1)
            {
                long endPosition =
                    (long)field.StartPosition + field.Length - 1;

                if (endPosition > layer.Length)
                {
                    errors.Add(
                        $"Field '{field.Name}' ends at position "
                        + $"{endPosition}, but layer '{layerName}' "
                        + $"length is {layer.Length}.");
                }
            }

            if (string.IsNullOrWhiteSpace(field.Type))
            {
                errors.Add($"{fieldPath}.type cannot be empty.");
            }

            if (field.Align is not null
                && !SupportedAlignments.Contains(field.Align))
            {
                errors.Add(
                    $"{fieldPath}.align '{field.Align}' is not supported.");
            }

            if (field.PadChar is not null && field.PadChar.Length != 1)
            {
                errors.Add(
                    $"{fieldPath}.padChar must contain exactly one character.");
            }

            if (field.TrimMode is not null
                && !SupportedTrimModes.Contains(field.TrimMode))
            {
                errors.Add(
                    $"{fieldPath}.trimMode '{field.TrimMode}' "
                    + "is not supported.");
            }

            if (field.FixedValue is not null
                && field.FixedValue.Length > field.Length)
            {
                errors.Add(
                    $"{fieldPath}.fixedValue cannot be longer "
                    + "than the field length.");
            }

            if (field.AllowedValues is not null)
            {
                if (field.AllowedValues.Count == 0)
                {
                    errors.Add(
                        $"{fieldPath}.allowedValues cannot be empty when specified.");
                }

                if (field.AllowedValues.Any(value =>
                        string.IsNullOrEmpty(value)
                        || value.Length > field.Length))
                {
                    errors.Add(
                        $"{fieldPath}.allowedValues must contain non-empty values "
                        + "that fit within the field length.");
                }

                if (field.AllowedValues
                    .Distinct(StringComparer.Ordinal)
                    .Count() != field.AllowedValues.Count)
                {
                    errors.Add(
                        $"{fieldPath}.allowedValues cannot contain duplicates.");
                }
            }

            if (field.FixedValue is not null
                && field.AllowedValues is not null
                && !field.AllowedValues.Contains(
                    field.FixedValue,
                    StringComparer.Ordinal))
            {
                errors.Add(
                    $"{fieldPath}.fixedValue must be included in allowedValues.");
            }

            if (field.IsDiscriminator
                && string.IsNullOrEmpty(field.FixedValue)
                && (field.AllowedValues is null
                    || field.AllowedValues.Count == 0))
            {
                errors.Add(
                    $"{fieldPath} is a discriminator and must have "
                    + "a fixedValue or allowedValues.");
            }
        }
    }

    // Aynı katmandaki iki alanın aynı fiziksel karakteri
    // kullanmasını engeller.
    private static void ValidateFieldOverlaps(
        string layerName,
        FixedWidthLayerDocument layer,
        ICollection<string> errors)
    {
        var positionedFields = layer.Fields
            .Where(field =>
                field.StartPosition >= 1
                && field.Length >= 1)
            .OrderBy(field => field.StartPosition)
            .ThenBy(field => field.Length)
            .ToList();

        if (positionedFields.Count < 2)
        {
            return;
        }

        FixedWidthFieldDocument previousField = positionedFields[0];
        long previousEnd =
            (long)previousField.StartPosition + previousField.Length - 1;

        for (var index = 1; index < positionedFields.Count; index++)
        {
            FixedWidthFieldDocument currentField = positionedFields[index];
            long currentEnd =
                (long)currentField.StartPosition + currentField.Length - 1;

            if (currentField.StartPosition <= previousEnd)
            {
                errors.Add(
                    $"Fields '{previousField.Name}' and "
                    + $"'{currentField.Name}' overlap in layer "
                    + $"'{layerName}'.");
            }

            if (currentEnd > previousEnd)
            {
                previousField = currentField;
                previousEnd = currentEnd;
            }
        }
    }

    // Kurum kodu locator'ının var olan bir katmanı ve alanı
    // gösterdiğinden emin olur.
    private static void ValidateInstitutionCodeLocator(
        FixedWidthPatternLibraryDocument library,
        ICollection<string> errors)
    {
        FixedWidthFieldLocatorDocument? locator =
            library.InstitutionCodeLocator;

        if (locator is null)
        {
            return;
        }

        FixedWidthLayerDocument? layer =
            locator.Layer.Trim().ToLowerInvariant() switch
            {
                "header" => library.Layers.Header,
                "data" => library.Layers.Data,
                "footer" => library.Layers.Footer,
                _ => null
            };

        if (layer is null)
        {
            errors.Add(
                $"InstitutionCodeLocator layer '{locator.Layer}' "
                + "does not exist.");

            return;
        }

        bool fieldExists = layer.Fields.Any(field =>
            string.Equals(
                field.Name,
                locator.FieldName,
                StringComparison.OrdinalIgnoreCase));

        if (!fieldExists)
        {
            errors.Add(
                $"InstitutionCodeLocator field '{locator.FieldName}' "
                + $"does not exist in layer '{locator.Layer}'.");
        }
    }
}
