using SmartService.Application.Common.Exceptions;
using SmartService.Application.Providers.Dtos;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Providers;

internal static class IdentityDocumentPolicy
{
    private const long MaxFileBytes = 5 * 1024 * 1024;
    private const string InvalidDocumentTypeMessage = "Select Aadhaar, passport, or driving licence.";
    private const string InvalidFileTypeMessage = "Upload a JPG, PNG, or PDF identity document.";

    private static readonly FileSignature[] AllowedFileSignatures =
    [
        new("application/pdf", [".pdf"], "%PDF"u8.ToArray()),
        new("image/jpeg", [".jpg", ".jpeg"], [0xFF, 0xD8, 0xFF]),
        new("image/png", [".png"], [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])
    ];

    private static readonly int FileHeaderLength = AllowedFileSignatures.Max(signature => signature.MagicBytes.Length);

    public static IdentityDocumentType ParseDocumentType(string? documentType)
    {
        if (string.IsNullOrWhiteSpace(documentType))
        {
            throw new RequestValidationException(InvalidDocumentTypeMessage);
        }

        var normalized = documentType.Trim().Replace(" ", string.Empty, StringComparison.Ordinal);
        if (normalized.Equals("DrivingLicense", StringComparison.OrdinalIgnoreCase))
        {
            return IdentityDocumentType.DrivingLicence;
        }

        return Enum.GetValues<IdentityDocumentType>()
            .Cast<IdentityDocumentType?>()
            .FirstOrDefault(type => type.ToString()!.Equals(normalized, StringComparison.OrdinalIgnoreCase))
            ?? throw new RequestValidationException(InvalidDocumentTypeMessage);
    }

    public static string NormalizeDocumentNumber(
        IdentityDocumentType documentType,
        string? documentNumber)
    {
        if (string.IsNullOrWhiteSpace(documentNumber))
        {
            throw new RequestValidationException("Enter the identity document number.");
        }

        var trimmed = documentNumber.Trim();
        if (documentType == IdentityDocumentType.Aadhaar)
        {
            var digits = new string(trimmed.Where(char.IsDigit).ToArray());
            if (digits.Length != 12)
            {
                throw new RequestValidationException("Aadhaar number must be 12 digits.");
            }

            return digits;
        }

        var compact = trimmed.Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant();
        if (documentType == IdentityDocumentType.Passport)
        {
            if (compact.Length is < 6 or > 12 || compact.Any(character => !char.IsLetterOrDigit(character)))
            {
                throw new RequestValidationException("Passport number must be 6 to 12 letters or digits.");
            }

            return compact;
        }

        if (compact.Length is < 5 or > 20
            || compact.Any(character => !char.IsLetterOrDigit(character) && character != '-'))
        {
            throw new RequestValidationException("Driving licence number must be 5 to 20 letters, digits, or hyphens.");
        }

        return compact;
    }

    /// <summary>
    /// Validates the upload and returns the content type detected from the file's own bytes.
    /// </summary>
    public static async Task<string> ValidateFileAsync(
        UpdateProviderIdentityRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.OriginalFileName) || request.FileContent is null)
        {
            throw new RequestValidationException("Upload a scan or photo of the identity document.");
        }

        if (Path.GetFileName(request.OriginalFileName).Length > ProviderProfile.IdentityDocumentFileNameMaxLength)
        {
            throw new RequestValidationException(
                $"The file name must be {ProviderProfile.IdentityDocumentFileNameMaxLength} characters or fewer.");
        }

        if (request.FileLength is null or <= 0)
        {
            throw new RequestValidationException("The identity document file is empty.");
        }

        if (request.FileLength > MaxFileBytes)
        {
            throw new RequestValidationException("The identity document must be 5 MB or smaller.");
        }

        var extension = Path.GetExtension(request.OriginalFileName);
        var header = await ReadHeaderAsync(request.FileContent, cancellationToken);
        var signature = AllowedFileSignatures.FirstOrDefault(candidate =>
            candidate.Extensions.Contains(extension, StringComparer.OrdinalIgnoreCase)
            && header.AsSpan().StartsWith(candidate.MagicBytes));

        return signature?.ContentType ?? throw new RequestValidationException(InvalidFileTypeMessage);
    }

    private static async Task<byte[]> ReadHeaderAsync(Stream content, CancellationToken cancellationToken)
    {
        if (!content.CanSeek)
        {
            throw new InvalidOperationException("The identity document stream must support seeking.");
        }

        var startPosition = content.Position;
        var buffer = new byte[FileHeaderLength];
        var bytesRead = await content.ReadAtLeastAsync(
            buffer,
            buffer.Length,
            throwOnEndOfStream: false,
            cancellationToken);
        content.Position = startPosition;
        return buffer[..bytesRead];
    }

    private sealed record FileSignature(string ContentType, string[] Extensions, byte[] MagicBytes);
}
