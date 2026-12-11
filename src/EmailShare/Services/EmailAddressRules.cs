using System.Net.Mail;

namespace EmailShare.Services;

public static class EmailAddressRules
{
    public static bool IsValid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var text = value.Trim();
        try
        {
            var address = new MailAddress(text);
            return address.Address.Equals(text, StringComparison.OrdinalIgnoreCase)
                && address.Host.Contains('.', StringComparison.Ordinal);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
