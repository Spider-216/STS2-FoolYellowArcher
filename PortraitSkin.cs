using System;
using System.IO;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;

namespace FoolYellowArcher;

// Native portraits are 85 px. Keep the approved source single and derive the
// small texture and outline once on the Godot main thread, when first requested.
internal static class PortraitSkin
{
    private static ImageTexture? portrait;
    private static ImageTexture? outline;
    public static ImageTexture Portrait { get { Ensure(); return portrait!; } }
    public static ImageTexture Outline { get { Ensure(); return outline!; } }

    private static void Ensure()
    {
        if (portrait != null) return;
        using var stream = typeof(PortraitSkin).Assembly.GetManifestResourceStream("fool_yellow_archer.avatar-v1.png")
            ?? throw new InvalidOperationException("Missing approved Naifrog portrait");
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        using var image = new Image();
        if (image.LoadPngFromBuffer(bytes.ToArray()) != Error.Ok)
            throw new InvalidOperationException("Cannot decode Naifrog portrait");
        image.Convert(Image.Format.Rgba8);
        image.Resize(85, 85, Image.Interpolation.Lanczos);
        using var mask = Image.CreateEmpty(85, 85, false, Image.Format.Rgba8);
        // Match the native white silhouette convention, including a two-pixel
        // outer expansion. Consumers retain their own tint and visibility rules.
        for (int y = 0; y < 85; y++)
        for (int x = 0; x < 85; x++)
        {
            float alpha = 0;
            for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
                if (dx * dx + dy * dy <= 4 && x + dx >= 0 && x + dx < 85 && y + dy >= 0 && y + dy < 85)
                    alpha = Math.Max(alpha, image.GetPixel(x + dx, y + dy).A);
            mask.SetPixel(x, y, new Color(1, 1, 1, alpha));
        }
        var nextPortrait = ImageTexture.CreateFromImage(image);
        var nextOutline = ImageTexture.CreateFromImage(mask);
        outline = nextOutline;
        portrait = nextPortrait;
    }
}

[HarmonyPatch(typeof(CharacterModel), "get_Icon")]
internal static class PortraitScenePatch
{
    static void Postfix(CharacterModel __instance, Control __result)
    {
        if (__instance is Fool && __result is TextureRect icon)
            Skin.Guard(() => icon.Texture = PortraitSkin.Portrait);
    }
}

[HarmonyPatch(typeof(CharacterModel), "get_IconTexture")]
internal static class PortraitTexturePatch
{
    static void Postfix(CharacterModel __instance, ref Texture2D __result)
    {
        if (__instance is not Fool) return;
        try { __result = PortraitSkin.Portrait; }
        catch (Exception e) { MegaCrit.Sts2.Core.Logging.Log.Error("[NaifrogPortrait] " + e); }
    }
}

[HarmonyPatch(typeof(CharacterModel), "get_IconOutlineTexture")]
internal static class PortraitOutlinePatch
{
    static void Postfix(CharacterModel __instance, ref Texture2D __result)
    {
        if (__instance is not Fool) return;
        try { __result = PortraitSkin.Outline; }
        catch (Exception e) { MegaCrit.Sts2.Core.Logging.Log.Error("[NaifrogPortrait] " + e); }
    }
}
