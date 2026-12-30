# Shape the State – Agent Instructions

## Compilation & Code Checks (MANDATORY)
- **Never trigger Unity compilation, recompilation, code reload, or builds** — do not call Unity MCP/pipeline compile/recompile commands (e.g. `script_recompile`), builds, Play Mode launch for compilation, or any operation whose purpose is to check for compile errors.
- Validate code edits with **Rider MCP** inspections instead: `lint_files`, `get_file_problems`, `get_project_problems`.
- Only run a Unity compile/build when the user explicitly asks for it.

## Framework & Toolchain
- **Unity 7000.0.0b2** (Unity 7 Beta, **CoreCLR** scripting backend), **URP 17.7.0** (2D Renderer), **C# 14**, **nullable disabled**
- **New Input System only** (`com.unity.inputsystem` 7.0.0; `activeInputHandler: 1`). Legacy Input Manager / `UnityEngine.Input` is deprecated and disabled.
- **Extenject** for all DI - `Solar-Harmony/Extenject` fork of upstream `Mathijs-Bakker/Extenject` consumed as UPM Git package `com.svermeulen.extenject` (`https://github.com/Solar-Harmony/Extenject.git?path=UnityProject/Assets/Plugins/Zenject/Source`). Namespace remains `Zenject`. Do not use Unity's native DI. The old `Assets/Plugins/Zenject/` folder no longer exists.
- **UI Toolkit** for UI (UXML/USS in `_ShapeTheStateAssets/UI/`), not uGUI Canvas
- **ArtificeToolkit** for custom inspectors (`[Required]`, `[BoxGroup]`, `[InlineProperty]`, etc.)
- **Unity MCP** for scene manipulation, asset operations, and console reading is available (never for compiling — see above)

## Assembly Boundaries
Multiple game assemblies; each defines hard reference boundaries.

Each assembly is a manually authored `.csproj` under `Assets/` (`Unity.Sdk`, or `Unity.Test.Sdk` only for test assemblies). Reference another game assembly with a relative `<ProjectReference>`; reference Unity packages with `<UpmProjectReference>` (`*.gen.csproj`). Editor-only assemblies declare `<UnityPlatformInclude>Editor</UnityPlatformInclude>` — Unity's generated `*.comp.targets` exclude them from player builds automatically. Keep editor-only project folders out of folders named `Editor` (the generated `Assembly-CSharp-Editor.gen.csproj` globs those); use `EditorOnly/`. Shared properties, analyzer references and design-time asset globs live in `UnityProject.Build.props`; rely on the SDK's default compile globs (add `<Compile Remove>` only for nested subproject folders) and do not add the converter's `<Reference>` plugin blocks.

## DI Wiring
Separate scene `MonoInstaller`s:
- `GameplayInstaller.InstallBindings()` — gameplay services, CrowdCore modules, and `PolymorphicBind<T>()`
- `UIInstaller.InstallBindings()` — views/presenters (auto-binds `MonoUI` views and `IPresenter`s)
- `ConfigInstaller.InstallBindings()` — creates and binds `ConfigService` and config instances

## Error Handling
- A null reference on a **required** serialized field or injected dependency is a programming error (the designer misconfigured the scene/prefab), not a precondition or a runtime player input. **Fail loudly** — throw `InvalidOperationException` (or dereference so it NREs) with a clear message. Never silently swallow it with a `!= null` guard or an early `return`.
- Only fields that are genuinely **optional by design** may be null-checked. If a field is optional, say so explicitly and fall back deliberately; don't use the same null-check to mask a missing required reference.

