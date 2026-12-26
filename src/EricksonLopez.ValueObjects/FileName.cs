// Copyright © Erickson Lopez. MIT License.
using System;
using System.Text;
using EricksonLopez.Result;

namespace EricksonLopez.ValueObjects;

/// <summary>
/// Represents a file system-safe file name valid across Windows NTFS, Linux ext4, macOS APFS, and object storage.
/// </summary>
public sealed record FileName : StringValueObject<FileName>
{
    private FileName(string value) : base(value) { }

    /// <summary>Gets the file extension including the dot (e.g., <c>.pdf</c>).</summary>
    public string Extension
    {
        get
        {
            int dotIndex = Value.LastIndexOf('.');
            return dotIndex >= 0 ? Value[dotIndex..] : string.Empty;
        }
    }

    /// <summary>
    /// Creates a new <see cref="FileName"/> instance after validating against path traversal tokens, trailing dots,
    /// prohibited characters, Win32 reserved device names, and the 255 UTF-8 byte POSIX limit.
    /// </summary>
    /// <param name="value">The raw file name string.</param>
    /// <returns>A <see cref="Result{FileName}"/> containing the created instance or a validation error.</returns>
    public static Result<FileName> Create(string? value)
    {
        if (value is null || string.IsNullOrWhiteSpace(value))
        {
            return Result<FileName>.Failure(Error.Validation(
                "FileName.Required", "FileName is required."));
        }

        if (value.Length > 1024)
        {
            return Result<FileName>.Failure(Error.Validation(
                "FileName.TooLong", "FileName must contain at most 255 characters."));
        }

        if (StringPipeline.ContainsUnpairedSurrogate(value.AsSpan()) ||
            StringPipeline.ContainsControlCharacters(value.AsSpan()))
        {
            return Result<FileName>.Failure(Error.Validation(
                "FileName.ControlCharacters", "FileName cannot contain control characters."));
        }

        foreach (char rawChar in value)
        {
            if (IsInvalidFileNameChar(rawChar))
            {
                return Result<FileName>.Failure(Error.Validation(
                    "FileName.InvalidCharacters",
                    "File name contains characters that are invalid on Windows, Linux, or cloud storage platforms."));
            }
        }

        if (value[value.Length - 1] == ' ')
        {
            return Result<FileName>.Failure(Error.Validation(
                "FileName.InvalidName",
                "File name cannot end with a trailing space."));
        }

        Result<string> normalized = StringPipeline.RequiredString(
            value, nameof(FileName), 1, 255, static raw => raw.Trim());

        if (normalized.IsFailure)
        {
            return Result<FileName>.Failure(normalized.Error);
        }

        string candidate = normalized.Value;

        if (candidate is "." or "..")
        {
            return Result<FileName>.Failure(Error.Validation(
                "FileName.InvalidName",
                "File name cannot be a relative directory traversal token ('.' or '..')."));
        }

        if (candidate[candidate.Length - 1] is '.' or ' ')
        {
            return Result<FileName>.Failure(Error.Validation(
                "FileName.InvalidName",
                "File name cannot end with a trailing period or space."));
        }

        foreach (char c in candidate)
        {
            if (IsInvalidFileNameChar(c))
            {
                return Result<FileName>.Failure(Error.Validation(
                    "FileName.InvalidCharacters",
                    "File name contains characters that are invalid on Windows, Linux, or cloud storage platforms."));
            }
        }

        if (IsWin32ReservedDeviceName(candidate.AsSpan()))
        {
            return Result<FileName>.Failure(Error.Validation(
                "FileName.ReservedDeviceName",
                "File name cannot use a reserved Windows device name (CON, PRN, AUX, NUL, COM0-9, LPT0-9)."));
        }

        if (Encoding.UTF8.GetByteCount(candidate) > 255)
        {
            return Result<FileName>.Failure(Error.Validation(
                "FileName.TooLong",
                "File name must not exceed 255 UTF-8 bytes."));
        }

        return Result<FileName>.Success(new FileName(candidate));
    }

    private static bool IsInvalidFileNameChar(char c) =>
        c is '\\' or '/' or ':' or '*' or '?' or '"' or '<' or '>' or '|';

    private static bool IsWin32ReservedDeviceName(ReadOnlySpan<char> fileName)
    {
        int firstDot = fileName.IndexOf('.');
        ReadOnlySpan<char> stem = firstDot >= 0 ? fileName[..firstDot].TrimEnd(' ') : fileName;

        if (stem.Length == 3)
        {
            return stem.Equals("CON".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
                   stem.Equals("PRN".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
                   stem.Equals("AUX".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
                   stem.Equals("NUL".AsSpan(), StringComparison.OrdinalIgnoreCase);
        }

        if (stem.Length == 4)
        {
            ReadOnlySpan<char> prefix = stem[..3];
            char suffix = stem[3];
            bool isComOrLpt = prefix.Equals("COM".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
                              prefix.Equals("LPT".AsSpan(), StringComparison.OrdinalIgnoreCase);
            bool isDeviceDigit = char.IsAsciiDigit(suffix) || suffix is '\u00B9' or '\u00B2' or '\u00B3';
            return isComOrLpt && isDeviceDigit;
        }

        return false;
    }
}
