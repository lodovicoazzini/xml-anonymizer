using System.Text.RegularExpressions;

namespace XmlAnonymizer.Core.Selectors;

/// <summary>
/// Matches XML paths against selector patterns with wildcard support.
/// </summary>
public class PathMatcher
{
    private readonly string _pattern;
    private readonly Regex _regex;

    public PathMatcher(string selector)
    {
        _pattern = selector;
        _regex = CompileSelector(selector);
    }

    /// <summary>
    /// Tests if the given path matches this selector.
    /// </summary>
    /// <param name="path">The current XML path as a slash-separated string.</param>
    public bool Matches(string path)
    {
        return _regex.IsMatch(path);
    }

    /// <summary>
    /// Compiles a selector pattern into a regex.
    /// Supports:
    /// - * for any single segment
    /// - ** for any depth (zero or more segments)
    /// </summary>
    private static Regex CompileSelector(string selector)
    {
        // Escape special regex characters except * and /
        var escaped = Regex.Replace(selector, @"([.+?^${}()|[\]\\])", @"\$1");

        // Replace ** with a pattern that matches any depth (zero or more segments)
        // Must be done before single * to avoid conflict
        // Use a temporary placeholder to avoid double-processing
        escaped = escaped.Replace("/**", "/__DOUBLESTAR__");
        
        // Replace single * with pattern for any single segment
        escaped = escaped.Replace("/*", "/[^/]+");
        
        // Now replace the double-star placeholder
        // Match zero or more path segments: either nothing, or /something or /something/more
        escaped = escaped.Replace("/__DOUBLESTAR__", "(?:|/[^/]+(?:/[^/]+)*)");

        // Anchor to start and end
        escaped = "^" + escaped + "$";

        return new Regex(escaped, RegexOptions.Compiled);
    }

    public override string ToString() => _pattern;
}

