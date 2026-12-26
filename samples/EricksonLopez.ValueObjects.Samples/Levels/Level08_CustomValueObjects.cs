// Copyright © Erickson Lopez. MIT License.
using System;
using System.Text.Json;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Attributes;
using EricksonLopez.ValueObjects.Serialization.Json;

namespace EricksonLopez.ValueObjects.Samples.Levels;

/// <summary>
/// Level 08: Custom Value Object Creation, Extensibility, Attributes, and Extensible JSON Converters.
/// </summary>
public sealed class Level08_CustomValueObjects : ILevel
{
    /// <inheritdoc />
    public int LevelNumber => 8;

    /// <inheritdoc />
    public string Title => "Custom Extensibility & Seam Replacement";

    /// <inheritdoc />
    public Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n===============================================================================");
        Console.WriteLine(" [LEVEL 08] EXTENSIBILITY: CUSTOM VALUE OBJECTS, ATTRIBUTES, AND JSON");
        Console.WriteLine("===============================================================================");
        Console.ResetColor();

        Console.WriteLine("[1. IValueObject & IValueObject<TSelf> — Interface Contracts]");
        IValueObject emailAsInterface = Email.Create("demo@ericksonlopez.dev").Value;
        Money money1 = Money.Create(100.00m, "USD").Value;
        Money money2 = Money.Create(100.00m, "USD").Value;
        IValueObject<Money> moneyAsTyped = money1;
        Console.WriteLine($"  - Email implements IValueObject: {emailAsInterface is IValueObject}");
        Console.WriteLine($"  - Money implements IValueObject<Money>: {moneyAsTyped is IValueObject<Money>}, Equals={money1.Equals(money2)}");

        Console.WriteLine("\n[2. Custom StringValueObject<TSelf> with [SensitiveData] PII Masking]");
        ApiKey apiKey = ApiKey.Create("sk-demo-abc123-ephemeral-token").Value;
        Console.WriteLine($"  - Real value       : {apiKey.Value}");
        Console.WriteLine($"  - ToString() masked: {apiKey}");

        Console.WriteLine("\n[3. Custom VO with [RegulatoryRule] — Legal Traceability]");
        IsinCode isin = IsinCode.Create("US0378331005").Value;
        Result<IsinCode> isinBad = IsinCode.Create("INVALID");
        Console.WriteLine($"  - Valid ISIN: {isin.Value}, Invalid IsFailure={isinBad.IsFailure} [{isinBad.Error.Code}]");

        Console.WriteLine("\n[4. Custom StringValueObject<TSelf> & Composite ValueObject]");
        ProjectCode projectCode = ProjectCode.Create("  prj-2026-cloud-migration  ").Value;
        ProjectCode projectCode2 = ProjectCode.Create("PRJ-2026-DATA-MIGRATION").Value;
        Console.WriteLine($"  - ProjectCode={projectCode.Value}, CompareTo={projectCode.CompareTo(projectCode2)}");

        GeoCoordinate geo = GeoCoordinate.Create(18.4861, -69.9312).Value;
        Result<GeoCoordinate> geoInvalid = GeoCoordinate.Create(95.0, 0.0);
        Console.WriteLine($"  - GeoCoordinate={geo}, Lat=95 IsFailure={geoInvalid.IsFailure} [{geoInvalid.Error.Code}]");

        Console.WriteLine("\n[5. Extensible JSON Converters]");
        var options = new JsonSerializerOptions { WriteIndented = false };
        options.Converters.Add(new ProjectCodeJsonConverter());
        options.Converters.Add(new BatchSequenceJsonConverter());
        options.Converters.Add(new LedgerTagJsonConverter());

        string codeJson = JsonSerializer.Serialize(projectCode, options);
        ProjectCode? codeBack = JsonSerializer.Deserialize<ProjectCode>(codeJson, options);

        BatchSequence seq = BatchSequence.Create(42).Value;
        string seqJson = JsonSerializer.Serialize(seq, options);
        BatchSequence? seqBack = JsonSerializer.Deserialize<BatchSequence>(seqJson, options);

        LedgerTag tag = LedgerTag.Create("GL-2026").Value;
        string tagJson = JsonSerializer.Serialize(tag, options);
        LedgerTag tagBack = JsonSerializer.Deserialize<LedgerTag>(tagJson, options);

        Console.WriteLine($"  - StringValueObjectJsonConverter       : {codeJson} -> {codeBack?.Value}");
        Console.WriteLine($"  - SingleValueObjectJsonConverter       : {seqJson} -> {seqBack?.Value}");
        Console.WriteLine($"  - StructStringValueObjectJsonConverter : {tagJson} -> {tagBack.Code}");

