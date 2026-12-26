using System.Reflection;
using System.Text.RegularExpressions;

namespace GmlEdge.Replay;

/// <summary>Version of the frozen engine copy, read from engine/VERSION.md embedded at build time (principle III).</summary>
internal static partial class EngineInfo
{
    /// <summary>Tag and commit of the engine. O(size of VERSION.md), computed once.</summary>
    public static EngineVersion Version { get; } = Read();

    private static EngineVersion Read()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("engine-version.md")
            ?? throw new InvalidOperationException("engine/VERSION.md is not embedded");
        var text = new StreamReader(stream).ReadToEnd();
        return new EngineVersion(TagPattern().Match(text).Groups[1].Value, CommitPattern().Match(text).Groups[1].Value);
    }

    [GeneratedRegex(@"\*\*Tag\*\* : `([^`]+)`")]
    private static partial Regex TagPattern();

    [GeneratedRegex(@"\*\*SHA du commit\*\* : `([0-9a-f]{40})`")]
    private static partial Regex CommitPattern();
}
