# Shape the State – Agent Instructions

## Framework & Toolchain
- **Unity 6000.x** (Unity 6), **URP 17.x** (2D Renderer), **C# 14**, **nullable disabled** (all `.csc.rsp`)
- **New Input System only** — old Input Manager is disabled
- **Zenject** for all DI (`Assets/Plugins/Zenject/`). Do not use Unity's native DI.
- **UI Toolkit** for UI (UXML/USS in `_ShapeTheStateAssets/UI/`), not uGUI Canvas
- **ArtificeToolkit** for custom inspectors (`[Required]`, `[BoxGroup]`, `[InlineProperty]`, etc.)
- **Unity MCP** for scene manipulation is available

## Assembly Boundaries
Multiple game assemblies; each defines hard reference boundaries.

To reference types from another assembly, update the `.asmdef` GUID references. All `autoReferenced: true`.

## DI Wiring
`GameInstaller` (MonoBehaviour on a scene GameObject) installs both:
- `GameplayInstaller.Install()` — all gameplay services
- `UIInstaller.Install()` — `SpeechBubble` + `PlayerChoices`

## Error Handling
- A null reference on a **required** serialized field or injected dependency is a programming error (the designer misconfigured the scene/prefab), not a precondition or a runtime player input. **Fail loudly** — throw `InvalidOperationException` (or dereference so it NREs) with a clear message. Never silently swallow it with a `!= null` guard or an early `return`.
- Only fields that are genuinely **optional by design** may be null-checked (e.g. `SpeakerSO.AvatarSpeak` — no talk sprite — or `ViewportEdgeAnchor._offStageTarget` — an object that never leaves the stage). If a field is optional, say so explicitly and fall back deliberately; don't use the same null-check to mask a missing required reference.

## GameConfig System
- Classes marked `[RegisterConfig]` (in `SolarHarmony.Config`) are **auto-discovered** via `TypeCache` and bound into the container as singletons.
- A config **must be a `ScriptableObject`**, the **only class in its own file**, named after the class (file = class name). Unity binds SO assets by script meta-GUID, so renames/moves of the class + file are safe. Do NOT nest config classes or put them as secondary classes in another file — `MonoScript` resolution fails and assets get `m_Script: {fileID: 0}`.
- Each config type gets **one asset** auto-created in `_ShapeTheStateAssets/Settings/Configs/` (e.g. `GameplayLoopControllerConfig.asset`). One asset per config = granular VCS diffs.
- `GameConfig.asset` (`_ShapeTheStateAssets/Settings/`) is a **plain `ConfigRegistry` ScriptableObject** — NOT a Zenject installer. It references every config asset (`List<ScriptableObject> Configs`), holds no data, and is referenced by the scene's `GameInstaller` MonoBehaviour (`_configRegistry`). It is **not** in the SceneContext installer list.
- Runtime binding happens in the **main installer** (`GameInstaller.InstallConfigs`): it creates a `ConfigService` from the registry, binds it `.AsSingle().NonLazy()`, then binds each config `Container.Bind(config.GetType()).FromInstance(config).IfNotBound()`, skipping `[RegisterConfig(editorOnly: true)]`. Services take the config via constructor or `[Inject]`.
- Editor access to a config asset **never touches Zenject**: `ConfigRegistrySync.GetConfig<T>()` (cached registry lookup + typed `Get<T>()` on the registry, which builds a `Dictionary<Type, ScriptableObject>` cache). The runtime `ConfigService` caches instances at construction — no `AssetDatabase` load per access.
- **DO NOT manually add configs to the registry.** `ConfigRegistrySync` keeps registry + assets in sync:
  - New `[RegisterConfig]` classes get an asset created and registered automatically.
  - **Renames auto-migrate:** after a class rename the asset file keeps its old name but its type already matches (script GUID unchanged), so `ConfigRegistrySync` renames the file to `{TypeName}.asset` instead of creating a fresh (empty) asset.
  - **Domain Reload is OFF**, so `[DidReloadScripts]`/`[InitializeOnLoad]` do not re-fire after compiles. Sync is driven by `ConfigAssetPostprocessor` (new `.cs` imported), `ConfigRegistry.OnValidate` (list repair only), and menu items `Solar Harmony/Config Registry/Rebuild Config Assets` + `Prune Orphaned Config Assets`.
  - Assets whose class no longer has `[RegisterConfig]` are dropped from the registry but **never auto-deleted** — run "Prune" to delete them.
- Inspector: `ConfigRegistryEditor` renders configs inside the `GameConfig.asset` inspector (single-column boxes + search + category chips). Toolbar button "⚙ Config Editor" selects the registry.
- Per-instance scene data (e.g. `ThroneRoomEdgeSnapper._edgeOffset`, effectors' object references) stays on the scene — configs are for singleton tuning. Multi-instance data like light presets use `[CreateAssetMenu]` ScriptableObject assets (`_ShapeTheStateAssets/Settings/TimeOfDay/`) referenced from the scene.

## Polymorphic Binding
`GameplayInstaller.PolymorphicBind<T>()` scans all assemblies for concrete implementations of `IWorldCondition` and `ISideEffect`. New implementations of these interfaces are bound automatically — no installer changes needed.

## Play Mode
- **Domain Reload: OFF**, **Scene Reload: ON**
- Static state persists across play/stop cycles. `[InitializeOnLoad]` and static constructors do NOT re-run when entering play mode again.

## UI
- Uses UI Toolkit (UIElements) with PanelSettings assets
- Player-facing text MUST use `LocalizedString` / `TableReference` from Unity Localization — never raw strings
- Localization tables: `Dialogues` and `GeneralGameplay` (English + French)

## Unity MCP
- **com.coplaydev.unity-mcp** is installed — use Unity MCP tools for scene manipulation, GameObject management, asset operations, console reading, and script editing. Prefer these over direct file I/O for Unity-specific tasks.

## Commands
- **No tests exist** despite `com.unity.test-framework` being installed. If adding tests, create a test `.asmdef`.
- **No CI/CD** configured
- **No lint/format config** (no `.editorconfig`)
- **Build scene:** `_ShapeTheStateAssets/Scenes/KingdomWorld.unity`

## Editor Tooling
- **GameConfig Toolbar Button** — "⚙ Game Config" button on Unity toolbar
- **TimeOfDay Toolbar** — Day/Sunset/Twilight/Night toggle buttons
- **Dialogue Outliner** — Editor window for visualizing dialogue sequences at runtime
- **Assets/Resave** menu item — re-saves all ScriptableObjects in selection/folder
- **Artifice Validators** — custom validation for configs and localized string constraints
