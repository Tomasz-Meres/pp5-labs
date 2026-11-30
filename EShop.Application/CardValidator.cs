using System.Text.RegularExpressions;

namespace EShop.Application;

public class CardValidator
{
    public bool ValidateCard(string? cardNumber)
    {
        if (string.IsNullOrWhiteSpace(cardNumber))
            return false;

        string cleaned = cardNumber.Replace(" ", "").Replace("-", "");

        if (cleaned.Length < 13 || cleaned.Length > 19)
            return false;

        if (!cleaned.All(char.IsDigit))
            return false;

        int sum = 0;
        bool alternate = false;

        for (int i = cleaned.Length - 1; i >= 0; i--)
        {
            int digit = cleaned[i] - '0';

            if (alternate)
            {
                digit *= 2;
                if (digit > 9)
                    digit -= 9;
            }

            sum += digit;
            alternate = !alternate;
        }

        return sum % 10 == 0;
    }

    public string GetCardType(string? cardNumber)
    {
        if (string.IsNullOrWhiteSpace(cardNumber))
            return "Unknown";

        string cleaned = cardNumber.Replace(" ", "").Replace("-", "");

        if (Regex.IsMatch(cleaned, @"^4(\d{12}|\d{15}|\d{18})$"))
            return "Visa";

        if (Regex.IsMatch(cleaned, @"^(5[1-5]\d{14}|2(2[2-9][1-9]|2[3-9]\d{2}|[3-6]\d{3}|7([01]\d{2}|20\d))\d{10})$"))
            return "MasterCard";

        if (Regex.IsMatch(cleaned, @"^3[47]\d{13}$"))
            return "American Express";

        if (Regex.IsMatch(cleaned, @"^(6011\d{12}|65\d{14}|64[4-9]\d{13}|622(1[2-9][6-9]|[2-8]\d{2}|9([01]\d|2[0-5]))\d{10})$"))
            return "Discover";

        if (Regex.IsMatch(cleaned, @"^(352[89]|35[3-8]\d)\d{12}$"))
            return "JCB";

        if (Regex.IsMatch(cleaned, @"^3(0[0-5]|[68]\d)\d{11}$"))
            return "Diners Club";

        if (Regex.IsMatch(cleaned, @"^(50|5[6-9]|6\d)\d{10,17}$"))
            return "Maestro";

        return "Unknown";
    }
}