## GameConfig System
- Classes marked `[RegisterConfig]` (in `SolarHarmony.Config`) are **auto-discovered** via `TypeCache` and bound into the container as singletons.
- A config **must be a `ScriptableObject`**, the **only class in its own file**, named after the class (file = class name). Unity binds SO assets by script meta-GUID, so renames/moves of the class + file are safe. Do NOT nest config classes or put them as secondary classes in another file — `MonoScript` resolution fails and assets get `m_Script: {fileID: 0}`.
- Each config type gets **one asset** auto-created in `_ShapeTheStateAssets/Settings/Configs/` (e.g. `GameplayLoopControllerConfig.asset`). One asset per config = granular VCS diffs.
- `GameConfig.asset` (`_ShapeTheStateAssets/Settings/`) is a **plain `ConfigRegistry` ScriptableObject** — NOT a Zenject installer. It references every config asset (`List<ScriptableObject> Configs`), holds no data, and is referenced by the scene's `ConfigInstaller` MonoBehaviour (`_configRegistry`). It is **not** in the SceneContext installer list.
- Runtime binding happens in `ConfigInstaller.InstallBindings()`: it creates a `ConfigService` from the registry, binds it `.AsSingle().NonLazy()`, then binds each config `Container.Bind(config.GetType()).FromInstance(config).IfNotBound()`, skipping `[RegisterConfig(EditorOnly = true)]`. Services take the config via constructor or `[Inject]`. `ConfigService` caches instances at construction — no `AssetDatabase` load per access.
- Editor access to a config asset **never touches Zenject**: `ConfigRegistrySync.GetConfig<T>()` (cached registry lookup + typed `Get<T>()` on the registry, which builds a `Dictionary<Type, ScriptableObject>` cache).
- **DO NOT manually add configs to the registry.** `ConfigRegistrySync` keeps registry + assets in sync:
  - New `[RegisterConfig]` classes get an asset created and registered automatically.
  - **Renames auto-migrate:** after a class rename the asset file keeps its old name but its type already matches (script GUID unchanged), so `ConfigRegistrySync` renames the file to `{TypeName}.asset` instead of creating a fresh (empty) asset.
  - **Code Reload is OFF**, so `[DidReloadScripts]`/`[InitializeOnLoad]` do not re-fire after compiles. Sync is driven by `ConfigAssetPostprocessor` (new `.cs` imported), `ConfigRegistry.OnValidate` (list repair only), and menu items `Solar Harmony/Config Registry/Rebuild Config Assets` + `Prune Orphaned Config Assets`.
  - Assets whose class no longer has `[RegisterConfig]` are dropped from the registry but **never auto-deleted** — run "Prune" to delete them.
- Inspector: `ConfigRegistryEditor` renders configs inside the `GameConfig.asset` inspector (single-column boxes + search + category chips). Toolbar button "⚙ Config Editor" selects the registry.
- Per-instance scene data (e.g. `ThroneRoomEdgeSnapper._edgeOffset`, effectors' object references) stays on the scene — configs are for singleton tuning. Multi-instance data like light presets use `[CreateAssetMenu]` ScriptableObject assets (`_ShapeTheStateAssets/Settings/TimeOfDay/`) referenced from the scene.

## Polymorphic Binding
`GameplayInstaller.PolymorphicBind<T>()` scans the Gameplay assembly (`GetType().Assembly`) for concrete implementations of `IQuery`, `ICommand`, `ICrowdModuleService`, and `ICrowdBehaviorService`. New implementations are bound automatically — no installer changes needed.

## Play Mode
- **Code Reload: OFF**, **Scene Reload: OFF** (`EditorSettings.m_EnterPlayModeOptions = 3`, "Do not reload Code or Scene"). Unity 7 uses `AssemblyLoadContext` code reload; "domain reload" is legacy terminology.
- Static state persists across Play/stop cycles. `[InitializeOnLoad]` and static constructors do NOT re-run when entering Play Mode again.
- Scene objects keep their state when entering Play Mode; exiting Play Mode always reloads the scene from its pre-Play backup.

## UI
- Uses UI Toolkit (UIElements) with PanelSettings assets
- Player-facing text MUST use `LocalizedString` / `TableReference` from Unity Localization — never raw strings
- Localization tables: `Dialogues` and `GeneralGameplay` (English + French)

## Unity MCP
- **com.coplaydev.unity-mcp** is installed — use Unity MCP tools for scene manipulation, GameObject management, asset operations, console reading, and script editing. Prefer these over direct file I/O for Unity-specific tasks.
- **Never use Unity MCP/pipeline to compile, recompile, or build** — validate edits with Rider MCP linting instead (see Compilation & Code Checks).

## Commands
- **Test framework:** `com.unity.test-framework` 1.9.0 (standard UTF/NUnit). Existing test project: `Assets/SolarHarmonyLib/SerializedCommands/Tests/SerializedCommands.Tests.csproj`. If adding tests, create a manually authored test `.csproj` (`Unity.Test.Sdk`, `IsUnityTestAssembly=true`, `UnityPlatformInclude=Editor`, referencing `UnityEngine.TestRunner.gen.csproj` / `UnityEditor.TestRunner.gen.csproj`); player/editor exclusion is automatic from `UnityPlatformInclude`. Upstream Extenject tests/fixtures use standard UTF/NUnit with `ZenjectUnitTestFixture` / `ZenjectIntegrationTestFixture`.
- **No CI/CD** configured
- **No lint/format config** except a minimal `.editorconfig` disabling Rider's folder/namespace-matching warning (`CheckNamespace`); rely on Rider MCP linting
- **Build scene:** `_ShapeTheStateAssets/Scenes/KingdomWorld.unity`

## Editor Tooling
- **GameConfig Toolbar Button** — "⚙ Game Config" button on Unity toolbar
- **TimeOfDay Toolbar** — Day/Sunset/Twilight/Night toggle buttons
- **Dialogue Outliner** — Editor window for visualizing dialogue sequences at runtime
- **Assets/Resave** menu item — re-saves all ScriptableObjects in selection/folder
- **Artifice Validators** — custom validation for configs and localized string constraints
