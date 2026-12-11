# UI sources and integration
Kenney UI Pack — https://kenney.nl/assets/ui-pack — CC0.
Kenney Game Icons — https://kenney.nl/assets/game-icons — CC0.
Original assets and licenses are in Assets/ThirdParty/Kenney.
Selected runtime textures are in Assets/Resources/UI/Kenney.

UnityScreenNavigator — https://github.com/Haruma-K/UnityScreenNavigator
Source archive pinned to c7c0c367f82811f6077cc27bf7739c3c058a4a6b, MIT license included.
Archived for reference. This uGUI navigation library is not installed into the current IMGUI runtime.
Dragon Crashers official layout reference:
https://discussions.unity.com/t/the-unity-ui-toolkit-sample-dragon-crashers-a-mini-manual/316300
The official guide server blocked local archival. The Asset Store project was not imported.

Runtime integration is in Scripts/UI/CommonMenuUI.cs and Core/MenuSettingsStore.cs.
Open Assets/Scenes/MainRoom.unity and enter Play. Gear or Escape opens the pause menu.
Settings provide master volume, window/fullscreen, 60/120 FPS and Korean/English menu labels.
Settings persist separately from progress in LastForgePlayable-v1/menu-settings.json.
Fullscreen is applied in builds. Gameplay text retains the existing Korean labels.
Practice sessions use a unique temporary settings directory.
Apply saves, Cancel discards the draft. Defaults requires confirmation and then Apply.
No title scene or new-game reset has been added.

Verification
C# UI compilation with Unity response-file references passed.
Temporary-store roundtrip, backup generation and corrupt-file overwrite protection passed.