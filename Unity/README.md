# Last Exit — Unity migration

The native Unity game lives in `Unity/LastExit`. Open that folder as a project in Unity Hub using **Unity 6000.7.1f1**, then open `Assets/Scenes/LastExit.unity` and press **Play**. You can also choose **Tools → Last Exit → Open Main Scene**.

From a PowerShell terminal at the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File .\Unity\unity.ps1 Open
```

## What is playable

- Native Unity UI Toolkit menu, tour setup, country route map, travel, stop screens, shops, band inventory and show selection.
- Normal mode starts with character creation: choose a name, one of eight portraits, a genre and a band position, then select one of three offered bandmates. Starter mode starts with a shared-genre trio and extra show cards.
- The Band tab shows every current member together. Click a member for talent, current/maximum stamina, charisma, genre, learned styles, perks/drawbacks, hometown and personal items. Members bring their role's instrument; shared vehicle supplies stay on the Gear tab. Other members can be dismissed, while your main character stays for the tour.
- Full-band recruitment and the final booking desk use the same member cards to inspect and replace a musician. Recruiting an inspected replacement uses the existing seat; adding another seat still has its normal cost. Learned songs remain available after their musician leaves.
- US/Canada routes, vehicles, fuel costs, fatigue, cash loss condition, recruits, hometown departures, genre lessons, mystery events and music-store song purchases.
- Portraits, multiple music styles per member, stacked perks/drawbacks, In Sync and Genre Bender bonuses, owned songs and venue preferences.
- All 15 existing original test tracks and their beat maps. Shows use Unity audio playback with one lane per musician, **A / S / D / F / G / H**, **Space** reserved for drums, cards on **1–3**, and **Escape** to pause. Mouse/touch also works on lanes and cards.
- Moving crowd foreground, visible green hit windows and gold perfect windows, mute/volume controls and reduced motion setting.
- Settings include **Windowed**, **Borderless** and **Fullscreen** display modes. The selection is saved between launches; returning to Windowed restores the previous window size. Display changes apply in the standalone game; Editor Play mode stores the choice without changing the Game view.
- Finale booking requirements, warm-up shows and missing-equipment help, contract rewards, retirement and longer international legs.
- Separate native checkpoint saved before/after stop decisions. Shows and drives resume from the last stop rather than mid-song or mid-drive.

The browser game and the older WebView2 executable remain available. This is a first native migration, with a new Unity interface. Browser/WebView2 saves are not imported. Menu ambience, browser-specific visual effects and exact visual parity are not part of this version. Controller support and mobile layouts need a separate pass; desktop at **1280×720 or larger** is the initial target.

## Build a Windows executable

In Unity choose **Tools → Last Exit → Build Windows Player**, or close the Editor and run:

```powershell
powershell -ExecutionPolicy Bypass -File .\Unity\unity.ps1 Build
```

The result is `Unity/LastExit/Builds/Windows/LastExit.exe`. Distribute the Windows folder, including its `_Data`, `MonoBleedingEdge`, `D3D12` folders and Unity DLLs. Omit any `BackUpThisFolder_ButDontShipItWithYourGame` folder. This native build does not use the old desktop WebView2 wrapper.

## Tests

Use **Window → General → Test Runner** to run EditMode and PlayMode checks. With the project closed:

```powershell
powershell -ExecutionPolicy Bypass -File .\Unity\unity.ps1 Test
```

Results and logs are in `Unity/LastExit/Logs`. Checks cover the tour rules, checkpoint serialization, song ownership, genre bonuses, route/finale requirements, audio imports and the native runtime screens.

## Where to work next

| Location inside `Unity/LastExit` | Purpose |
| --- | --- |
| `Assets/LastExit/Scripts/GameData.cs` | Data types, catalog loading, atomic checkpoint writes and backup recovery |
| `Assets/LastExit/Scripts/TourRules.cs` | Tour rules, events, economy, recruitment, shops and finale progression |
| `Assets/LastExit/Scripts/RhythmSession.cs` | Beat scheduling, lane assignment, timing judgments, crowd and cards |
| `Assets/LastExit/Scripts/LastExitGame.cs` | Screen flow, runtime UI, audio and input |
| `Assets/LastExit/Scripts/RouteMap.cs` | Native country and route drawing |
| `Assets/Resources/LastExit/Catalog.json` | Snapshot of the existing game's catalog, geography and beat maps |
| `Assets/Resources/LastExit/UI/Game.uss` | Native screen styling |
| `Assets/Resources/LastExit/Art` and `Audio` | Copied artwork, portrait atlases and original MP3 test songs |
| `Assets/LastExit/Editor/MigrationSetup.cs` | Main scene preparation, import settings and Windows build command |
| `Assets/LastExit/Tests` | EditMode rules tests and PlayMode integration tests |

Unity currently uses its own catalog snapshot; editing the JavaScript definitions does not automatically update Unity. Change the native catalog and C# rules for new Unity work. The UI is generated by the scene's **Last Exit** component at runtime; it is not a collection of authored UXML screens yet.

Native saves live at `%USERPROFILE%\AppData\LocalLow\Last Exit\Last Exit\tour.json`, with a `.bak` fallback. The game never copies private `.dat` files into Unity assets. Commit `Assets` (including `.meta` files), `Packages` and `ProjectSettings`; generated `Library`, `Logs`, `Temp`, `UserSettings` and builds are ignored.
