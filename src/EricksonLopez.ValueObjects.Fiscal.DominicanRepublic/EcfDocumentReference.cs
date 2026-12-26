// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using EricksonLopez.ValueObjects;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Represents DGII e-CF <c>InformacionReferencia</c> modification metadata required on Credit Notes (<c>E34</c>/<c>B04</c>),
/// Debit Notes (<c>E33</c>/<c>B03</c>), and replacement invoices per General Norm 05-2019 and DGII e-CF Technical Specification v1.0.
/// </summary>
public readonly record struct EcfDocumentReference :
    IValueObject<EcfDocumentReference>,
    IEquatable<EcfDocumentReference>,
    IComparable<EcfDocumentReference>,
    IComparable
{
    private readonly string? _referencedNcf;
    private readonly string? _modificationCode;

    /// <summary>
    /// Gets the referenced original NCF or e-NCF string (11-character Series B or 13-character Series E).
    /// </summary>
    public string ReferencedNcf => _referencedNcf ?? string.Empty;

    /// <summary>
    /// Gets the emission date of the referenced fiscal document.
    /// </summary>
    public DateOnly ReferenceDate { get; }

    /// <summary>
    /// Gets the normalized 2-digit DGII modification code (<c>01</c>.. <c>05</c>).
    /// </summary>
    public string ModificationCode => _modificationCode ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether this instance was initialized through <see cref="Create"/>.
    /// </summary>
    public bool IsInitialized => !string.IsNullOrEmpty(_referencedNcf);

    /// <summary>
    /// Gets a value indicating whether this instance is uninitialized (<c>default(EcfDocumentReference)</c>).
    /// </summary>
    public bool IsEmpty => string.IsNullOrEmpty(_referencedNcf);

    private EcfDocumentReference(string referencedNcf, DateOnly referenceDate, string modificationCode)
    {
        _referencedNcf = referencedNcf;
        ReferenceDate = referenceDate;
        _modificationCode = modificationCode;
    }

    /// <summary>
    /// Creates a validated <see cref="EcfDocumentReference"/> enforcing DGII Modification Code rules
    /// (including exclusive <c>05</c> applicability to <c>E32</c> consumer electronic invoices).
    /// </summary>
    /// <param name="referencedNcf">The original 11-character Series B NCF or 13-character Series E e-NCF being modified.</param>
    /// <param name="referenceDate">The calendar date of the referenced document.</param>
    /// <param name="modificationCode">DGII modification code (<c>01</c>=Cancel Total, <c>02</c>=Correct Text, <c>03</c>=Correct Amount, <c>04</c>=Contingency Replacement, <c>05</c>=E32 Consumer Reference).</param>
    /// <param name="evaluationDate">Optional current UTC/local date to guard against future-dated references.</param>
    /// <returns>A <see cref="Result{EcfDocumentReference}"/> containing the validated struct or an error.</returns>
    public static Result<EcfDocumentReference> Create(
        string? referencedNcf,
        DateOnly referenceDate,
        string? modificationCode,
        DateOnly? evaluationDate = null)
    {
        if (string.IsNullOrWhiteSpace(referencedNcf))
        {
            return Result<EcfDocumentReference>.Failure(Error.Validation(
                "EcfDocumentReference.NcfRequired", "Referenced NCF or e-NCF is required."));
        }

        ReadOnlySpan<char> ncfSpan = referencedNcf.AsSpan().Trim();
        if (ncfSpan.Length is not (11 or 13))
        {
            return Result<EcfDocumentReference>.Failure(Error.Validation(
                "EcfDocumentReference.InvalidNcf", "Referenced document is not a valid 11-character Series B NCF or 13-character Series E e-NCF."));
        }

        string trimmedNcf = ncfSpan.ToString().ToUpperInvariant();
        bool isValidEcf = trimmedNcf.Length == 13 && EncfStruct.Create(trimmedNcf).IsSuccess;
        bool isValidNcf = trimmedNcf.Length == 11 && Ncf.Create(trimmedNcf).IsSuccess;
        if (!isValidEcf && !isValidNcf)
        {
            return Result<EcfDocumentReference>.Failure(Error.Validation(
                "EcfDocumentReference.InvalidNcf", "Referenced document is not a valid Dominican NCF or e-NCF."));
        }

        if (referenceDate == DateOnly.MinValue || referenceDate == DateOnly.MaxValue)
        {
            return Result<EcfDocumentReference>.Failure(Error.Validation(
                "EcfDocumentReference.InvalidReferenceDate", "Referenced document date must be a valid initialized calendar date."));
        }

        if (string.IsNullOrWhiteSpace(modificationCode))
        {
            return Result<EcfDocumentReference>.Failure(Error.Validation(
                "EcfDocumentReference.ModificationCodeRequired", "DGII modification code is required."));
        }

        string? normalizedCode = NormalizeModificationCode(modificationCode.AsSpan().Trim());
        if (normalizedCode is null)
        {
            return Result<EcfDocumentReference>.Failure(Error.Validation(
                "EcfDocumentReference.InvalidModificationCode",
                "Modification code is invalid. Allowed codes: 01, 02, 03, 04, 05."));
        }

        bool isE32 = trimmedNcf.StartsWith("E32", StringComparison.Ordinal);
        if (normalizedCode == "05" && !isE32)
        {
            return Result<EcfDocumentReference>.Failure(Error.Validation(
                "EcfDocumentReference.Code05RequiresE32",
                "Modification code '05' is exclusively valid when referencing an E32 Electronic Consumer Invoice."));
        }

        if (evaluationDate.HasValue && referenceDate > evaluationDate.Value)
        {
            return Result<EcfDocumentReference>.Failure(Error.Validation(
                "EcfDocumentReference.FutureReferenceDate",
                "Referenced document date cannot be in the future."));
        }

        return Result<EcfDocumentReference>.Success(
            new EcfDocumentReference(trimmedNcf, referenceDate, normalizedCode));
    }

    /// <inheritdoc />
    public int CompareTo(EcfDocumentReference other)
    {
        int initCmp = IsInitialized.CompareTo(other.IsInitialized);
        if (initCmp != 0)
        {
            return initCmp;
        }

        int ncfCmp = string.Compare(ReferencedNcf, other.ReferencedNcf, StringComparison.Ordinal);
        if (ncfCmp != 0)
        {
            return ncfCmp;
        }

        int dateCmp = ReferenceDate.CompareTo(other.ReferenceDate);
        return dateCmp != 0 ? dateCmp : string.Compare(ModificationCode, other.ModificationCode, StringComparison.Ordinal);
    }

    /// <summary>
    /// Compares this instance with a specified object and returns an indication of their relative sort order.
    /// </summary>
    /// <param name="obj">An object to compare, or <see langword="null"/>.</param>
    /// <returns>A signed integer indicating the relative order of this instance and <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not an <see cref="EcfDocumentReference"/>.</exception>
    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        return obj is EcfDocumentReference other
            ? CompareTo(other)
            : throw new ArgumentException($"Object is not an {nameof(EcfDocumentReference)}.", nameof(obj));
    }

    /// <summary>Determines whether <paramref name="left"/> precedes <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> precedes <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <(EcfDocumentReference left, EcfDocumentReference right) => left.CompareTo(right) < 0;

    /// <summary>Determines whether <paramref name="left"/> precedes or equals <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> precedes or equals <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator <=(EcfDocumentReference left, EcfDocumentReference right) => left.CompareTo(right) <= 0;

    /// <summary>Determines whether <paramref name="left"/> follows <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> follows <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >(EcfDocumentReference left, EcfDocumentReference right) => left.CompareTo(right) > 0;

    /// <summary>Determines whether <paramref name="left"/> follows or equals <paramref name="right"/>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> follows or equals <paramref name="right"/>; otherwise, <see langword="false"/>.</returns>
    public static bool operator >=(EcfDocumentReference left, EcfDocumentReference right) => left.CompareTo(right) >= 0;

    /// <inheritdoc />
    public override string ToString()
        => IsEmpty ? string.Empty : $"{ReferencedNcf} ({ReferenceDate:yyyy-MM-dd}, Mod={ModificationCode})";

    private static string? NormalizeModificationCode(ReadOnlySpan<char> code) => code switch
    {
        "1" or "01" => "01",
        "2" or "02" => "02",
        "3" or "03" => "03",
        "4" or "04" => "04",
        "5" or "05" => "05",
        _ => null
    };
}
