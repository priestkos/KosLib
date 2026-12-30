#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace KosLib;

internal static class KosFonts
{
    internal sealed record Face(string Key, Func<Stream> Open)
    {
        public string Label { get; } = Key == "AtkinsonHyperlegible" ? "Atkinson Hyperlegible" : Key.Replace('_', ' ');
    }

    public static readonly IReadOnlyList<Face> Faces = Discover().OrderBy(f => f.Label, StringComparer.Ordinal).ToArray();

    // A saved key selects a known face. Never interpret configuration as a filesystem path.
    public static Face? Find(string? key)
    {
        foreach (var face in Faces)
            if (face.Key == key) return face;
        return null;
    }

    private static IEnumerable<Face> Discover()
    {
        const string prefix = "KosLib.Fonts.", suffix = "-Regular.ttf";
        var assembly = typeof(KosFonts).Assembly;
        foreach (var name in assembly.GetManifestResourceNames())
            if (name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(suffix, StringComparison.Ordinal))
                yield return new Face(name[prefix.Length..^suffix.Length], () =>
                    assembly.GetManifestResourceStream(name) ?? throw new FileNotFoundException(name));

        // Georgia is a system font, never part of the distributed pack.
        var directory = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        if (directory.Length == 0) yield break;
        var path = Path.Combine(directory, "georgia.ttf");
        if (File.Exists(path)) yield return new Face("Georgia", () => File.OpenRead(path));
    }
}
