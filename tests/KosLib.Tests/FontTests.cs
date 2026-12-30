using Xunit;

namespace KosLib.Tests;

public class FontTests
{
    [Fact]
    public void ChoicesUseStableKeysAndRejectUnknownPaths()
    {
        Assert.Null(KosFonts.Find(""));
        Assert.Null(KosFonts.Find("../Libron"));
        Assert.Null(KosFonts.Find(null));
        Assert.Equal("Atkinson Hyperlegible", KosFonts.Find("AtkinsonHyperlegible")!.Label);
        Assert.NotNull(KosFonts.Find("Libron"));
        Assert.Equal(44, KosFonts.Faces.Count(f => f.Key != "Georgia"));
        foreach (var face in KosFonts.Faces)
        {
            Assert.Same(face, KosFonts.Find(face.Key));
            using var stream = face.Open();
            Assert.True(stream.Length > 0);
        }
    }

    [Fact]
    public void OptionalPackIncludesFontsAndNotice()
    {
        var assembly = typeof(FontTests).Assembly;
        var names = assembly.GetManifestResourceNames().Where(n => n.StartsWith("KosLib.Fonts.")).ToArray();
        Assert.Equal(44, names.Length);
        var notice = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "KosFonts", "NOTICE.txt"));
        foreach (var name in names)
        {
            Assert.Contains(name["KosLib.Fonts.".Length..], notice);
            using var font = assembly.GetManifestResourceStream(name)!;
            Assert.Equal(new byte[] { 0, 1, 0, 0 }, new BinaryReader(font).ReadBytes(4));
        }
    }
}