using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SIMS.Application.Utils;

public static class AccountGenerationUtils
{
    /// <summary>
    /// Removes Vietnamese diacritics and converts to lowercase ascii.
    /// Handles đ/Đ separately because standard Unicode normalization does not strip the stroke on đ.
    /// Example: "Phạm Hùng" -> "pham hung", "Tống Huy" -> "tong huy", "Đặng" -> "dang"
    /// </summary>
    public static string RemoveVietnameseDiacritics(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        // 1. Replace specific Vietnamese characters that don't separate under FormD
        text = text.Replace("đ", "d").Replace("Đ", "D");

        // 2. Normalize to FormD (separates base characters from diacritical marks)
        var normalizedString = text.Normalize(NormalizationForm.FormD);
        var stringBuilder = new StringBuilder();

        foreach (var c in normalizedString)
        {
            var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
            if (unicodeCategory != UnicodeCategory.NonSpacingMark)
            {
                stringBuilder.Append(c);
            }
        }

        var result = stringBuilder.ToString().Normalize(NormalizationForm.FormC);
        // Replace multiple whitespace sequences with single space and trim
        result = Regex.Replace(result, @"\s+", " ").Trim().ToLowerInvariant();
        return result;
    }

    /// <summary>
    /// Generates email in format: [first_name][first_letter_of_last_name][lowercase_code]@btec.edu.vn
    /// Example: Full Name = "Phạm Hùng", Code = "BS01317"
    /// - Cleaned full name: "pham hung"
    /// - First name: "hung"
    /// - Last name: "pham" -> 'p'
    /// - lowercase_code: "bs01317"
    /// -> "hungpbs01317@btec.edu.vn"
    /// </summary>
    public static string GenerateBtecEmail(string fullName, string code)
    {
        var cleaned = RemoveVietnameseDiacritics(fullName);
        var parts = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        string firstName;
        string firstLetterOfLastName;

        if (parts.Length == 0)
        {
            firstName = "user";
            firstLetterOfLastName = "x";
        }
        else if (parts.Length == 1)
        {
            firstName = parts[0];
            firstLetterOfLastName = parts[0].Length > 0 ? parts[0][0].ToString() : "x";
        }
        else
        {
            // For Vietnamese names such as "Phạm Hùng", parts[0] is the family name and the last part is the given name.
            firstName = parts[^1];
            firstLetterOfLastName = parts[0].Length > 0 ? parts[0][0].ToString() : "x";
        }

        var lowerCode = code.Trim().ToLowerInvariant();
        return $"{firstName}{firstLetterOfLastName}{lowerCode}@btec.edu.vn";
    }

    /// <summary>
    /// Parses numeric sequence from codes like "BS0001", "BS01317", "LEC0001"
    /// </summary>
    public static int ExtractSequenceNumber(string? code, string prefix)
    {
        if (string.IsNullOrWhiteSpace(code)) return 0;
        var trimmed = code.Trim().ToUpperInvariant();
        if (trimmed.StartsWith(prefix.ToUpperInvariant()))
        {
            var numPart = trimmed.Substring(prefix.Length);
            if (int.TryParse(numPart, out var num))
            {
                return num;
            }
        }
        return 0;
    }

    /// <summary>
    /// Generates next code formatted with 4-digit zero padding.
    /// Example: prefix="BS", nextNumber=1 -> "BS0001"
    /// </summary>
    public static string FormatNextCode(string prefix, int nextNumber)
    {
        return $"{prefix.ToUpperInvariant()}{nextNumber:D4}";
    }
}
