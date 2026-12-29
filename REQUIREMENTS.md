# ZoeProg — Software Requirements Specification

| Field | Value |
| --- | --- |
| Product | ZoeProg — Windows cleanup, audit and application-management toolbox |
| Document version | 1.0 |
| Last updated | 2026-12-29 |
| Status | Draft — baseline for planning |
| Target solution | `src/ZoeProg.sln` |
| Intended audience | Maintainers, contributors, reviewers, release managers |

---

## 1. Purpose and Scope

ZoeProg is a modular Windows desktop utility built with **WPF (.NET 10)**, **Prism 8 + Unity**, **MahApps.Metro** and **MaterialDesignThemes**. It presents a MahApps hamburger shell in which each tool is a Prism module ("plugin") that registers its own view, view model and services.

This document describes:

1. The **product requirements** ZoeProg must satisfy (functional and non-functional).
2. The **current implementation baseline** found in the repository and the gaps to close.
3. The **target feature set and quality bar** expected from a senior WPF engineer, expressed as prioritized, testable requirements.

Scope is the desktop application (`src/ZoeProg`), its core contracts (`src/ZoeProg.Core`), infrastructure (`src/ZoeProg.Infrastructure`), settings module and all `ZoeProg.PlugIns.*` modules. The DocFX site (`src/ZoeProg.Documentation`) and installer (`src/ZoeProg.Installer`) are supporting deliverables.

Out of scope: server/backend components, cloud sync, code signing infrastructure, and any feature that requires a kernel driver or Windows service.

---

## 2. Product Overview

### 2.1 Problem Statement

Windows users and administrators routinely need to inspect and clean temporary/junk files, see what processes and applications are installed and running, and tune application appearance. Existing tools are fragmented, noisy with ads or bundled offers, or hide destructive actions behind opaque progress bars. ZoeProg should be a trustworthy, transparent, extensible desktop toolbox where every destructive operation is previewed, measurable, cancellable and recoverable where possible.

### 2.2 Goals

- Provide a single, fast, theme-aware WPF shell hosting independent tool modules.
- Make cleanup **safe by default**: explicit selection, preview with sizes, confirmation, clear result reporting.
- Give users visibility into system state (processes, installed applications) without leaving the app.
- Offer a genuinely extensible plugin architecture with clear contracts, lifecycle and fault isolation.
- Meet professional desktop engineering standards: responsiveness, accessibility, logging, testability, maintainability.

### 2.3 Non-Goals

- Replacing full antivirus, disk partitioning, registry cleaning or driver-management tools.
- Generic PowerShell hosting/script editor (PowerShell is an internal implementation detail only).
- Multi-user or remote management, telemetry-backed cloud services, mobile or web clients.

### 2.4 Personas

| Persona | Needs |
| --- | --- |
| **Home user "Zoe"** | Free disk space safely, understand what will be deleted, one-click undo/restore if unsure. |
| **Power user / developer "Ghislain"** | Fine-grained control, exclusions, keyboard-friendly navigation, exportable results, logs. |
| **IT supporter** | Audit running processes and installed apps, produce a report, change appearance/readability. |
| **Plugin author** | Stable `IPlugin` contract, sample module, DI/region conventions, test harness. |

---

## 3. Current Implementation Baseline

The following exists today and is the starting point for the roadmap in Section 9:

