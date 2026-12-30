#nullable enable
using System;
using Dalamud;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Utility.Raii;

namespace KosLib;

/// <summary>One picker per independently styled region. Use on the UI thread, outside any prior Push scope.</summary>
internal sealed class KosFontPicker(IFontAtlas atlas) : IDisposable
{
    private IFontHandle? handle;
    private KosFonts.Face? selected;
    private bool disposed, changing;
    public Exception? RegistrationError { get; private set; }
    public Exception? ReleaseError { get; private set; }

    public bool Combo(string label, ref string key)
    {
        if (disposed) return false;
        var current = KosFonts.Find(key);
        var preview = current?.Label ?? (string.IsNullOrEmpty(key) ? "Default" : "Unavailable (default)");
        using var combo = ImRaii.Combo(label, preview);
        if (!combo) return false;
        if (ImGui.Selectable("Default", string.IsNullOrEmpty(key)) && !string.IsNullOrEmpty(key))
        {
            key = "";
            return true;
        }
        foreach (var face in KosFonts.Faces)
            if (ImGui.Selectable(face.Label, face == current) && face != current)
            {
                key = face.Key;
                return true;
            }
        return false;
    }

    public IDisposable? Push(string? key)
    {
        if (disposed || changing) return null;
        var face = KosFonts.Find(key);
        if (face != selected)
        {
            changing = true;
            try
            {
                selected = face;
                RegistrationError = null;
                Release();
                if (disposed || face == null) return null;
                var next = Register(atlas, face);
                if (disposed) ReleaseHandle(next);
                else handle = next;
            }
            catch (Exception error) { RegistrationError = error; }
            finally { changing = false; }
        }
        return handle?.Push();
    }

    public Exception? Error => RegistrationError ?? handle?.LoadException;

    private static IFontHandle Register(IFontAtlas atlas, KosFonts.Face face) =>
        atlas.NewDelegateFontHandle(events => events.OnPreBuild(builder =>
        {
            const float pixels = 17;
            using var stream = face.Open();
            builder.Font = builder.AddFontFromStream(stream, new SafeFontConfig
            {
                SizePx = pixels, OversampleH = 2, OversampleV = 1,
                GlyphRanges = [0x20, 0x24f, 0x2000, 0x206f, 0x2190, 0x21ff, 0],
            }, true, face.Key);
            builder.AddDalamudAssetFont(DalamudAsset.NotoSansCjkRegular, new SafeFontConfig
            {
                SizePx = pixels, MergeFont = builder.Font, GlyphRanges = [.. GlyphRangesJapanese.GlyphRanges],
            });
            var merge = new SafeFontConfig { SizePx = pixels, MergeFont = builder.Font };
            builder.AddFontAwesomeIconFont(merge);
            builder.AddGameSymbol(merge);
        }));

    private void ReleaseHandle(IFontHandle? old)
    {
        try { old?.Dispose(); }
        catch (Exception error) { ReleaseError = error; }
    }

    private void Release()
    {
        var old = handle;
        handle = null;
        ReleaseHandle(old);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Release();
    }
}
