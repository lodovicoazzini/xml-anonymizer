using Xunit;
using XmlAnonymizer.Core.Selectors;

namespace XmlAnonymizer.Tests;

public class PathMatcherTests
{
    [Theory]
    [InlineData("/root/user/email", "/root/user/email", true)]
    [InlineData("/root/user/email", "/root/user/phone", false)]
    [InlineData("/root/*/email", "/root/user/email", true)]
    [InlineData("/root/*/email", "/root/admin/email", true)]
    [InlineData("/root/*/email", "/root/user/phone", false)]
    [InlineData("/root/**/email", "/root/email", true)]
    [InlineData("/root/**/email", "/root/user/email", true)]
    [InlineData("/root/**/email", "/root/user/profile/email", true)]
    [InlineData("/root/**/email", "/root/user/profile/contact/email", true)]
    [InlineData("/root/**/email", "/other/email", false)]
    [InlineData("/root/user/*", "/root/user/email", true)]
    [InlineData("/root/user/*", "/root/user/phone", true)]
    [InlineData("/root/user/*", "/root/admin/email", false)]
    public void PathMatcher_MatchesCorrectly(string pattern, string path, bool expectedMatch)
    {
        // Arrange
        var matcher = new PathMatcher(pattern);

        // Act
        var result = matcher.Matches(path);

        // Assert
        Assert.Equal(expectedMatch, result);
    }

    [Fact]
    public void PathMatcher_SupportsNamespaces()
    {
        // Arrange
        var matcher = new PathMatcher("/root/ns:user/email");

        // Assert
        Assert.True(matcher.Matches("/root/ns:user/email"));
        Assert.False(matcher.Matches("/root/user/email"));
    }

    [Theory]
    [InlineData("/root/**/iban", "/root/iban", true)]
    [InlineData("/root/**/iban", "/root/customer/iban", true)]
    [InlineData("/root/**/iban", "/root/customer/accounts/iban", true)]
    [InlineData("/root/**/iban", "/other/iban", false)]
    public void PathMatcher_MatchesGlobalTagAnywhere(string pattern, string path, bool expected)
    {
        var matcher = new PathMatcher(pattern);
        Assert.Equal(expected, matcher.Matches(path));
    }

    [Fact]
    public void PathMatcher_MatchesNamespacedTagAnywhere()
    {
        var matcher = new PathMatcher("/root/**/fin:iban");
        Assert.True(matcher.Matches("/root/fin:iban"));
        Assert.True(matcher.Matches("/root/user/fin:iban"));
        Assert.False(matcher.Matches("/root/user/iban"));
    }
}

