using System;

namespace Content.Client.MainMenu;

/// <summary>
/// Cross-assembly bridge used by the SSMV Web Client. The web client's boot code fills these hooks in
/// so that the web-only main menu (<see cref="WebMainScreen"/>) can resolve the default game-server
/// target (which follows the page's own origin) and install the WebSocket relay transport before
/// connecting — without Content.Client having to reference the browser-specific assembly.
/// These hooks remain <see langword="null"/>/<see langword="false"/> on the desktop client, where
/// nothing reads them.
/// </summary>
public static class WebMenuHooks
{
    /// <summary>Resolved game-server connect target for the web client.</summary>
    public sealed record WebConnectTarget(string WsUrl, string Host, int Port);

    /// <summary>Set by the web client boot: returns the default game-server target for the page.</summary>
    public static Func<WebConnectTarget>? ResolveTarget;

    /// <summary>Set by the web client boot: installs the browser socket shim + WebSocket relay transport.</summary>
    public static Action<WebConnectTarget>? InstallTransport;

    /// <summary>
    /// Set to <see langword="true"/> by the web client's boot. Content must not call
    /// <see cref="System.OperatingSystem.IsBrowser()"/> because <c>System.OperatingSystem</c> is not
    /// in the sandbox whitelist and its reference would fail content type-checking; use this flag
    /// instead. It stays <see langword="false"/> on the desktop client.
    /// </summary>
    public static bool IsWebClient;
}
