using XmlAnonymizer.Core.Configuration;

namespace XmlAnonymizer.Core.Selectors;

/// <summary>
/// A rule with precompiled path matcher for efficient matching.
/// </summary>
public class CompiledRule
{
    public string Id { get; }
    public PathMatcher Matcher { get; }
    public string Target { get; }
    public string? Attribute { get; }
    public string Method { get; }
    public Dictionary<string, object>? Params { get; }
    public bool Cascade { get; }
    public bool CaseSensitive { get; }

    public CompiledRule(AnonymizationRule rule)
    {
        Id = rule.Id ?? "unknown";
        Matcher = new PathMatcher(rule.Selector);
        Target = rule.Target;
        Attribute = rule.Attribute;
        Method = rule.Method;
        Params = rule.Params;
        Cascade = rule.Cascade ?? false;
        CaseSensitive = rule.CaseSensitive ?? false;
    }

    /// <summary>
    /// Tests if this rule matches the given path.
    /// </summary>
    public bool Matches(string path)
    {
        return Matcher.Matches(path);
    }
}