| Area | Present in repository | Notable gap |
| --- | --- | --- |
| Shell | `Shell.xaml` MetroWindow, `HamburgerMenu` with two Prism regions (`HamburgerMenuItemCollectionRegion`, `OptionRegion`), `ShellViewModel` with `ActivatedItem`/`IsPaneOpen` | No persisted window state, no keyboard shortcuts, no empty/error states; item click handled in code-behind (`HamburgerMenuControl_ItemClick`) |
| Bootstrap | `App.xaml.cs` derives `PrismApplication`; registers `IPowershellService` and `IDialogCoordinator`; custom `HamburgerMenuItemCollectionRegionAdapter` | Only `SettingsModule` added via `ConfigurationModuleCatalog`; other modules load through project references/attributes; no global exception handling, no logging, no single-instance guard |
| Core contracts | `IPlugin`, `IPluginHeader`, `RegionNames`, `Cmds`, models (`CleanUpItem`, `Package*`, `LogModel`), `PowerShellHelper` | Several members (e.g. `IPlugin.Command`, `NavigatePath`, `IsSelected`, `CommandParameter`) are inconsistently implemented or throw `NotImplementedException`; `IPlugin` mixes navigation metadata with commands |
| CleanUp plugin | `CleanupService` scans preset folders via `Directory.EnumerateFiles`; `CleanUpViewModel` with `ScanCommand`, `DeleteCommand`, `IsBusy`, group filtering, progress dialog | Scan/delete run sequentially with no real progress %, no cancellation wiring (CTS is created but never cancelled), no size/age info, no confirmation before delete, no dry-run, no elevation handling, deletes with `File.Delete` (no recycle bin), stub PowerShell methods, hard-coded demo path |
| Audit plugin | `AuditViewModel` + `ProcessProvider` calling PowerShell `Get-Process` | PowerShell output is not parsed; list is always empty; `LoadProcesses().GetAwaiter()` blocks constructor fire-and-forget; many `IPlugin` members throw; no refresh/filter/sort |
| ApplicationList plugin | `ApplicationListViewModel` and empty `ApplicationListService` | Shell only; no enumeration, filtering, details or actions |
| Settings | `SettingsModule`, `SettingViewModel` (`OptionViewModelBase`), `SettingsAppearanceViewModel` color/font lists, `SettingView.xaml` in both `ZoeProg` and `ZoeProg.Setting` projects | Appearance selections are not applied/persisted; duplicate/unused `ZoeProg.Setting` project not in solution; two parallel settings implementations |
| Home / About | `HomeModule`, `AboutModule`, views and view models | Mostly placeholder content |
| Infrastructure | `IPowershellService`, `IAuthChannelFactory` interfaces | Interface-only; no logging, settings store, update, or notification abstractions |
| Quality | StyleCop analyzers, `.editorconfig`, GitHub Actions workflow (`dotnet restore/build/test`, Codecov), DocFX output in `docs/` | No test projects exist; CI workflow targets root-level commands and `dotnet test` has nothing to run; analyzer warnings and `NotImplementedException` remain; dump files (`*.dmp`) committed at root |

> **Baseline rule:** no requirement below is considered implemented until it has acceptance criteria met and is covered by at least one automated test or documented manual verification.

---

## 4. Functional Requirements

Priority uses MoSCoW: **M** = Must, **S** = Should, **C** = Could, **W** = Won't (this release).

### 4.1 Shell and Navigation (FR-SHELL)

| ID | Priority | Requirement |
| --- | --- | --- |
| FR-SHELL-01 | M | The application shall start into a MahApps `MetroWindow` shell with a hamburger menu. Each plugin module shall contribute exactly one navigation item to `HamburgerMenuItemCollectionRegion` and optionally one options item (Settings, About) to `OptionRegion`. |
| FR-SHELL-02 | M | Selecting a navigation item shall activate the corresponding view in the content region using Prism navigation (`IRegionManager.RequestNavigate`) or view injection; navigation must be MVVM-driven (no business logic in code-behind). |
| FR-SHELL-03 | S | The shell shall remember the last selected module and restore it on next start (falling back to Home if unavailable). |
| FR-SHELL-04 | S | The shell shall persist window size, position, maximized state and pane-open state in user settings and restore them on start, clamped to the visible virtual screen (multi-monitor, DPI-change safe). |
| FR-SHELL-05 | S | Navigation items shall support header, description/tooltip, icon, order and optional badge/size summary (e.g. "Clean Up — 1.4 GB found") via a strongly typed navigation contract rather than loosely implemented interface members. |
| FR-SHELL-06 | S | The shell shall provide a title reflecting `<App Name> — <Active Module>` and expose a keyboard-accessible command palette / module search (default `Ctrl+K`). |
| FR-SHELL-07 | C | A status bar shall show active background task summary (running operation, progress, cancel button) and app version. |
| FR-SHELL-08 | C | The app shall support a system-tray icon (minimize to tray, restore, exit) as an optional user setting. |
| FR-SHELL-09 | M | The application shall be single-instance per user session; a second launch shall signal the running instance to activate its window and then exit. |
| FR-SHELL-10 | S | All commands shall have keyboard gestures or access keys where meaningful (F5 refresh, Ctrl+F search, Esc cancel/close, Alt+Left/Right module history). |

