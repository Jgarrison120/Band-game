# Last Exit — Unity migration

The native Unity game lives in `Unity/LastExit`. Open that folder as a project in Unity Hub using **Unity 6000.7.1f1**, then open `Assets/Scenes/LastExit.unity` and press **Play**. You can also choose **Tools → Last Exit → Open Main Scene**.

From a PowerShell terminal at the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File .\Unity\unity.ps1 Open
```

## What is playable

- Native Unity UI Toolkit menu, tour setup, country route map, travel, stop screens, shops, band inventory and show selection.
- The [opening poster](OPENING_ART.md) fills the window. The van drives in once at launch and its sliding door reveals the menu. Click anywhere or press Space to skip. Turning off animation in **Settings** skips the intro on future launches.
- [Tour setup](SETUP_ART.md) uses a gig flyer that updates with the band name, an artist pass for your character, and illustrated choices for bandmates and vehicles. Route tickets match the colors on the map. Compare all three contracts before booking the tour.
- Normal setup follows **Band → Character → Bandmate → Country → Booking**. Starter mode skips character and bandmate creation. Booking opens the full-screen placemat with three itineraries. Hover or focus a ticket to trace its route, then select it to start the leg. U.S. itineraries have randomized departures and finish in **California, New York or Florida**. Canadian itineraries finish in **Vancouver, Toronto or Montreal**. Each itinerary keeps local branches between shows, shops and Detours.
- New tours have **10–12 stops** after departure and international legs have **13–15**. Route tickets show estimated mileage and fuel costs. The first and last drives are direct. In the middle, five to eight stops offer two choices. Both paths lead toward the finale. In areas with few towns, you can choose between two venues in the same town. Booking saves the three choices for each leg, including the first. Returning to the placemat preserves them.
- **Settings → Doodle density** selects Light, Medium or Packed, with space for up to 4, 9 or 16 blue pen sketches. Packed is the default for new preferences. Printed sepia landmarks stay in place. The U.S. and Canadian maps retain their own boundaries and place names.
- Follow the blue arrows from the circled teal vehicle pin. The band marks completed drives with red crayon. A red star means a show, a flaming dollar means a shop and an orange **DETOUR** sign means an encounter. A **FINALE** tag identifies the last show. The checkered flag marks the departure once you've driven away.
- The distressed mat unrolls once per leg, including its printed menu and booking tickets. Turn off motion in Settings to skip both the unroll and the vehicle pin movement.
- After route selection, the placemat fills the window with an enlarged country, spaced pinback buttons, and a compact **DDs Dinner** toolbar. The old left-side text and destination buttons are removed. Hover or keyboard-focus a connected next stop to see its venue, preferences and estimated travel cost, then click it to travel. Hover over a locked finale to see missing requirements. Clicking it ends the tour. The final booking desk still offers help before committing to the date. New itineraries keep the first and last drives direct. The middle has five to eight branching dates, with nearby stops or different venues in the same town. Existing tours keep their original stops. Marker spacing is schematic and does not change saved locations or fuel costs.
- The map header is printed directly on the paper: the DDs Dinner badge, touring-guide title, cash/fans/band tallies and Tour Desk links share transparent backgrounds and oxblood ink rules. Links retain hover/focus feedback and the whole design unrolls with the mat.
- **Settings** controls mute, volume, motion, display mode and **Exit game**. During a show or a shift, pause to access Settings. The background radio drops out during song previews and shows. Menus, buttons and dropdowns are silent. A short record scratch plays once when you drive to a show or Detour. Shops have individual entrance cues and a spoken greeting.
- [Shops](SHOP_ART.md) show all stock at once. The gas station has a service board, the music store pairs show gear with sheet music, and Walmart has department shelves. Check the price, available cash and trunk space before buying. Disabled buttons explain what prevents a purchase.
- [Detours](ROAD_ART.md) have three illustrated variations for each of eight roadside encounters and the hometown stop. A stop keeps its story when you reload.
- New routes visit **The Press** on stop 2 or 6. Buy singles, fives or tens. **Band & gear → Merch** lists stock and resale prices. Merch travels separately from gear.
- Choose **Work the table** on the review after a regular show or finale, before leaving the review. A merch Detour also offers a shift for one stamina per member, with sample stock if you arrive empty.
- The **60-second merch shift** starts with one fan by the register. Customers keep arriving while there's room and stock to sell. A stronger set draws a faster crowd. Help pauses the shift and all five individual patience timers. Selling out or packing up ends the shift early. At **0:00** arrivals stop and patience freezes. Finish any remaining orders at your own pace. Serving the last customer closes the table and saves completed sales and tips.
- Each venue draws from its preferred genres. Detours use the local music scene. Each of the five genres has five different fans. Watch the faces and patience bars. Customers get frustrated with half their patience left and furious with 10% left.
- Drag from the record crate, sticker jar, folded shirts or poster stack straight into any bag. Exact orders sell immediately. Click a bag to unpack it or accept a discounted swap when its value matches the ticket. Going over costs five seconds. When a customer leaves, their items return to stock and everyone else slides right with their bags. Click the **RESTOCK** tag on the empty crate, sticker jar, shirt display or poster board to refill just that item. The price strip shows how many are ready and how many are spare. **In bags** means a fan has the last stock. **Sold out** means none is left. The orange register at the right shows earnings including tips.
- Exact orders can earn tips after a strong set. Crowd approval and rounds won determine the odds. Winning over the Locals adds 15 percentage points on a successful set. A failed show gives the customer 16 seconds and a 30% discount on equal-value swaps. A strong set raises that to 34 seconds and reduces the discount to 5%. Escape pauses the shift. **End shift** banks completed sales. Reloading during a shift returns to its opening checkpoint.
- Start with the Van, four seats, six cargo slots, 30 MPG and ten each of records, stickers, shirts and posters. Earn the wagon by playing three shows, the hybrid by driving 1,000 miles, the crew cab by selling $150 of merch, the motorhome by gaining 100 fans and the bus by winning a finale. Each milestone is measured within a tour. Unlocks persist across tours in local preferences.
- Starting quantities scale with base cargo capacity. The hybrid starts with 5 of each and saves 20% on fuel. The wagon has 8 and grants 5 extra seconds per customer. The van has 10 and fits one more item on each pile. The crew cab has 15 and earns 10% more at the table. The school bus has 16 and prints one shirt, poster and sticker per completed drive. The motorhome has 20 and reduces base fatigue to one on long drives.
- **Band & gear → Garage** installs wheels, a spoiler, speakers, a carrier rack and four bumper stickers. Their effects stack for the tour. See the changes on your pass and during drives.
- **Band & gear → Instruments** lets you buy, swap, tune and repair gear. Each player arrives with an instrument. Tune increases critical chances and look raises starting crowd energy. Low condition risks a breakdown. A matching spare takes over automatically, otherwise the musician sits out. Repair kits cost $18 and direct repairs cost $25. Detours can teach another position, repair an instrument or supply a kit.
- Road and backstage recruits have a 16% chance of being legendary. They gain two talent, stamina and charisma points and boost door pay by 20% or fan gains by 25% when playing.
- The Windows player uses Direct3D 11 first, with Direct3D 12 as a fallback. This avoids distorted text seen during Direct3D 12 UI tests.
- Normal mode starts with character creation: choose a name, one of eight new portraits per genre, a genre and a band position, then select one of three offered bandmates. Starter mode starts with a shared-genre trio and extra show cards.
- The Band tab shows every current member together. Click a member for talent, current/maximum stamina, charisma, genre, learned styles, perks/drawbacks, hometown and personal items. Members bring their role's instrument; shared vehicle supplies stay on the Gear tab. Other members can be dismissed, while your main character stays for the tour.
- Full-band recruitment and the final booking desk use the same member cards to inspect and replace a musician. Recruiting an inspected replacement uses the existing seat; adding another seat still has its normal cost. Learned songs remain available after their musician leaves.
- US/Canada routes, vehicles, fuel costs, fatigue, cash loss condition, recruits, hometown departures, genre lessons, Detours and music-store song purchases.
- Portraits, multiple music styles per member, stacked perks/drawbacks, In Sync and Genre Bender bonuses, owned songs and venue preferences.
- **Win the Crowd** replaces the rhythm lanes for live gigs, warm-ups and practice. Pick a track at soundcheck. The music loops while you take five untimed turns. Later stops, clashing styles and songs the venue dislikes raise the demands.
- Click an audience or use **Q / W / E** to aim at the Pit, Locals or Press. Each asks for extra hype during the set. Match Noise, Groove or Heart for +5. Use all three in one turn for +6 to every section. The Verse gives one musician +6 hype per card. In the Chorus the three-sound combo grants +10 to every section. A group's approval caps at 100%, but every point you play counts toward its request.
- Click cards or use **1–5**. Spend the energy shown on each card. Use **R** to redraw before playing or save it for later. The On Beat sticker adds a second redraw. Free special cards work once per set. Learn Stage Dive at scene and demo Detours. Press **Space** to end a round or **Escape** to pause.
- Win a round by satisfying every request on its tickets. Missed requests cost the affected group hype. Crowd approval is the average of the three groups. Regular shows take 35% approval and two wins. The booking contract sets both finale goals. Win the show with groups at 70% or higher for their listed bonuses.
- Your performers contribute moves based on equipped instruments, learned styles and legendary abilities. Tune sets the chance of a critical card, look raises starting hype, and condition at or below 25 reduces card strength. Instrument wear and recovery happen after the show.
- [Travel and show recaps](AFTER_SHOW_ART.md) use the opening desert road and illustrated backstage scenes. Turning animation off in Settings shortens the drive and freezes the scenery and vehicle.
- After a set, read the review and check crowd response, rounds won, pay and fans. Regular shows can bring a recruit, a journalist, an injury or a bandmate who wants to leave. A checkpoint keeps the review and any pending choice. The door pay and the decision each apply once.
- Injured members sit out one show after a $35 clinic visit or two shows with rest. Check **Band & gear** or the pre-show lineup to see who is out. Only performers contribute cards, chemistry and show pay. Warm-ups count toward recovery. Practice and merch shifts do not.
- Settings include **Windowed**, **Borderless** and **Fullscreen** display modes. The selection is saved between launches; returning to Windowed restores the previous window size. Display changes apply in the standalone game; Editor Play mode stores the choice without changing the Game view.
- Finale booking requirements, warm-up shows and missing-equipment help, contract rewards, retirement and longer international legs.
- Separate native checkpoint saved before/after stop decisions. Shows and drives resume from the last stop rather than mid-song or mid-drive.

The browser game and the older WebView2 executable remain available. This is a first native migration, with a new Unity interface. Browser/WebView2 saves are not imported. Browser-specific visual effects and exact visual parity are not part of this version. Controller support and mobile layouts need a separate pass; desktop at **1280×720 or larger** is the initial target.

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
| `Assets/LastExit/Scripts/TourRules.cs` | Tour rules, Detours, economy, recruitment, shops and finale progression |
| `Assets/LastExit/Scripts/ShowOutcomes.cs` | Show reviews, backstage choices, injuries and recovery |
| `Assets/LastExit/Scripts/AfterShowScreen.cs` | Illustrated results screen and choices |
| `Assets/LastExit/Scripts/Equipment.cs` and `Workshop.cs` | Vehicle unlocks, add-ons, instrument wear and service |
| `Assets/LastExit/Scripts/RoadAudio.cs` | Background radio, shop entrances, sound effects and volume |
| `Assets/LastExit/Scripts/Highway.cs` and `VehicleView.cs` | Layered road scene, vehicle suspension and rotating wheels |
| `Assets/LastExit/Scripts/Merch.cs` | Prices, customer orders, substitutions and shift earnings |
| `Assets/LastExit/Scripts/CrowdSession.cs` | Five rounds, requests, band decks, combos and crowd rewards |
| `Assets/LastExit/Scripts/CrowdScreen.cs` | Live card table, animated audience and controls |
| `Assets/LastExit/Scripts/LastExitGame.cs` | Screen flow, runtime UI, audio and input |
| `Assets/LastExit/Scripts/TourSetup.cs` | New tour navigation, lineup choices, vehicles and contracts |
| `Assets/Resources/LastExit/UI/TourSetup.uss` | Tour selection screens and compact layouts |
| `Assets/LastExit/Scripts/RouteMap.cs` | Native country and route drawing |
| `Assets/LastExit/Scripts/MapScreens.cs` | Initial and international three-route selection |
| `Assets/LastExit/Scripts/TourPlanner.cs` | Random departures, allowed finales, 10–15-stop routes and distance estimates |
| `Assets/LastExit/Scripts/MapDoodles.cs` | Printed landmark sketches |
| `Assets/Resources/LastExit/MapAtlas.json` | Offline state/province polygons and city coordinates |
| `Assets/Resources/LastExit/Catalog.json` | Snapshot of the existing game's catalog, geography and beat maps |
| `Assets/Resources/LastExit/UI/Game.uss` | Native screen styling |
| `Assets/Resources/LastExit/Art` and `Audio` | Copied artwork, portrait atlases and original MP3 test songs |
| `Assets/LastExit/Editor/MigrationSetup.cs` | Main scene preparation, import settings and Windows build command |
| `Assets/LastExit/Tests` | EditMode rules tests and PlayMode integration tests |

Unity currently uses its own catalog snapshot; editing the JavaScript definitions does not automatically update Unity. Change the native catalog and C# rules for new Unity work. The UI is generated by the scene's **Last Exit** component at runtime; it is not a collection of authored UXML screens yet.

Native saves live at `%USERPROFILE%\AppData\LocalLow\Last Exit\Last Exit\tour.json`, with a `.bak` fallback. The game never copies private `.dat` files into Unity assets. Commit `Assets` (including `.meta` files), `Packages` and `ProjectSettings`; generated `Library`, `Logs`, `Temp`, `UserSettings` and builds are ignored.

See [MAP_ART.md](MAP_ART.md) for the placemat asset, final generation prompt, geography sources and atlas import command.
