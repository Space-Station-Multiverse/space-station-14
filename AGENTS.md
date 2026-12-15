This project is Space Station Multiverse, a fork of Space Station 14.

It is a client/server game.  
- To run the desktop client, `dotnet run` from inside `Content.Client` folder.
- To run the server, `dotnet run` from inside the `Content.Server` folder.

## Content assemblies and the sandbox type checker

Content code (`Content.Client`, `Content.Server`, `Content.Shared`, etc.) is verified against a
type whitelist at load time (`Robust.Shared.ContentPack.AssemblyTypeChecker`, configured in
`RobustToolbox/Robust.Shared/ContentPack/Sandbox.yml`). Referencing a BCL/`System.*` type that is
not on the whitelist makes the whole assembly fail type-checking, which prevents the client (and
server) from booting.

Rules of thumb for content code:

- Avoid `System.Console` altogether; log through a sawmill instead (`Logger.GetSawmill("...")`
  from `Robust.Shared.Log`, or an `ILogManager` dependency).
- Avoid `System.OperatingSystem` (e.g. `OperatingSystem.IsBrowser()`); it is not whitelistable and
  the type is not on the whitelist. For browser detection use `WebMenuHooks.IsWebClient`
  (`Content.Client.MainMenu`), which the web client's boot fills in.
- Sandbox.yml contains further details.

Note: code that lives in `RobustToolbox` (the engine) is NOT subject to this limitation; the engine
may freely use `System.OperatingSystem`, `System.Console`, etc.