### 4.2 Plugin Architecture and Module Lifecycle (FR-PLUG)

| ID | Priority | Requirement |
| --- | --- | --- |
| FR-PLUG-01 | M | Redesign `IPlugin` into focused contracts: e.g. `INavigationItem` (Header, Description, Icon, Order, RegionTarget, NavigatePath) and `IToolPlugin` lifecycle (`OnNavigatedTo`, `OnNavigatedFrom`, optional `CanCloseAsync`). Existing throwing members (`Command`, `CommandParameter`, `IsSelected`) shall be removed or replaced, not left unimplemented. |
| FR-PLUG-02 | M | Each plugin shall be an independent Prism `IModule` registering its views, view models and services in `RegisterTypes`, and its navigation entry in `OnInitialized`. Plugin projects shall not reference each other. |
| FR-PLUG-03 | M | A plugin failure during initialization or command execution shall be isolated: it must not crash the shell. The shell shall show an error notification identifying the module and offer a retry/disable action. |
| FR-PLUG-04 | S | Modules shall be listed in a central catalog (configuration or attribute-based) with enable/disable state persisted per user; disabled modules are not loaded and disappear from navigation. |
| FR-PLUG-05 | S | Provide a template/sample plugin project (`ZoeProg.PlugIns.StyleTemplate` or documented template) with correct module, view, view model, service contract, unit tests and `.editorconfig` compliance as the reference implementation. |
| FR-PLUG-06 | C | Support discovering third-party/optional plugins from a `Plugins` folder with version/contract compatibility checks (`IPlugin` contract version), isolated load context, and logging of load errors. Built-in plugins may remain compile-time referenced. |
| FR-PLUG-07 | M | Each plugin's navigation item shall expose its ordering and visibility state through contracts; no plugin shall modify shell chrome directly. |
| FR-PLUG-08 | S | Cross-module communication shall use Prism `IEventAggregator` with typed `PubSubEvent<T>` messages (e.g. `CleanupCompletedEvent`, `SettingsChangedEvent`, `BusyStateChangedEvent`); direct coupling between plugin view models is prohibited. |

### 4.3 Clean Up Plugin (FR-CLEAN)

| ID | Priority | Requirement |
| --- | --- | --- |
| FR-CLEAN-01 | M | The plugin shall present a list of cleanup target groups with checkboxes, each with name and resolved path: user temp, Windows temp, Windows Installer patch cache, Windows Update download cache, Windows Logs, Prefetch, Crash Dumps, and any additional targets explicitly enabled by the user (Chrome cache, Steam redistributables) where detectable. |
| FR-CLEAN-02 | M | Scanning shall be cancellable (`CancellationToken` passed end-to-end), run off the UI thread with `Task.Run`, report real progress (files scanned / bytes measured), and never block the UI. |
| FR-CLEAN-03 | M | Scan results shall show per-item path, size (human-readable), last write time and file count per group and total reclaimable size. Results shall be rendered using UI virtualization (`VirtualizingStackPanel`, recycling) and support sort, search/filter and group toggles. |
| FR-CLEAN-04 | M | Missing/inaccessible directories shall not throw; access denied (`UnauthorizedAccessException`), path too long, locked files and I/O errors shall be collected into a per-item error state with reason, counted in the summary, and logged. |
| FR-CLEAN-05 | M | Deletion shall require explicit confirmation summarizing number of files and total size, and shall be cancellable with partial progress preserved in the result summary (deleted, skipped, failed, bytes freed). |
| FR-CLEAN-06 | M | Destructive operations shall follow a safe-delete strategy: default to moving to the Recycle Bin (via `SHFileOperation`/`IFileOperation` or `Microsoft.VisualBasic.FileIO.FileSystem`), with "permanent delete" as an explicit opt-in; never delete outside the resolved, allow-listed target roots (path canonicalization + containment check). |
| FR-CLEAN-07 | S | Provide a dry-run/preview mode (default for first use) that lists what would be deleted without deleting; allow excluding individual items and user-defined exclusion patterns before deletion. |
| FR-CLEAN-08 | S | Report elevation state clearly. Targets requiring administrator rights (Windows Temp, SoftwareDistribution, Prefetch, Logs, Installer cache) shall be marked "requires elevation"; the app shall offer to relaunch elevated (`runas`) for cleanup rather than silently failing. |
| FR-CLEAN-09 | S | Persist the user's group selection, exclusions and deletion mode; provide "select recommended" preset (safe temp folders only) and "select all". |
| FR-CLEAN-10 | S | Show a post-cleanup summary with reclaimed size and failures, offer "Show log" and update the navigation badge/total. |
| FR-CLEAN-11 | C | Detect files in use and suggest closing the blocking process or skipping; optionally integrate with the Audit plugin to show lock owners. |
| FR-CLEAN-12 | W | Registry cleaning, duplicate-file finding, disk defragmentation. |

