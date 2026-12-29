using Xunit;
using System.Text.RegularExpressions;

/// <summary>Whatever is taken from outside has to be written down, and its licence has to ship with it.</summary>
public class LicenceTests
{
    static readonly string Root = Find();
    static string Find() { var d = new DirectoryInfo(AppContext.BaseDirectory); while (!File.Exists(Path.Combine(d!.FullName, "Saddlewild.sln"))) d = d.Parent; return d.FullName; }

    [Fact] public void EveryPackageAndFontIsWrittenDown()
    {
        string list = File.ReadAllText(Path.Combine(Root, "docs/third-party.md")); int seen = 0;
        foreach (string folder in new[] { "src", "game", "tests", "tools" }) foreach (string p in Directory.GetFiles(Path.Combine(Root, folder), "*.csproj", SearchOption.AllDirectories))
            foreach (Match m in Regex.Matches(File.ReadAllText(p), "PackageReference Include=\"([^\"]+)\" Version=\"([^\"]+)\""))
            {
                seen++; Assert.True(list.Contains(m.Groups[1].Value) && list.Contains(m.Groups[2].Value), $"{m.Groups[1]} {m.Groups[2]} is not in docs/third-party.md");
                if (folder is "src" or "game") Assert.True(File.Exists(Path.Combine(Root, "tools/licences", m.Groups[1] + ".txt")), $"{m.Groups[1]} ships without its licence");
            }
        Assert.True(seen >= 4); Assert.Equal(["Fredoka.ttf"], Directory.GetFiles(Path.Combine(Root, "game"), "*.ttf", SearchOption.AllDirectories).Select(Path.GetFileName));
    }
}
