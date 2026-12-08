using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.RestSite;

namespace FoolYellowArcher;

[HarmonyPatch(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter._Ready))]
internal static class RestSkinPatch
{
    private const string Placeholder = "res://images/rooms/rest_sites/rest_site_fool_placeholder.png";

    private static void Postfix(NRestSiteCharacter __instance) => Skin.Guard(() => Attach(__instance));

    private static void Attach(NRestSiteCharacter character)
    {
        if (character.Player.Character is not Fool)
            return;

        if (character.GetNodeOrNull<Sprite2D>("Sprite2D") is { } original)
        {
            RestMotionArtwork.Attach(original);
            return;
        }

        var spine = character.GetNodeOrNull<Node2D>("SpineSprite");
        if (spine?.GetClass() != "SpineSprite" || character.HasNode("NaifrogRestAnchor"))
            return;

        // The pre-Spine scene transform preserves the approved art's size and foot anchor.
        // Being a direct Sprite2D child lets the game's FlipX mirror the art with the character.
        var anchor = new Sprite2D
        {
            Name = "NaifrogRestAnchor",
            Texture = GD.Load<Texture2D>(Placeholder) ?? throw new InvalidOperationException("Missing Fool rest alignment texture"),
            Position = new Vector2(-23.684023f, -209.20885f),
            Scale = new Vector2(1.1502403f, 1.1502401f)
        };
        character.AddChild(anchor);
        try
        {
            character.MoveChild(anchor, spine.GetIndex());
            RestMotionArtwork.Attach(anchor);
            spine.Hide();
        }
        catch
        {
            anchor.Free();
            throw;
        }
    }
}