### 4.4 Audit / Process Explorer Plugin (FR-AUDIT)

| ID | Priority | Requirement |
| --- | --- | --- |
| FR-AUDIT-01 | M | The plugin shall list currently running processes without running PowerShell in the UI thread: prefer `System.Diagnostics.Process.GetProcesses()` (or WMI/`Process` counters where needed) mapped to a typed `ProcessItem` (PID, name, path, company, start time, memory working set, total CPU time, threads, window title, elevated flag where obtainable). |
| FR-AUDIT-02 | M | Loading shall be asynchronous, non-blocking, fault-tolerant (a process exiting during enumeration must not fail the batch) and shall never call `.GetAwaiter()` in a constructor. Loading shall be triggered on navigation/refresh and shall be cancellable. |
| FR-AUDIT-03 | M | The view shall provide sortable columns, live text filter, refresh (F5) and optional auto-refresh interval, with a total process count. |
| FR-AUDIT-04 | S | Selecting a process shall show a details pane (path, command line if accessible, user, CPU, memory, module list optionally) and allow actions: open file location, copy details, and end task with confirmation. Ending a process shall handle access denied and show the result. |
| FR-AUDIT-05 | C | CPU and memory usage shall be sampled periodically (delta of `TotalProcessorTime`) and displayed as values/sparklines without freezing the UI. |
| FR-AUDIT-06 | S | Provide export of the process snapshot to CSV for support/diagnostics. |

### 4.5 Installed Applications Plugin (FR-APPS)

| ID | Priority | Requirement |
| --- | --- | --- |
| FR-APPS-01 | M | The plugin shall enumerate installed applications from HKLM/HKCU uninstall registry keys (32-bit and 64-bit views, plus per-user store apps where feasible via `PackageManager` or documented alternative), producing name, publisher, version, install date, estimated size, install location and uninstall command. |
| FR-APPS-02 | M | Enumeration shall be asynchronous with cancellation, resilient to malformed registry entries and access denied, and results shall be searchable, sortable and grouped (e.g. by publisher or install date). |
| FR-APPS-03 | S | Selecting an application shall show details and allow: open install location, launch uninstall (with confirmation; elevated only if required), copy product info. Uninstall commands shall be parsed safely (no shell string concatenation vulnerabilities) and the list refreshed afterwards. |
| FR-APPS-04 | S | Application list and summary (count, total estimated size) shall be exportable to CSV/JSON. |
| FR-APPS-05 | C | Flag applications whose install location no longer exists or whose uninstall entry is orphaned. |

### 4.6 Settings and Appearance (FR-SET)

| ID | Priority | Requirement |
| --- | --- | --- |
| FR-SET-01 | M | Consolidate the two settings implementations (`ZoeProg.Settings` inside the shell and the unused `ZoeProg.Setting` project) into one module with a single view model; delete or archive dead code. |
| FR-SET-02 | M | Implement an `ISettingsService` that persists strongly typed user settings to `%AppData%\ZoeProg\settings.json` using `System.Text.Json` (source-generated, versioned schema), with atomic write (temp file + replace), safe defaults on corrupt/missing file, and a backup/restore behavior. |
| FR-SET-03 | M | Appearance settings shall be functional end-to-end: Light/Dark/System-follow theme and accent color shall apply immediately through MahApps `ThemeManager`/`ControlzEx` and MaterialDesign theme resources, be previewed live, saved, and restored on next start. |
| FR-SET-04 | S | The settings view shall be organized in logical sections (Appearance, Cleanup, Notifications, Advanced/Diagnostics, About) with validation, "Apply"/"Reset to defaults" and unsaved-change indication. |
| FR-SET-05 | S | Provide these user preferences: startup module, confirm-before-delete, recycle-bin vs permanent delete, log level, auto-refresh intervals, language (if localization implemented). |
| FR-SET-06 | C | Follow Windows light/dark mode automatically (registry `AppsUseLightTheme` + `WM_SETTINGCHANGE` handling). |

