using System.Net.Mail;
using System.Text.RegularExpressions;
using QTKD.Api.Exceptions;

namespace QTKD.Api.Services;

internal static partial class ValidationHelper
{
    [GeneratedRegex(@"^[0-9+\-\s().]{6,50}$")]
    private static partial Regex PhonePattern();

    public static string RequireText(string? value, string fieldLabel, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BadRequestException($"{fieldLabel} là bắt buộc và không được để trống.");
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new BadRequestException($"{fieldLabel} không được vượt quá {maxLength} ký tự.");
        }

        return trimmed;
    }

    public static string? NormalizeOptionalText(string? value, string fieldLabel, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new BadRequestException($"{fieldLabel} không được vượt quá {maxLength} ký tự.");
        }

        return trimmed;
    }

    public static string? ValidateOptionalEmail(string? email)
    {
        var normalized = NormalizeOptionalText(email, "Email", 150);
        if (normalized == null)
        {
            return null;
        }

        if (!MailAddress.TryCreate(normalized, out var parsed) ||
            !string.Equals(parsed.Address, normalized, StringComparison.OrdinalIgnoreCase) ||
            !IsValidEmailHost(parsed.Host))
        {
            throw new BadRequestException("Định dạng Email không hợp lệ.");
        }

        return normalized;
    }

    private static bool IsValidEmailHost(string host)
    {
        if (string.IsNullOrWhiteSpace(host) ||
            !host.Contains('.') ||
            host.StartsWith('.') ||
            host.EndsWith('.') ||
            host.Contains(".."))
        {
            return false;
        }

        var labels = host.Split('.');
        return labels.All(label => label.Length > 0) && labels[^1].Length >= 2;
    }

    public static string? ValidateOptionalPhone(string? phone)
    {
        var normalized = NormalizeOptionalText(phone, "Số điện thoại (Phone)", 50);
        if (normalized == null)
        {
            return null;
        }

        if (!PhonePattern().IsMatch(normalized) || normalized.Count(char.IsDigit) < 8)
        {
            throw new BadRequestException("Số điện thoại (Phone) không hợp lệ (cần tối thiểu 8 chữ số).");
        }

        return normalized;
    }

    public static string NormalizeAllowedStatus(
        string? status,
        string defaultStatus,
        IReadOnlySet<string> allowedStatuses,
        string entityLabel)
    {
        if (status == null)
        {
            return defaultStatus;
        }

        var trimmed = status.Trim();
        var match = allowedStatuses.FirstOrDefault(s => string.Equals(s, trimmed, StringComparison.OrdinalIgnoreCase));
        if (match == null)
        {
            throw new BadRequestException(
                $"Trạng thái {entityLabel} '{status}' không hợp lệ. Chỉ chấp nhận: {string.Join(", ", allowedStatuses)}.");
        }

        return match;
    }

    public static DateTime? NormalizeToUtc(DateTime? value)
    {
        if (!value.HasValue)
        {
            return null;
        }

        return value.Value.Kind switch
        {
            DateTimeKind.Utc => value.Value,
            DateTimeKind.Local => value.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
        };
    }
}
