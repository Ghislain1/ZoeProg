---
name: zoeprog-wpf
description: Use when editing ZoeProg WPF/Prism code, adding or modifying Prism modules/plugins, views/viewmodels, region registrations, or shell UI in this repository.
---

# ZoeProg WPF/Prism Skill

## When to use
- Adding/changing `IModule` implementations, plugin registration, or `RegionNames`
- Editing WPF Views/XAML, ViewModels, or Prism navigation/commands
- Modifying shell/bootstrap (`App.xaml.cs`, `Shell`, region adapters, DI)

## Patterns to follow
- Inspect nearby module first: `src/ZoeProg.PlugIns.Home/HomeModule.cs`, `src/ZoeProg.PlugIns.CleanUp/CleanupModule.cs`.
- Register module views with `regionManager.RegisterViewWithRegion(RegionNames.HamburgerMenuItemCollectionRegion, typeof(...))`.
- ViewModels commonly derive from `BindableBase` and implement `IPlugin`/`IPluginHeader` as needed.
- Use constructor injection; Prism.Unity resolves dependencies.
- Keep namespaces/file layout aligned with project conventions; follow `src/.editorconfig`.

## Checks
- Build: `dotnet build src/ZoeProg.sln -c Debug`
- If adding module/project, ensure solution and app/module loading wiring are consistent.
- No test projects currently; do not invent passing test claims.

## Gotchas
- StyleCop/file headers and `this.` qualification are enforced by `.editorconfig`.
- Some plugin csproj files have post-build xcopy; verify paths if build/output behavior changes.
- `build.yml` still references .NET 6/root commands; treat as potentially stale.
