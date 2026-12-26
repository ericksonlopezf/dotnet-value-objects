// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using System.Text;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents an immutable hierarchical tree node path using the Materialized Path pattern (e.g. <c>/1/4/12/</c>).
/// </summary>
public sealed record HierarchyPath : StringValueObject<HierarchyPath>
{
    private const int MaxPathLength = 4096;
    private const int MaxDepth = 64;
    private static readonly HierarchyPath RootInstance = new("/");

    /// <summary>Represents the root level path constant (<c>/</c>).</summary>
    public static HierarchyPath RootConstant => RootInstance;

    /// <summary>
    /// Creates a root-level <see cref="HierarchyPath"/>, optionally initializing with the specified child segment.
    /// </summary>
    /// <param name="initialSegment">An optional root child segment (e.g. <c>"dept_1"</c> producing <c>"/dept_1/"</c>).</param>
    /// <returns>A new <see cref="HierarchyPath"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="initialSegment"/> contains invalid characters or traversal tokens.</exception>
    public static HierarchyPath Root(string? initialSegment = null)
    {
        if (initialSegment is null || string.IsNullOrWhiteSpace(initialSegment))
        {
            return RootInstance;
        }

        if (initialSegment.Length > MaxPathLength)
        {
            throw new ArgumentException("Initial segment exceeds maximum hierarchy path length.", nameof(initialSegment));
        }

        string sanitized = Sanitize(initialSegment);
        Result<string> validated = ValidateRawSegment(sanitized);
        if (validated.IsFailure)
        {
            throw new ArgumentException(validated.Error.Description, nameof(initialSegment));
        }

        string clean = validated.Value;
        if (1 + clean.Length + 1 > MaxPathLength)
        {
            throw new ArgumentException("Initial segment exceeds maximum hierarchy path length.", nameof(initialSegment));
        }

        return new HierarchyPath($"/{clean}/");
    }

    private HierarchyPath(string value) : base(value) { }

    /// <summary>Gets the hierarchy depth level (root is 0, /1/ is 1, /1/4/ is 2).</summary>
    public int Depth => Value == "/" ? 0 : Value.Count(static c => c == '/') - 1;

    /// <summary>Gets a value indicating whether this path represents the root node.</summary>
    public bool IsRoot => Value == "/";

    /// <summary>Gets the parent <see cref="HierarchyPath"/>, or <see langword="null"/> if this is the root path.</summary>
    public HierarchyPath? Parent
    {
        get
        {
            if (IsRoot)
            {
                return null;
            }

            string trimmed = Value[..^1];
            int lastSlash = trimmed.LastIndexOf('/');
            return new HierarchyPath(Value[..(lastSlash + 1)]);
        }
    }

    /// <summary>
    /// Sanitizes an input string to be a valid path segment.
    /// </summary>
    /// <param name="segment">The path segment to sanitize.</param>
    /// <returns>The sanitized path segment string.</returns>
    public static string Sanitize(string? segment) =>
        segment is null || string.IsNullOrWhiteSpace(segment) ? string.Empty : segment.Replace('/', '_').Trim();