### 4.7 Dialogs, Notifications, Logging and Diagnostics (FR-INFRA)

| ID | Priority | Requirement |
| --- | --- | --- |
| FR-INFRA-01 | M | Introduce async-aware command infrastructure (e.g. `AsyncDelegateCommand`/`AsyncRelayCommand` with `IsRunning`, `CanExecute`, exception surfacing, cancellation support) and ban `async void` except for event handlers. |
| FR-INFRA-02 | M | Provide a unified progress/cancellation service (bindable progress model: title, status, percent/indeterminate, cancel) and use it for every long-running operation; progress dialogs shall never be left open on exception (`try/finally`). |
| FR-INFRA-03 | M | Introduce structured logging behind `ILogger`/`ILogService` in Core (Serilog or Microsoft.Extensions.Logging file sink) writing rolling logs to `%LocalAppData%\ZoeProg\logs`; log module load, cleanup scans/deletes, errors with correlation to user-visible messages. |
| FR-INFRA-04 | M | Register global exception handlers (`Application.DispatcherUnhandledException`, `AppDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException`): log, show a friendly recoverable error dialog where possible, avoid silent crashes, and never write dump files into the repository. |
| FR-INFRA-05 | S | Replace ad-hoc `MessageBox`/`ShowProgressAsync` calls with a thin `IDialogService` wrapper supporting confirmation, info, error and progress dialogs with consistent MahApps styling. |
| FR-INFRA-06 | C | Add an in-app "Diagnostics" panel exposing log folder, app/OS/.NET versions, loaded modules and recent errors with "Copy diagnostics" for bug reports. |

### 4.8 Update and Distribution (FR-DIST)

| ID | Priority | Requirement |
| --- | --- | --- |
| FR-DIST-01 | S | Provide a working installer (MSIX or WiX/Inno Setup) per-user install, Start-menu shortcut, uninstall entry, and correct plugin/satellite file deployment. |
| FR-DIST-02 | C | Implement an update check against GitHub Releases (semantic version comparison, manual check + opt-in startup check, download page link or in-app download with verification). |
| FR-DIST-03 | S | Include app version, commit hash and build date in the About view and assembly metadata. |

---

## 5. Non-Functional Requirements

### 5.1 Performance and Responsiveness (NFR-PERF)

| ID | Requirement |
| --- | --- |
| NFR-PERF-01 | Cold start to interactive shell ≤ 3 s on a modern SSD machine; module navigation ≤ 150 ms perceived. |
| NFR-PERF-02 | No blocking I/O, filesystem enumeration, registry access, process enumeration or PowerShell execution on the UI thread. All such work is `async`/`await` with `Task.Run` where appropriate and `ConfigureAwait` hygiene in library code. |
| NFR-PERF-03 | Scanning 100,000 files shall keep the UI responsive (≤ 16 ms frame budget for interactions), show progress at least every 250 ms, and be cancellable within 500 ms. |
| NFR-PERF-04 | Large lists (> 10,000 rows) shall remain smooth through UI virtualization (never disable virtualization or wrap virtualized lists in `ScrollViewer`), `ObservableCollection` batch updates or `BindingOperations.EnableCollectionSynchronization` where cross-thread updates occur. |
| NFR-PERF-05 | Memory footprint for an idle shell ≤ 250 MB working set; no event-subscription or view-model leaks across repeated navigation (use `IDestructible`/weak subscriptions, verify with repeated navigation test). |

### 5.2 Reliability and Safety (NFR-REL)

