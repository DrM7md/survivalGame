# Wildhaven context

New offline, single-player source project targeting Unity 6000.0.85f2, Built-in Render Pipeline, Windows x64 Mono and Android ARM64 IL2CPP. All world geometry and audio are procedural. Arabic labels are pre-shaped for legacy TextCore and rendered with the included OFL Noto font. Runtime UI uses built-in UI Toolkit and legacy input, with no UPM/gameplay/service package dependencies.

## Ownership and entry

PineValley.unity contains one GameSession component. Awake explicitly composes ForestWorld, SurvivorPawn, OrbitCamera, ForestAudio, GameHud and SaveStore. No runtime scene lookup or global singleton is required. Runtime/editor assemblies are separate. SurvivalRules is engine-independent and owns gameplay state. SaveData is the versioned DTO. SaveStore adapts Unity JsonUtility and persistentDataPath storage. Nodes get deterministic IDs from world generation; depleted nodes and player-built fires persist.

## Authorized scope

First playable survival prototype: gather, six-piece shelter, campfires, food, stamina, cold, day/night, survive first night, reset/pause/local saves; keyboard/mouse and mobile touch. No paid assets, cloud accounts, multiplayer, publishing, advertising, analytics, or external messages. User's Tripo/fal/Higgsfield/Meshy image was an inquiry only, not authorization to generate assets with those services.

## Validation

47 .NET 8 rule/syntax checks passed; see Tests/validation-results.txt. Font glyph coverage and scene script GUID checked. Unity Editor, Unity licensing client, Android SDK, actual Player builds and device validation were unavailable. The source has NOT been Unity-compiled or visually validated. Do not describe the project as a tested EXE/APK. Read README-AR.md for import/build and remaining checks. Avoid creating claims of runtime proof from source inspection.

## Editing

Retain shader Resources/WildhavenLit.shader with the Built-in renderer. UI text source: Tools/arabic-strings.json; regenerate Ar.cs with generate-arabic.py. Manual .meta GUIDs are only provided where scene/code references need stability; Unity creates importer-specific metadata at first import. Preserve generated GUIDs after import. build Configure explicitly changes player/input/graphics/build settings; it should run before Play/Build in a new project. Do not accept EULAs, log in, activate licenses, or publish on the user's behalf without authorization.