    /// <summary>
    /// Creates a validated <see cref="HierarchyPath"/> instance from a materialized path string.
    /// </summary>
    /// <param name="value">The path string formatted as <c>/segment1/segment2/.../</c>.</param>
    /// <returns>A <see cref="Result{HierarchyPath}"/> containing the validated instance or a domain validation error.</returns>
    public static Result<HierarchyPath> Create(string? value)
    {
        if (value is null || string.IsNullOrWhiteSpace(value))
        {
            return Result<HierarchyPath>.Failure(Error.Validation(
                "HierarchyPath.Required", "Hierarchy path is required."));
        }

        if (value.Length > MaxPathLength * 2)
        {
            return Result<HierarchyPath>.Failure(Error.Validation(
                "HierarchyPath.TooLong", $"Hierarchy path must contain at most {MaxPathLength} characters."));
        }

        if (StringPipeline.ContainsUnpairedSurrogate(value.AsSpan()))
        {
            return Result<HierarchyPath>.Failure(Error.Validation(
                "HierarchyPath.ControlCharacters", "Hierarchy path contains malformed UTF-16 surrogate characters."));
        }

        string trimmed = value.Trim().Normalize(NormalizationForm.FormC);
        if (trimmed.Length > MaxPathLength)
        {
            return Result<HierarchyPath>.Failure(Error.Validation(
                "HierarchyPath.TooLong", $"Hierarchy path must contain at most {MaxPathLength} characters."));
        }

        if (ContainsNonTabControlCharacters(trimmed.AsSpan()))
        {
            return Result<HierarchyPath>.Failure(Error.Validation(
                "HierarchyPath.ControlCharacters", "Hierarchy path cannot contain control characters."));
        }

        if (!trimmed.StartsWith('/') || !trimmed.EndsWith('/'))
        {
            return Result<HierarchyPath>.Failure(Error.Validation(
                "HierarchyPath.InvalidFormat", "Hierarchy path must start and end with a forward slash ('/')."));
        }

        if (trimmed.AsSpan().IndexOf("//".AsSpan(), StringComparison.Ordinal) >= 0)
        {
            return Result<HierarchyPath>.Failure(Error.Validation(
                "HierarchyPath.InvalidFormat", "Hierarchy path cannot contain empty segments or consecutive slashes ('//')."));
        }

        if (trimmed == "/")
        {
            return Result<HierarchyPath>.Success(RootInstance);
        }

        string[] segments = trimmed.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length > MaxDepth)
        {
            return Result<HierarchyPath>.Failure(Error.Validation(
                "HierarchyPath.MaxDepthExceeded", $"Hierarchy path cannot exceed {MaxDepth} depth levels."));
        }

        foreach (string seg in segments)
        {
            if (string.IsNullOrWhiteSpace(seg) || seg.Any(static c => char.IsWhiteSpace(c) || c is '/' or '\\'))
            {
                return Result<HierarchyPath>.Failure(Error.Validation(
                    "HierarchyPath.InvalidSegment", "Path segment contains invalid whitespace or delimiter characters."));
            }

            if (seg is ".." or ".")
            {
                return Result<HierarchyPath>.Failure(Error.Validation(
                    "HierarchyPath.InvalidSegment", "Path segment cannot be a path traversal token."));
            }
        }

