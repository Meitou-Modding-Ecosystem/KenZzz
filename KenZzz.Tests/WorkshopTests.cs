using System.Text.RegularExpressions;

namespace KenZzz.Tests;

/// <summary>
/// The Workshop page (docs/kenzzz.md "Workshop page"): a description steamcmd can carry whole, and every picture it links in the repo.
/// </summary>
public sealed partial class WorkshopTests
{
    /// <summary>
    /// The start of a picture's address in the repo.
    /// </summary>
    const string RawBeta = "https://raw.githubusercontent.com/Meitou-Modding-Ecosystem/KenZzz/beta/";

    [Fact]
    public void The_description_has_no_double_quote()
    {
        Assert.DoesNotContain("\"", File.ReadAllText(DescriptionPath()));
    }

    [Fact]
    public void Every_picture_is_a_file_in_the_repo()
    {
        string root = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(DescriptionPath())))!;
        var pictures = Picture().Matches(File.ReadAllText(DescriptionPath())).Select(match => match.Groups[1].Value).ToList();

        Assert.NotEmpty(pictures);
        foreach (string url in pictures)
        {
            Assert.StartsWith(RawBeta, url);
            Assert.True(File.Exists(Path.Combine(root, url[RawBeta.Length..])), $"{url} is not in the repo.");
        }
    }

    [Fact]
    public void The_preview_fits_Steam()
    {
        string preview = Path.Combine(Path.GetDirectoryName(DescriptionPath())!, "preview.png");

        Assert.True(new FileInfo(preview).Length < 1024 * 1024, "Steam refuses a preview of 1 MB or more.");
    }

    /// <summary>
    /// The description: docs/workshop/description.bbcode found walking up from the test's output folder.
    /// </summary>
    static string DescriptionPath()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string path = Path.Combine(dir.FullName, "docs", "workshop", "description.bbcode");
            if (File.Exists(path)) return path;
        }

        throw new FileNotFoundException("docs/workshop/description.bbcode not found above the test output.");
    }

    /// <summary>
    /// A BBCode picture and its address.
    /// </summary>
    [GeneratedRegex(@"\[img\](.+?)\[/img\]")]
    private static partial Regex Picture();
}