        return Task.CompletedTask;
    }

    [SensitiveData(mask: "sk-***")]
    private sealed record ApiKey : StringValueObject<ApiKey>
    {
        protected override bool IsSensitive => true;
        protected override string Mask => "sk-***";

        private ApiKey(string value) : base(value) { }

        public static Result<ApiKey> Create(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return Result<ApiKey>.Failure(Error.Validation("ApiKey.Required", "API key is required."));

            string trimmed = value.Trim();
            if (trimmed.Length < 10)
                return Result<ApiKey>.Failure(Error.Validation("ApiKey.TooShort", "API key must be at least 10 characters."));

            if (!trimmed.StartsWith("sk-", StringComparison.Ordinal))
                return Result<ApiKey>.Failure(Error.Validation("ApiKey.InvalidPrefix", "API key must start with 'sk-'."));

            return Result<ApiKey>.Success(new ApiKey(trimmed));
        }
    }

    [RegulatoryRule("ISO-6166")]
    private sealed record IsinCode : StringValueObject<IsinCode>
    {
        private IsinCode(string value) : base(value) { }

        public static Result<IsinCode> Create(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return Result<IsinCode>.Failure(Error.Validation("IsinCode.Required", "ISIN code is required."));

            string normalized = value.Trim().ToUpperInvariant();
            if (normalized.Length != 12)
                return Result<IsinCode>.Failure(Error.Validation("IsinCode.InvalidLength", "ISIN must be exactly 12 characters."));

            foreach (char c in normalized)
            {
                if (!char.IsLetterOrDigit(c))
                    return Result<IsinCode>.Failure(Error.Validation("IsinCode.InvalidChars", "ISIN must contain only letters and digits."));
            }

            return Result<IsinCode>.Success(new IsinCode(normalized));
        }
    }

    [ValueObject(GenerateConversionOperators = false, GeneratePersistenceHooks = false)]
    private sealed record ProjectCode : StringValueObject<ProjectCode>
    {
        private ProjectCode(string value) : base(value) { }

        public static Result<ProjectCode> Create(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return Result<ProjectCode>.Failure(Error.Validation("ProjectCode.Required", "Project code cannot be empty."));

            string normalized = value.Trim().ToUpperInvariant();
            if (!normalized.StartsWith("PRJ-", StringComparison.Ordinal))
                return Result<ProjectCode>.Failure(Error.Validation("ProjectCode.InvalidFormat", "Project code must start with 'PRJ-'."));

            return Result<ProjectCode>.Success(new ProjectCode(normalized));
        }
    }

    private sealed record BatchSequence : SingleValueObject<BatchSequence, int>
    {
        private BatchSequence(int value) : base(value) { }

        public static Result<BatchSequence> Create(int value) =>
            value > 0
                ? Result<BatchSequence>.Success(new BatchSequence(value))
                : Result<BatchSequence>.Failure(Error.Validation("BatchSequence.Positive", "Sequence must be positive."));
    }

    private readonly record struct LedgerTag
    {
        public string Code { get; }
        public bool IsInitialized { get; }

        private LedgerTag(string code)
        {
            Code = code;
            IsInitialized = true;
        }

        public static Result<LedgerTag> Create(string? value) =>
            string.IsNullOrWhiteSpace(value)
                ? Result<LedgerTag>.Failure(Error.Validation("LedgerTag.Required", "Ledger tag is required."))
                : Result<LedgerTag>.Success(new LedgerTag(value.Trim().ToUpperInvariant()));
    }

    private sealed record GeoCoordinate : ValueObject
    {
        public double Latitude { get; }
        public double Longitude { get; }

        private GeoCoordinate(double latitude, double longitude)
        {
            Latitude = latitude;
            Longitude = longitude;
        }

        public static Result<GeoCoordinate> Create(double latitude, double longitude)
        {
            if (latitude is < -90.0 or > 90.0)
                return Result<GeoCoordinate>.Failure(Error.Validation("GeoCoordinate.InvalidLatitude", "Latitude must be between -90 and 90."));

            if (longitude is < -180.0 or > 180.0)
                return Result<GeoCoordinate>.Failure(Error.Validation("GeoCoordinate.InvalidLongitude", "Longitude must be between -180 and 180."));

            return Result<GeoCoordinate>.Success(new GeoCoordinate(latitude, longitude));
        }

        public override string ToString() => $"({Latitude:F4}, {Longitude:F4})";
    }

    private sealed class ProjectCodeJsonConverter : StringValueObjectJsonConverter<ProjectCode>
    {
        protected override Result<ProjectCode> CreateInstance(string value) => ProjectCode.Create(value);
    }

    private sealed class BatchSequenceJsonConverter : SingleValueObjectJsonConverter<BatchSequence, int>
    {
        protected override Result<BatchSequence> CreateInstance(int value) => BatchSequence.Create(value);
    }

    private sealed class LedgerTagJsonConverter : StructStringValueObjectJsonConverter<LedgerTag>
    {
        protected override bool IsInitialized(LedgerTag value) => value.IsInitialized;
        protected override Result<LedgerTag> CreateInstance(string value) => LedgerTag.Create(value);
        protected override string FormatValue(LedgerTag value) => value.Code;
    }
}