| ID | Requirement |
| --- | --- |
| NFR-REL-01 | No destructive operation without confirmation and path allow-list validation; deletion paths are canonicalized (`Path.GetFullPath`) and verified to be descendants of the selected target root. Symbolic links/junctions/reparse points are not followed during recursive scan/delete. |
| NFR-REL-02 | All user-facing errors are actionable (what failed, why, what to do) and logged with exception details. No raw stack traces in dialogs. |
| NFR-REL-03 | Settings writes are atomic; corrupt settings fall back to defaults and are backed up before overwrite. |
| NFR-REL-04 | Cancellation and window closing during running work shall prompt when a destructive task is in flight, cancel gracefully and leave consistent state. |
| NFR-REL-05 | Repository hygiene: no `*.dmp`, `bin/`, `obj/`, or local artifacts committed; `.gitignore` updated accordingly. |

### 5.3 Security and Privacy (NFR-SEC)

| ID | Requirement |
| --- | --- |
| NFR-SEC-01 | Principle of least privilege: run as standard user by default; require explicit elevation only for operations that need it, and never persist elevated state. |
| NFR-SEC-02 | No network access unless a user-invoked feature (update check) requires it; no telemetry or data collection without explicit opt-in and documentation. |
| NFR-SEC-03 | Never construct PowerShell/shell command strings from unvalidated user input (`ProcessStartInfo.ArgumentList` preferred); avoid PowerShell entirely where .NET APIs exist. |
| NFR-SEC-04 | Logs may contain file paths but shall not record secrets, tokens or full environment dumps. |

### 5.4 Usability, Accessibility, Internationalization (NFR-UX)

| ID | Requirement |
| --- | --- |
| NFR-UX-01 | Full keyboard operability: tab order, focus visuals, access keys, shortcuts, logical focus on navigation, Esc closes dialogs. |
| NFR-UX-02 | UI Automation: AutomationProperties.Name/HelpText on interactive controls, live regions for progress/status, compatible with Narrator and screen readers. |
| NFR-UX-03 | High DPI: PerMonitorV2 DPI awareness, no clipped content at 100–200% scaling on 1080p and 4K; layouts use Grid/star sizing rather than fixed pixel sizes where possible. |
| NFR-UX-04 | Consistent visual design across modules: shared styles/templates in one ResourceDictionary; no duplicated imperative brushes; MahApps + MaterialDesign resources reconciled (single source of truth). |
| NFR-UX-05 | All visible strings are localizable (resource-based, `.resx` in a `Resources` folder); default `en-US`, UI culture respected for dates/numbers/sizes. No hard-coded strings in XAML/code-behind. |
| NFR-UX-06 | Empty, loading, error and permission-denied states are explicitly designed for every plugin view. |

### 5.5 Maintainability and Testability (NFR-MAINT)

| ID | Requirement |
| --- | --- |
| NFR-MAINT-01 | Follow `src/.editorconfig` (4 spaces, file headers, `using` inside namespace, `this.` qualification, StyleCop) with treat-warnings-as-errors for analyzer rules in CI; remove `NotImplementedException` stubs from shipped code. |
| NFR-MAINT-02 | MVVM boundaries: views contain no business logic; view models depend on interfaces only; services are constructor-injected via Unity and registered per lifetime explicitly (singleton for stateless/shared services). |
| NFR-MAINT-03 | Nullable reference types enabled solution-wide; no `#nullable disable`; public APIs documented. |
| NFR-MAINT-04 | Add xUnit test projects (`tests/ZoeProg.Core.Tests`, `tests/ZoeProg.PlugIns.CleanUp.Tests`, etc.) covering pure logic: path canonicalization/containment, cleanup target filtering and error aggregation, settings serialization/migration, process/app data mapping, command enable/disable, view models (with `NSubstitute`/`Moq` fakes). No test shall touch the real user filesystem or registry (use temp dirs and abstractions). |
| NFR-MAINT-05 | CI (`.github/workflows/build.yml`) restores/builds/tests the solution from `src/ZoeProg.sln` on Windows with .NET 10, fails on test failure, publishes coverage, and uploads build artifacts. |
| NFR-MAINT-06 | DocFX documentation builds without warnings and is regenerated on release; README/REQUIREMENTS kept in sync with implemented features. |

---

## 6. Architecture and Technical Constraints

