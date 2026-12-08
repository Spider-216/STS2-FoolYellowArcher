using Godot;

namespace FoolYellowArcher;

// A whole character leaving the tree (including a Reparent by another mod)
// does not end the skin's ownership of the sibling SpineSlotNodes. Clean them
// only when this skin itself is detached or destroyed. No Harmony prefix order
// or thread-local transfer marker is involved.
public partial class GameOverHeadSkin : HeadOnlySkin
{
    bool _cleaned;

    public override void _ExitTree()
    {
        if (IsQueuedForDeletion()) CleanUp();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationUnparented || what == NotificationPredelete) CleanUp();
    }

    void CleanUp()
    {
        if (_cleaned) return;
        _cleaned = true;
        base._ExitTree();
    }
}
