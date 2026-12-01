using System.Text.Json;
using System.Text.RegularExpressions;

namespace AbAv1Gui.Tests;

/// <summary>installers/tools.json: ab-av1 y ffmpeg con versión y SHA-256 fijados para cada RID de la release.</summary>
public class ToolsPinTests
{
    private static readonly string[] Rids = ["win-x64", "linux-x64", "osx-arm64", "osx-x64"];

    private static string RepoFile(string relative)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "AbAv1Gui.slnx"))) return Path.Combine(dir.FullName, relative);
        throw new FileNotFoundException("No se encontró la raíz del repo");
    }

    private static void AssertPinned(JsonElement entry)
    {
        Assert.StartsWith("https://", entry.GetProperty("url").GetString());
        Assert.Matches(new Regex("^[0-9a-f]{64}$"), entry.GetProperty("sha256").GetString()!);
    }

    [Fact]
    public void EveryRid_HasPinnedAbAv1AndFfmpeg()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(RepoFile("installers/tools.json")));
        foreach (var rid in Rids)
        {
            var tools = doc.RootElement.GetProperty(rid);
            var abAv1 = tools.GetProperty("ab-av1");
            if (abAv1.TryGetProperty("cargo", out var cargo)) Assert.Equal("0.12.0", cargo.GetString());
            else AssertPinned(abAv1);

            var members = new List<string>();
            foreach (var archive in tools.GetProperty("ffmpeg").EnumerateArray())
            {
                AssertPinned(archive);
                members.AddRange(archive.GetProperty("members").EnumerateArray().Select(m => Path.GetFileNameWithoutExtension(m.GetString()!)));
            }
            Assert.Contains("ffmpeg", members);
            Assert.Contains("ffprobe", members);
        }
    }
}