        return Result<HierarchyPath>.Success(new HierarchyPath(trimmed));
    }

    /// <summary>
    /// Reconstitutes a HierarchyPath from trusted persistence data without validation overhead.
    /// </summary>
    internal static HierarchyPath Hydrate(string value) => new(value);

    /// <summary>
    /// Appends a validated child segment to the current path, returning a new <see cref="HierarchyPath"/>.
    /// </summary>
    /// <param name="childSegment">The child segment to append.</param>
    /// <returns>A new <see cref="HierarchyPath"/> with the appended segment.</returns>
    /// <exception cref="ArgumentException"><paramref name="childSegment"/> is <see langword="null"/>, whitespace, or contains invalid characters.</exception>
    public HierarchyPath Append(string childSegment)
    {
        var result = TryAppend(childSegment);
        if (result.IsFailure)
        {
            throw new ArgumentException(result.Error.Description, nameof(childSegment));
        }

        return result.Value;
    }

    /// <summary>
    /// Attempts to append a child segment to the current path, returning a <see cref="Result{HierarchyPath}"/>.
    /// </summary>
    /// <param name="childSegment">The child segment to append.</param>
    /// <returns>A <see cref="Result{HierarchyPath}"/> containing the new path or a validation error.</returns>
    public Result<HierarchyPath> TryAppend(string? childSegment)
    {
        if (childSegment is null || string.IsNullOrWhiteSpace(childSegment))
        {
            return Result<HierarchyPath>.Failure(Error.Validation(
                "HierarchyPath.Required", "Child segment is required."));
        }

        if (childSegment.Length > 512)
        {
            return Result<HierarchyPath>.Failure(Error.Validation(
                "HierarchyPath.TooLong", "Child segment exceeds maximum allowed length."));
        }

        if (StringPipeline.ContainsUnpairedSurrogate(childSegment.AsSpan()))
        {
            return Result<HierarchyPath>.Failure(Error.Validation(
                "HierarchyPath.ControlCharacters", "Child segment contains malformed UTF-16 surrogate characters."));
        }

        string clean = childSegment.Trim().Trim('/').Normalize(NormalizationForm.FormC);
        if (ContainsNonTabControlCharacters(clean.AsSpan()))
        {
            return Result<HierarchyPath>.Failure(Error.Validation(
                "HierarchyPath.ControlCharacters", "Child segment cannot contain control characters."));
        }

        if (string.IsNullOrWhiteSpace(clean) || clean.Any(static c => char.IsWhiteSpace(c) || c is '/' or '\\'))
        {
            return Result<HierarchyPath>.Failure(Error.Validation(
                "HierarchyPath.InvalidSegment", "Path segment contains invalid whitespace or delimiter characters."));
        }

        if (clean is ".." or ".")
        {
            return Result<HierarchyPath>.Failure(Error.Validation(
                "HierarchyPath.InvalidSegment", "Path segment cannot be a path traversal token."));
        }

        if (Depth + 1 > MaxDepth || Value.Length + clean.Length + 1 > MaxPathLength)
        {
            return Result<HierarchyPath>.Failure(Error.Validation(
                "HierarchyPath.TooLong", "Resulting hierarchy path exceeds maximum length or depth."));
        }

        return Result<HierarchyPath>.Success(new HierarchyPath($"{Value}{clean}/"));
    }

    private static Result<string> ValidateRawSegment(string segment)
    {
        if (segment.Length > MaxPathLength)
        {
            return Result<string>.Failure(Error.Validation(
                "HierarchyPath.TooLong", "Segment exceeds maximum allowed length."));
        }

        if (StringPipeline.ContainsUnpairedSurrogate(segment.AsSpan()))
        {
            return Result<string>.Failure(Error.Validation(
                "HierarchyPath.ControlCharacters", "Segment contains malformed UTF-16 surrogate characters."));
        }

        string clean = segment.Trim().Normalize(NormalizationForm.FormC);
        if (ContainsNonTabControlCharacters(clean.AsSpan()))
        {
            return Result<string>.Failure(Error.Validation(
                "HierarchyPath.ControlCharacters", "Segment cannot contain control characters."));
        }

        if (string.IsNullOrWhiteSpace(clean) || clean.Any(static c => char.IsWhiteSpace(c) || c is '/' or '\\'))
        {
            return Result<string>.Failure(Error.Validation(
                "HierarchyPath.InvalidSegment", "Path segment contains invalid whitespace or delimiter characters."));
        }

        if (clean is ".." or ".")
        {
            return Result<string>.Failure(Error.Validation(
                "HierarchyPath.InvalidSegment", "Path segment cannot be a path traversal token."));
        }

        return Result<string>.Success(clean);
    }

    private static bool ContainsNonTabControlCharacters(ReadOnlySpan<char> span)
    {
        for (int i = 0; i < span.Length; i++)
        {
            char c = span[i];
            if (c == '\t')
            {
                continue;
            }

            if (c <= 0x007F)
            {
                if (c < 0x0020 || c == 0x007F)
                {
                    return true;
                }

                continue;
            }

            if (char.IsHighSurrogate(c))
            {
                if (i + 1 >= span.Length || !char.IsLowSurrogate(span[i + 1]))
                {
                    return true;
                }

                i++;
                continue;
            }

            if (char.IsLowSurrogate(c) || char.IsControl(c))
            {
                return true;
            }

            var category = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
            if (category is System.Globalization.UnicodeCategory.Format or System.Globalization.UnicodeCategory.OtherNotAssigned)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether this path is an ancestor of the specified child path.</summary>
    /// <param name="other">The target path to evaluate.</param>
    /// <returns><see langword="true"/> if this path is an ancestor of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    public bool IsAncestorOf(HierarchyPath? other) =>
        other is not null && other.Value.Length > Value.Length && other.Value.StartsWith(Value, StringComparison.Ordinal);

    /// <summary>Determines whether this path is a descendant of the specified parent path.</summary>
    /// <param name="other">The target path to evaluate.</param>
    /// <returns><see langword="true"/> if this path is a descendant of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    public bool IsDescendantOf(HierarchyPath? other) =>
        other is not null && other.IsAncestorOf(this);

    /// <summary>Determines whether this path is a direct child of the specified parent path.</summary>
    /// <param name="parent">The parent path to evaluate.</param>
    /// <returns><see langword="true"/> if this path is a direct child of <paramref name="parent"/>; otherwise, <see langword="false"/>.</returns>
    public bool IsDirectChildOf(HierarchyPath? parent) =>
        parent is not null && Parent == parent;
}
