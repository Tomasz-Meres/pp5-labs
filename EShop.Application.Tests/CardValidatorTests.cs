using Xunit;

namespace EShop.Application.Tests;

public class CardValidatorTests
{
    private readonly CardValidator _validator = new();

    [Fact]
    public void ValidateCard_WhenOnlyNumbers_ReturnsTrue()
    {
        const string cardNumber = "4532289052809181";

        bool result = _validator.ValidateCard(cardNumber);

        Assert.True(result);
    }

    [Theory]
    [InlineData("3497 7965 8312 797")]
    [InlineData("4532 2080 2150        4434")]
    [InlineData("    5530016454538418   ")]
    public void ValidateCard_WhenNumberContainsSpaces_ReturnsTrue(string cardNumber)
    {
        bool result = _validator.ValidateCard(cardNumber);

        Assert.True(result);
    }

    [Theory]
    [InlineData("345-470-784-783-010")]
    [InlineData("4024-0071-6540-1778")]
    [InlineData("---4532289052809181----")]
    public void ValidateCard_WhenNumberContainsDashes_ReturnsTrue(string cardNumber)
    {
        bool result = _validator.ValidateCard(cardNumber);

        Assert.True(result);
    }

    [Fact]
    public void ValidateCard_WhenNumberContainsMixedSeparators_ReturnsTrue()
    {
        const string cardNumber = "4532-2080 2150-4434";

        bool result = _validator.ValidateCard(cardNumber);

        Assert.True(result);
    }

    [Theory]
    [InlineData("453228905280918A")]         // znak alfabetyczny
    [InlineData("abcd-efgh-ijkl-mnop")]      // same litery i myślniki
    [InlineData("")]                         // pusty ciąg
    [InlineData("    -    -    -    ")]      // spacje i myślniki
    [InlineData(null)]                       // null
    public void ValidateCard_WhenInvalidInputs_ReturnsFalse(string? cardNumber)
    {
        bool result = _validator.ValidateCard(cardNumber);

        Assert.False(result);
    }

    [Fact]
    public void ValidateCard_WhenInvalidLuhnChecksum_ReturnsFalse()
    {
        const string cardNumber = "4532289052809182";

        bool result = _validator.ValidateCard(cardNumber);

        Assert.False(result);
    }

    [Theory]
    [InlineData("4200000000002")]           // 13 cyfr
    [InlineData("4000000000000000006")]     // 19 cyfr
    public void ValidateCard_WhenValidLengthAndCheckSum_ReturnsTrue(string cardNumber)
    {
        bool result = _validator.ValidateCard(cardNumber);
        Assert.True(result);
    }

    [Theory]
    [InlineData("123456789012")]             // za krótki (12 cyfr < 13)
    [InlineData("12345678901234567890")]     // za długi (20 cyfr > 19)
    public void ValidateCard_WhenInvalidLength_ReturnsFalse(string cardNumber)
    {
        bool result = _validator.ValidateCard(cardNumber);
        Assert.False(result);
    }

    [Theory]
    [InlineData("4024-0071-6540-1778", "Visa")]
    [InlineData("4532 2080 2150 4434", "Visa")]
    [InlineData("5530016454538418", "MasterCard")]
    [InlineData("5131208517986691", "MasterCard")]
    [InlineData("3497 7965 8312 797", "American Express")]
    [InlineData("378523393817437", "American Express")]
    public void GetCardType_WhenKnownCardNumber_ReturnsExpectedIssuer(string cardNumber, string expectedType)
    {
        string result = _validator.GetCardType(cardNumber);

        Assert.Equal(expectedType, result);
    }

    [Theory]
    [InlineData("1234567890123456")]
    [InlineData("")]
    [InlineData(null)]
    public void GetCardType_WhenUnknownOrEmptyCardNumber_ReturnsUnknown(string? cardNumber)
    {
        string result = _validator.GetCardType(cardNumber);

        Assert.Equal("Unknown", result);
    }
}