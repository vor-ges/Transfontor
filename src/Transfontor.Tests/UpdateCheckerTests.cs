using Transfontor.Core;

namespace Transfontor.Tests;

public class UpdateCheckerTests
{
    private const string Sha = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    private static string Release(string tag, string assets, string htmlUrl = "https://github.com/vor-ges/Transfontor/releases/tag/v0.4.0") =>
        $$"""{"tag_name":"{{tag}}","html_url":"{{htmlUrl}}","assets":[{{assets}}]}""";

    private static string Asset(string name, string? digest = null, string repo = "vor-ges/Transfontor") =>
        $$"""{"name":"{{name}}","browser_download_url":"https://github.com/{{repo}}/releases/download/v0.4.0/{{name}}"{{(digest is null ? "" : $",\"digest\":\"{digest}\"")}}}""";

    [Fact]
    public void ParsesVersionPageAndInstaller()
    {
        var info = UpdateChecker.ParseRelease(Release("v0.4.0", Asset("Transfontor-Setup-0.4.0.exe", $"sha256:{Sha}")));

        Assert.Equal(new Version(0, 4, 0, 0), info.Version);
        Assert.Equal("0.4.0", info.VersionText);
        Assert.Equal("https://github.com/vor-ges/Transfontor/releases/tag/v0.4.0", info.PageUrl);
        Assert.Equal("Transfontor-Setup-0.4.0.exe", info.InstallerName);
        Assert.EndsWith("/Transfontor-Setup-0.4.0.exe", info.InstallerUrl);
        Assert.Equal(Sha, info.InstallerSha256);
    }

    [Fact]
    public void PrefersSetupOverOtherExecutables()
    {
        var assets = Asset("Transfontor.exe") + "," + Asset("Transfontor-Setup-0.4.0.exe");
        var info = UpdateChecker.ParseRelease(Release("v0.4.0", assets));
        Assert.Equal("Transfontor-Setup-0.4.0.exe", info.InstallerName);
    }

    [Fact]
    public void IgnoresAssetsThatAreNotInstallers()
    {
        var assets = Asset("notes.txt") + "," + Asset("Other-Setup.exe") + "," + Asset("Transfontor.zip");
        var info = UpdateChecker.ParseRelease(Release("v0.4.0", assets));
        Assert.Null(info.InstallerUrl);
        Assert.Null(info.InstallerName);
    }

    [Fact]
    public void IgnoresAssetsHostedInAnotherRepository()
    {
        var info = UpdateChecker.ParseRelease(Release("v0.4.0", Asset("Transfontor-Setup-0.4.0.exe", repo: "someone/else")));
        Assert.Null(info.InstallerUrl);
    }

    [Fact]
    public void MissingOrMalformedDigestMeansNoVerification()
    {
        Assert.Null(UpdateChecker.ParseRelease(Release("v0.4.0", Asset("Transfontor-Setup-0.4.0.exe"))).InstallerSha256);
        Assert.Null(UpdateChecker.ParseRelease(Release("v0.4.0", Asset("Transfontor-Setup-0.4.0.exe", "sha256:xyz"))).InstallerSha256);
        Assert.Null(UpdateChecker.ParseRelease(Release("v0.4.0", Asset("Transfontor-Setup-0.4.0.exe", $"md5:{Sha}"))).InstallerSha256);
    }

    [Fact]
    public void UnexpectedReleasePageFallsBackToReleasesList()
    {
        var info = UpdateChecker.ParseRelease(Release("v0.4.0", "", "https://evil.example/download"));
        Assert.Equal("https://github.com/vor-ges/Transfontor/releases", info.PageUrl);
    }

    [Fact]
    public void ReleasePageInAnotherRepositoryFallsBackToReleasesList()
    {
        var info = UpdateChecker.ParseRelease(Release("v0.4.0", "", "https://github.com/someone/else/releases/tag/v0.4.0"));
        Assert.Equal("https://github.com/vor-ges/Transfontor/releases", info.PageUrl);
    }

    [Fact]
    public void UnrecognizedTagThrows()
    {
        Assert.Throws<FormatException>(() => UpdateChecker.ParseRelease(Release("latest", "")));
    }

    [Theory]
    [InlineData("v0.4.0", "0.4.0.0")]
    [InlineData("0.4.0", "0.4.0.0")]
    [InlineData("V1.2.3.4", "1.2.3.4")]
    [InlineData("v0.4.0-beta.1", "0.4.0.0")]
    [InlineData("v0.4.0+abc", "0.4.0.0")]
    [InlineData("v1.2", "1.2.0.0")]
    public void ParsesVersionTags(string tag, string expected)
    {
        Assert.Equal(Version.Parse(expected), UpdateChecker.ParseVersion(tag));
    }

    [Theory]
    [InlineData("0.4.0", "0.3.0", true)]
    [InlineData("0.3.1", "0.3.0", true)]
    [InlineData("1.0", "0.9.9", true)]
    [InlineData("0.3.0", "0.3.0", false)]
    [InlineData("0.3.0", "0.3.0.0", false)]
    [InlineData("0.2.9", "0.3.0", false)]
    public void ComparesVersions(string latest, string current, bool expected)
    {
        Assert.Equal(expected, UpdateChecker.IsNewer(Version.Parse(latest), Version.Parse(current)));
    }
}
