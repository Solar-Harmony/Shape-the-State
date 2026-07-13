# Shape the State – Agent Instructions

## Framework & Toolchain
- **Unity 6000.x** (Unity 6), **URP 17.x** (2D Renderer), **C# 14**, **nullable disabled** (all `.csc.rsp`)
- **New Input System only** — old Input Manager is disabled
- **Zenject** for all DI (`Assets/Plugins/Zenject/`). Do not use Unity's native DI.
- **UI Toolkit** for UI (UXML/USS in `_ShapeTheStateAssets/UI/`), not uGUI Canvas
- **ArtificeToolkit** for custom inspectors (`[Required]`, `[BoxGroup]`, `[InlineProperty]`, etc.)

## Assembly Boundaries
Five game assemblies; each defines hard reference boundaries:
| Assembly | Path |
|----------|------|
| `GameConfig` | `ShapeTheState/GameConfig/` |
| `Utils` | `ShapeTheState/Utils/` |
| `UI` | `ShapeTheState/UI/` |
| `Gameplay` | `ShapeTheState/Gameplay/` |
| `GameplayEditor` | `ShapeTheState/GameplayEditor/` (Editor-only) |

To reference types from another assembly, update the `.asmdef` GUID references. All `autoReferenced: true`.

## DI Wiring
`GameInstaller` (MonoBehaviour on a scene GameObject) installs both:
- `GameplayInstaller.Install()` — all gameplay services
- `UIInstaller.Install()` — `SpeechBubble` + `PlayerChoices`

## GameConfig System
- Classes with `[GameConfigAttribute]` are **auto-discovered** via `TypeCache` and added to `GameConfigInstaller.Configs` as `[SerializeReference]` objects
- `GameConfigInstaller.asset` at `_ShapeTheStateAssets/Settings/`
- Auto-binds each config as `FromInstance().IfNotBound()` in the container
- DO NOT manually add configs to the asset — `OnValidate` auto-syncs them
- ArtificeToolkit attribute drawers provide the custom inspector for configs

## Polymorphic Binding
`GameplayInstaller.PolymorphicBind<T>()` scans all assemblies for concrete implementations of `IWorldCondition` and `ISideEffect`. New implementations of these interfaces are bound automatically — no installer changes needed.

## Play Mode
- **Domain Reload: OFF**, **Scene Reload: OFF**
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
