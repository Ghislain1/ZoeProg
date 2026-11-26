# ZoeProg - Project Context

## Stack
- .NET 10 WPF desktop app (`net10.0-windows`, `UseWPF=true`)
- Prism 8 + Unity DI (`Prism.Unity`, `PrismApplication`, `IModule`)
- UI: MahApps.Metro, MaterialDesignThemes, MaterialDesignColors
- Solution: `src/ZoeProg.sln`; main app: `src/ZoeProg/ZoeProg.csproj`

## Architecture
- `ZoeProg.Core`: shared contracts/constants/models (`IPlugin`, `IPluginHeader`, `RegionNames`)
- `ZoeProg`: shell, app bootstrap, services, region adapters
- `ZoeProg.PlugIns.*` / `ZoeProg.Setting`: feature modules registered via Prism `IModule`
- Modules register views with `RegionNames.HamburgerMenuItemCollectionRegion`
- ViewModels typically implement `BindableBase` and often `IPlugin`/`IPluginHeader`

## Conventions
- Follow `src/.editorconfig` strictly: 4 spaces for C#, file header template, `using` inside namespace, `this.` qualification preferences, StyleCop rules.
- Match existing Prism/MVVM patterns; prefer constructor injection via Unity.
- Keep WPF UI changes consistent with existing MahApps/MaterialDesign styling.
- Do not add comments unless requested.

## Commands
- Build: `dotnet build src/ZoeProg.sln -c Debug`
- Restore: `dotnet restore src/ZoeProg.sln`
- Test: no dedicated test projects currently in repo; verify before claiming tests pass.
- CI workflow: `.github/workflows/build.yml` (currently targets .NET 6 and root commands; confirm before relying on it).

## Safety
- Plugin projects have post-build xcopy steps; be careful when changing output paths.
- Avoid committing generated `bin/`, `obj/`, dumps, or local artifacts.
