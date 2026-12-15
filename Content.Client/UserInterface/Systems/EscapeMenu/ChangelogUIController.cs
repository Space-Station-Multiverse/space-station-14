using Content.Client.Changelog;
using JetBrains.Annotations;
using Robust.Client.State;
using Robust.Client.UserInterface.Controllers;
using Robust.Shared.Log;

namespace Content.Client.UserInterface.Systems.EscapeMenu;

[UsedImplicitly]
public sealed class ChangelogUIController : UIController
{
    private ChangelogWindow _changeLogWindow = default!;

    public void OpenWindow()
    {
        EnsureWindow();

        _changeLogWindow.OpenCentered();
        _changeLogWindow.MoveToFront();
    }

    private void EnsureWindow()
    {
        if (_changeLogWindow is { Disposed: false })
            return;

        _changeLogWindow = UIManager.CreateWindow<ChangelogWindow>();
    }

    public void ToggleWindow()
    {
        try
        {
            EnsureWindow();

            if (_changeLogWindow.IsOpen)
            {
                _changeLogWindow.Close();
            }
            else
            {
                OpenWindow();
            }
        }
        catch (Exception e)
        {
            // On WASM an unhandled exception here would kill the whole runtime; keep the menu alive.
            // Use a sawmill rather than System.Console (not on the sandbox whitelist).
            Logger.GetSawmill("changelog").Warning($"[changelog] open failed: {e}");
        }
    }
}
