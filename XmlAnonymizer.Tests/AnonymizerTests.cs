using Xunit;
using XmlAnonymizer.Core.Anonymizers;

namespace XmlAnonymizer.Tests;

public class AnonymizerTests
{
    [Fact]
    public void ReplaceConstantAnonymizer_ReplacesWithConstant()
    {
        // Arrange
        var anonymizer = new ReplaceConstantAnonymizer("[REDACTED]");

        // Act
        var result = anonymizer.Anonymize("sensitive data");

        // Assert
        Assert.Equal("[REDACTED]", result);
    }

    [Fact]
    public void RemoveAnonymizer_RemovesValue()
    {
        // Arrange
        var anonymizer = new RemoveAnonymizer();

        // Act
        var result = anonymizer.Anonymize("sensitive data");

        // Assert
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void HashAnonymizer_ProducesDeterministicHash()
    {
        // Arrange
        var salt = new byte[] { 1, 2, 3, 4 };
        var anonymizer = new HashAnonymizer(salt);

        // Act
        var result1 = anonymizer.Anonymize("test@example.com");
        var result2 = anonymizer.Anonymize("test@example.com");

        // Assert
        Assert.Equal(result1, result2);
        Assert.NotEqual("test@example.com", result1);
        Assert.True(result1.Length > 0);
    }

    [Fact]
    public void HashAnonymizer_DifferentSaltProducesDifferentHash()
    {
        // Arrange
        var salt1 = new byte[] { 1, 2, 3, 4 };
        var salt2 = new byte[] { 5, 6, 7, 8 };
        var anonymizer1 = new HashAnonymizer(salt1);
        var anonymizer2 = new HashAnonymizer(salt2);

        // Act
        var result1 = anonymizer1.Anonymize("test@example.com");
        var result2 = anonymizer2.Anonymize("test@example.com");

        // Assert
        Assert.NotEqual(result1, result2);
    }

    [Fact]
    public void MaskNumberAnonymizer_MasksDigits()
    {
        // Arrange
        var anonymizer = new MaskNumberAnonymizer('X');

        // Act
        var result = anonymizer.Anonymize("Phone: 555-1234");

        // Assert
        Assert.Equal("Phone: XXX-XXXX", result);
    }

    [Fact]
    public void RegexSubstituteAnonymizer_SubstitutesPattern()
    {
        // Arrange
        var anonymizer = new RegexSubstituteAnonymizer(@"\d{3}-\d{4}", "XXX-XXXX");

        // Act
        var result = anonymizer.Anonymize("Call 555-1234 or 555-5678");

        // Assert
        Assert.Equal("Call XXX-XXXX or XXX-XXXX", result);
    }

    [Fact]
    public void RegexSubstituteAnonymizer_SupportsCaptureGroups()
    {
        // Arrange
        var anonymizer = new RegexSubstituteAnonymizer(@"(\w+)@(\w+)\.com", "$1@[REDACTED].com");

        // Act
        var result = anonymizer.Anonymize("Contact: john@example.com");

        // Assert
        Assert.Equal("Contact: john@[REDACTED].com", result);
    }

    [Fact]
    public void DateShiftAnonymizer_ShiftsDates()
    {
        // Arrange
        var anonymizer = new DateShiftAnonymizer(30); // Shift by 30 days

        // Act
        var result = anonymizer.Anonymize("2024-01-15");

        // Assert
        Assert.Equal("2024-02-14", result);
    }

    [Fact]
    public void DateShiftAnonymizer_HandlesInvalidDates()
    {
        // Arrange
        var anonymizer = new DateShiftAnonymizer(30);

        // Act
        var result = anonymizer.Anonymize("not a date");

        // Assert
        Assert.Equal("not a date", result);
    }

    [Fact]
    public void ShuffleAlphaAnonymizer_ShufflesLetters()
    {
        // Arrange
        var anonymizer = new ShuffleAlphaAnonymizer(12345);

        // Act
        var result = anonymizer.Anonymize("Hello World");

        // Assert
        Assert.NotEqual("Hello World", result);
        Assert.Contains(" ", result); // Space preserved
        Assert.Equal("Hello World".Length, result.Length);
    }

    [Fact]
    public void ShuffleAlphaAnonymizer_IsDeterministic()
    {
        // Arrange
        var anonymizer = new ShuffleAlphaAnonymizer(12345);

        // Act
        var result1 = anonymizer.Anonymize("Hello World");
        var result2 = anonymizer.Anonymize("Hello World");

        // Assert
        Assert.Equal(result1, result2);
    }
}