| Topic | Decision / Constraint |
| --- | --- |
| Runtime | .NET 10 (`net10.0-windows` for WPF, `net10.0` for Core), SDK-style projects, nullable enabled. |
| UI composition | Prism 8.1 (`Prism.Unity`, `PrismApplication`, `IModule`, regions, `IDialogService`-style abstractions, `IEventAggregator`). |
| Shell chrome | MahApps.Metro 2.4.10 `MetroWindow` + `HamburgerMenu`; custom region adapters in `src/ZoeProg/Extensions` remain the extension point. |
| Styling | MaterialDesignThemes 4.9 + MahApps compatibility; theme switching must go through MahApps `ThemeManager` and MaterialDesign theme resources together. |
| Layering | `ZoeProg.Core` holds contracts/models (no WPF dependencies beyond `ICommand` if unavoidable; prefer plain types); `ZoeProg.Infrastructure` holds implementations (PowerShell, file system, registry, logging); `ZoeProg` is shell/bootstrap; `ZoeProg.PlugIns.*` depend on Core/Infrastructure contracts, never on each other. |
| Threading | UI thread only touches bindable state; background work returns plain data; marshal via `Dispatcher.InvokeAsync` or `IProgress<T>`/`SynchronizationContext`; cancellation tokens flow from view model to service. |
| DI lifetimes | Register services explicitly (`RegisterSingleton` for settings/logging; `Register` for per-view services); avoid service locator outside module bootstrap. |
| Navigation | Module views are registered to regions or navigated via `NavigatePath`; view models implement `INavigationAware`/`IDestructible` where lifecycle matters. |
| Persistence | JSON settings only; no database. Cleanup logs are plain text/JSON lines. |
| Packaging | `src/ZoeProg.Installer` produces a per-user installable package; plugin DLLs deployed alongside the executable. |
| Tooling | Visual Studio 2022+/`dotnet` CLI, StyleCop.Analyzers, xUnit, DocFX. |

---

## 7. Acceptance Criteria and Definition of Done

A requirement is **Done** only when all of the following hold:

1. Implemented behind the existing MVVM/Prism conventions with no `NotImplementedException` in reachable paths.
2. Covered by automated tests for logic and view-model behavior (where UI-only, a documented manual test script exists under `docs/` or the PR).
3. No UI-thread blocking; operations honor cancellation and report progress.
4. Errors are handled, logged and surfaced as actionable messages; no unhandled exception reaches users in normal use.
5. String resources, automation names, keyboard access and high-DPI layout verified.
6. StyleCop/analyzers and nullable build clean in CI on Windows with .NET 10.
7. Documentation updated (`README.md` features, this file if scope/priorities change, DocFX where public API changes).
8. No new dumps, build outputs, credentials or machine-specific paths committed.

### 7.1 Acceptance Scenarios (representative)

- **AC-CLEAN-01:** Given Temp contains 3 files (2 deletable, 1 locked) and the user scans and confirms deletion to Recycle Bin, when deletion completes, then the summary shows 2 deleted, 1 failed with reason, bytes reclaimed, the locked file remains untouched, and the UI stayed responsive and cancellable.
- **AC-CLEAN-02:** Given a selected target root `C:\Windows\Temp` and a candidate path resolving to `C:\Windows\System32\...` (via `..` or junction), when deletion is requested, then the path is rejected and logged, and no file outside the root is touched.
- **AC-AUDIT-01:** Given a process exits between enumeration start and mapping, when the list loads, then remaining processes are shown and no exception dialog appears.
- **AC-AUDIT-02:** Given the Audit module is opened twice in a row, then no duplicate subscriptions or memory growth occur and a refresh loads fresh data.
- **AC-SET-01:** Given the user selects Dark theme and applies, then all shell and plugin views update immediately, the choice survives restart, and resetting defaults restores Light/System defaults.
- **AC-SHELL-01:** Given the app is running, when launched a second time, then the existing window is activated and the second process exits within 2 s.
- **AC-PLUG-01:** Given a plugin's `OnInitialized` throws, when the app starts, then the shell still opens, logs the failure, and shows an error for that module only.
- **AC-SET-02:** Given `settings.json` is truncated/invalid JSON, when the app starts, then defaults load, the corrupt file is backed up, and a warning is logged.

---

## 8. Risks and Open Questions

