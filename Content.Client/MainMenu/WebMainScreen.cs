using Content.Client.MainMenu.UI;
using Content.Client.UserInterface.Systems.EscapeMenu;
using Robust.Client;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared;
using Robust.Shared.Configuration;
using Robust.Shared.Log;
using Robust.Shared.Network;
using Robust.Shared.Utility;
using UsernameHelpers = Robust.Shared.AuthLib.UsernameHelpers;

namespace Content.Client.MainMenu
{
    /// <summary>
    ///     Main menu screen shown ONLY by the Web Client. Unlike the desktop
    ///     <see cref="Content.Client.MainMenu.UI.MainMenuControl"/> screen, there is no server
    ///     address field and no Quit button: the player enters a username and clicks Connect, which
    ///     resolves the game-server target through <see cref="WebMenuHooks"/> (it follows the page's
    ///     own origin), installs the browser WebSocket relay transport, and connects.
    /// </summary>
    public sealed partial class WebMainScreen : Robust.Client.State.State
    {
        [Dependency] private IBaseClient _client = default!;
        [Dependency] private IClientNetManager _netManager = default!;
        [Dependency] private IConfigurationManager _configurationManager = default!;
        [Dependency] private ILogManager _logManager = default!;
        [Dependency] private IResourceCache _resourceCache = default!;
        [Dependency] private IUserInterfaceManager _userInterfaceManager = default!;

        private WebMainMenuControl _mainMenuControl = default!;
        private ISawmill _sawmill = default!;
        private bool _isConnecting;

        /// <inheritdoc />
        protected override void Startup()
        {
            _sawmill = _logManager.GetSawmill("webmainmenu");

            _mainMenuControl = new WebMainMenuControl(_resourceCache, _configurationManager);
            _userInterfaceManager.StateRoot.AddChild(_mainMenuControl);

            _mainMenuControl.ConnectButton.OnPressed += ConnectButtonPressed;
            _mainMenuControl.OptionsButton.OnPressed += OptionsButtonPressed;
            _mainMenuControl.ChangelogButton.OnPressed += ChangelogButtonPressed;

            _client.RunLevelChanged += RunLevelChanged;
        }

        /// <inheritdoc />
        protected override void Shutdown()
        {
            _client.RunLevelChanged -= RunLevelChanged;
            _netManager.ConnectFailed -= _onConnectFailed;

            _mainMenuControl.Dispose();
        }

        private void ChangelogButtonPressed(BaseButton.ButtonEventArgs args)
        {
            _userInterfaceManager.GetUIController<ChangelogUIController>().ToggleWindow();
        }

        private void OptionsButtonPressed(BaseButton.ButtonEventArgs args)
        {
            _userInterfaceManager.GetUIController<OptionsUIController>().ToggleWindow();
        }

        private void ConnectButtonPressed(BaseButton.ButtonEventArgs args)
        {
            var inputName = _mainMenuControl.UsernameBox.Text.Trim();
            if (!UsernameHelpers.IsNameValid(inputName, out var reason))
            {
                var invalidReason = Loc.GetString(reason.ToText());
                _userInterfaceManager.Popup(
                    Loc.GetString("main-menu-invalid-username-with-reason", ("invalidReason", invalidReason)),
                    Loc.GetString("main-menu-invalid-username"));
                return;
            }

            if (_mainMenuControl.UsernameBox.Text != _configurationManager.GetCVar(CVars.PlayerName))
            {
                _configurationManager.SetCVar(CVars.PlayerName, inputName);
                try
                {
                    _configurationManager.SaveToFile();
                }
                catch (Exception e)
                {
                    // Not fatal: the web client runs without real user data; the name is applied anyway.
                    _sawmill.Warning($"Unable to save player name: {e}");
                }
            }

            _setConnectingState(true);
            _netManager.ConnectFailed += _onConnectFailed;
            try
            {
                // The web client's boot installed hooks that resolve the page-derived server target
                // and install the browser WebSocket relay transport. Fall back to sane defaults so the
                // menu still functions if the hooks were never filled (e.g. desktop-style usage).
                var target = WebMenuHooks.ResolveTarget?.Invoke();
                if (target != null && WebMenuHooks.InstallTransport != null)
                {
                    try
                    {
                        _sawmill.Info($"Installing web relay transport ({target.WsUrl})");
                        WebMenuHooks.InstallTransport(target);
                    }
                    catch (Exception e)
                    {
                        _sawmill.Warning($"Web relay transport install failed: {e}");
                    }
                }

                var host = target?.Host ?? "localhost";
                var port = target?.Port ?? _client.DefaultPort;
                _client.ConnectToServer(host, (ushort) port);
            }
            catch (ArgumentException e)
            {
                _userInterfaceManager.Popup($"Unable to connect: {e.Message}", "Connection error.");
                _sawmill.Warning(e.ToString());
                _netManager.ConnectFailed -= _onConnectFailed;
                _setConnectingState(false);
            }
        }

        private void RunLevelChanged(object? obj, RunLevelChangedEventArgs args)
        {
            switch (args.NewLevel)
            {
                case ClientRunLevel.Connecting:
                    _setConnectingState(true);
                    break;
                case ClientRunLevel.Initialize:
                    _setConnectingState(false);
                    _netManager.ConnectFailed -= _onConnectFailed;
                    break;
            }
        }

        private void _onConnectFailed(object? _, NetConnectFailArgs args)
        {
            _userInterfaceManager.Popup(Loc.GetString("main-menu-failed-to-connect", ("reason", args.Reason)));
            _netManager.ConnectFailed -= _onConnectFailed;
            _setConnectingState(false);
        }

        private void _setConnectingState(bool state)
        {
            _isConnecting = state;
            _mainMenuControl.ConnectButton.Disabled = state;
        }
    }
}
