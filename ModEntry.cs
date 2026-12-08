using System;
using Godot;
using Godot.Bridge;
using HarmonyLib;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Animation;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace FoolYellowArcher;

[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
    public static void Initialize()
    {
        var assembly = typeof(ModEntry).Assembly;
        ScriptManagerBridge.LookupScriptsInAssembly(assembly);
        new Harmony("86188.fool_yellow_archer").PatchAll(assembly);
        Log.Info("[FoolYellowArcher] 0.29.0 loaded.");
    }
}

internal static class Skin
{
    // Skin Changer reads the character target from the provider assembly.
    internal const string TargetCharacter = "fool";

    public static void Guard(Action work)
    {
        try
        {
            work();
        }
        catch (Exception error)
        {
            Log.Error("[FoolYellowHead] " + error);
        }
    }

    public static void Attach(Node2D original, string profile = "combat")
    {
        if (original.HasNode("YellowHead"))
            return;

        var skin = new GameOverHeadSkin { Name = "YellowHead" };
        original.AddChild(skin);
        try
        {
            skin.Build(original, new MegaSprite(original), profile);
        }
        catch
        {
            skin.Free();
            throw;
        }
    }
}

[HarmonyPatch(typeof(CharacterModel), nameof(CharacterModel.CreateVisuals))]
internal static class CombatSkinPatch
{
    private static void Postfix(CharacterModel __instance, NCreatureVisuals __result)
    {
        if (__instance is not Fool || __result.GetNodeOrNull<Node2D>("%Visuals") is not { } original)
            return;

        void Apply() => Skin.Guard(() => Skin.Attach(original));

        if (__result.IsNodeReady())
            Apply();
        else
            __result.Connect(Node.SignalName.Ready, Callable.From(Apply), (uint)GodotObject.ConnectFlags.OneShot);
    }
}

[HarmonyPatch(typeof(NSpineAutoPlayer), nameof(NSpineAutoPlayer._Ready))]
internal static class SelectSkinPatch
{
    private static void Postfix(NSpineAutoPlayer __instance)
    {
        if (__instance.GetParent() is not Node2D original || original.GetParent() is not Control root
            || !root.SceneFilePath.EndsWith($"/char_select_bg_{Skin.TargetCharacter}.tscn", StringComparison.Ordinal))
            return;

        Callable.From(() => Skin.Guard(() =>
        {
            if (GodotObject.IsInstanceValid(original) && original.IsInsideTree())
                NativeSelectSkin.Attach(original);
        })).CallDeferred();
    }
}

[HarmonyPatch(typeof(NMerchantCharacter), nameof(NMerchantCharacter._Ready))]
internal static class MerchantSkinPatch
{
    private static void Postfix(NMerchantCharacter __instance)
    {
        if (__instance.SceneFilePath.EndsWith($"/{Skin.TargetCharacter}_merchant.tscn", StringComparison.Ordinal))
            Skin.Guard(() => Skin.Attach(__instance.GetChild<Node2D>(0)));
    }
}