| # | Risk / Question | Mitigation / Decision needed |
| --- | --- | --- |
| 1 | Windows elevation and safe-delete behavior for system folders differ across Windows 10/11 builds. | Spike `IFileOperation`/Recycle Bin on Windows 10 and 11; abstract behind `IFileDeleteService` with tests. |
| 2 | Prism 8 + .NET 10 compatibility and Unity maintenance status. | Validate full navigation/dialog flow on .NET 10 early (M0); fallback plan Prism 9/DryIoc if blocking issues found. |
| 3 | MahApps 2.4.x + MaterialDesign 4.9 theming conflicts when switching Light/Dark. | Create shared theme service and visual regression checklist; avoid hard-coded brushes. |
| 4 | PowerShell dependency (`Ghis.PowershellLib`) adds startup latency and security surface. | Replace with .NET APIs (`Process`, registry, `FileSystem`) where possible; keep PowerShell only as optional fallback behind an interface. |
| 5 | Should third-party plugin loading (FR-PLUG-06) ship in v1? | Decide after FR-PLUG-01..05; default to built-in modules first. |
| 6 | Store apps enumeration requires WinRT APIs; packaging implications. | Confirm target framework compatibility; mark FR-APPS-01 store coverage as stretch. |
| 7 | Localization scope (English only vs multi-language). | Confirm languages; architecture ready via `.resx` regardless. |
| 8 | Installer technology (MSIX vs WiX vs Inno) and code-signing availability. | Decide with release owner; unsigned builds documented as such. |

---

## 9. Delivery Roadmap

| Milestone | Focus | Requirements covered |
| --- | --- | --- |
| **M0 — Foundation & stabilization** | Fix build/test pipeline, remove stubs/dumps, contracts redesign, async infrastructure, logging, global exception handling, settings service foundation, single instance, window state. | NFR-MAINT-01/04/05, NFR-REL-05, FR-PLUG-01/02, FR-INFRA-01..04, FR-SHELL-01/02/04/09, FR-SET-01/02 |
| **M1 — Clean Up production-ready** | Safe scanning with progress/cancel, virtualization, sizes, confirmation, recycle-bin deletion, containment checks, elevation handling, summary/log, exclusions, persisted selection. | FR-CLEAN-01..10, FR-SHELL-05/10, NFR-PERF-03/04, NFR-REL-01..04, FR-SET-03 |
| **M2 — Audit & Applications** | Real process enumeration + details/actions/export; installed apps enumeration + details/uninstall/export. | FR-AUDIT-01..06, FR-APPS-01..05 |
| **M3 — Polish & extensibility** | Theme switching end-to-end, plugin template/sample, cross-module events, diagnostics panel, accessibility/i18n pass, DocFX refresh. | FR-SET-03..06, FR-PLUG-03..08, FR-INFRA-05/06, FR-DIST-03, NFR-UX-01..06 |
| **M4 — Distribution** | Installer, update check, release notes, signed builds (if available). | FR-DIST-01/02, NFR-SEC-01/02 |

---

## 10. Traceability Summary

| Requirement group | Primary projects | Key verification |
| --- | --- | --- |
| FR-SHELL | `ZoeProg` | Navigation tests, manual UI script, window-state unit tests |
| FR-PLUG | `ZoeProg.Core`, plugins | Module load/isolation tests, plugin template test |
| FR-CLEAN | `ZoeProg.PlugIns.CleanUp` | Service tests with temp dirs, view-model tests, manual safety script |
| FR-AUDIT | `ZoeProg.PlugIns.Audit` | Mapping tests with fake process provider, view-model tests |
| FR-APPS | `ZoeProg.PlugIns.ApplicationList` | Registry abstraction tests, view-model tests |
| FR-SET | `ZoeProg.Settings` (consolidated), `ZoeProg` | Settings service round-trip/corruption tests, theme apply tests |
| FR-INFRA | `ZoeProg`, `ZoeProg.Infrastructure`, `ZoeProg.Core` | Logging tests via sink, command tests, exception handler verification |
| FR-DIST | `ZoeProg.Installer`, CI | Install/uninstall manual checklist, version metadata test |
| NFR-* | all | CI gates, analyzer clean build, performance and accessibility checklists in PR template |

---

*Changes to this document require a pull request updating the version table and, where priorities shift, the roadmap.*
