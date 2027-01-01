using System.Collections;
using System.IO;
using System.Linq;
using LastExit;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

public sealed class ScreenTests
{
    private string[] rideKeys;
    private int[] originalUnlocks;
    [SetUp] public void SetupGarage()
    {
        rideKeys = Catalog.Load().vehicles.Select(v => "LastExit.Ride." + v.id).Concat(new[] { RouteMap.DetailKey }).ToArray();
        originalUnlocks = rideKeys.Select(k => PlayerPrefs.GetInt(k, -1)).ToArray();
        foreach (string key in rideKeys) PlayerPrefs.DeleteKey(key);
    }
    [TearDown] public void RestoreGarage()
    {
        for (int i = 0; i < rideKeys.Length; i++)
            if (originalUnlocks[i] < 0) PlayerPrefs.DeleteKey(rideKeys[i]);
            else PlayerPrefs.SetInt(rideKeys[i], originalUnlocks[i]);
        PlayerPrefs.Save();
    }

    private static void SkipOpening(VisualElement root)
    {
        if (root.Q<Button>("skip-intro") != null) PressNamed(root, "skip-intro");
    }

    private static void PressNamed(VisualElement root, string name)
    {
        var button = root.Q<Button>(name);
        Assert.That(button, Is.Not.Null, name); Assert.That(button.enabledInHierarchy, Is.True, name);
        using (var e = NavigationSubmitEvent.GetPooled()) { e.target = button; button.SendEvent(e); }
    }

    [UnityTest] public IEnumerator CustomNormalFounderRosterCardsAndFullRecruitmentWorkWithoutScrolling()
    {
        bool hadMotion = PlayerPrefs.HasKey("LastExit.Motion"); int originalMotion = PlayerPrefs.GetInt("LastExit.Motion");
        PlayerPrefs.SetInt("LastExit.Motion", 1);
        string[] paths = { Checkpoint.PathName, Checkpoint.PathName + ".bak", Checkpoint.PathName + ".tmp" };
        var originals = paths.Select(p => File.Exists(p) ? File.ReadAllBytes(p) : null).ToArray();
        SceneManager.LoadScene("LastExit"); yield return null; yield return null;
        var game = Object.FindAnyObjectByType<LastExitGame>(); var document = game.GetComponent<UIDocument>();
        var root = document.rootVisualElement; var target = new RenderTexture(1280, 720, 0); target.Create();
        document.panelSettings.targetTexture = target; document.panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
        try
        {
            var skip = root.Q<Button>("skip-intro");
            Assert.That(skip, Is.Not.Null);
            using (var space = KeyDownEvent.GetPooled(' ', KeyCode.Space, EventModifiers.None))
            { space.target = skip; skip.SendEvent(space); }
            Assert.That(game.ScreenName, Is.EqualTo("menu"));
            Assert.That(root.Q("skip-intro"), Is.Null);
            Press(root, "NEW TOUR");
            yield return null; yield return null; Fits(root); Capture(target, "last-exit-setup-band");
            root.Q<TextField>("band-name").value = "Satellite Kids";
            Assert.That(root.Q<Label>(className: "flyer-headline").text, Is.EqualTo("SATELLITE KIDS"));
            Assert.That(root.Query<Button>().ToList().First(b => b.text == "Booking").enabledInHierarchy, Is.False);
            Press(root, "Next"); yield return null; yield return null;
            Assert.That(root.Query(className: "portrait-choice").ToList().Count, Is.EqualTo(8));
            foreach (var genre in game.Data.genres)
            {
                root.Q<DropdownField>("player-genre").value = genre.name;
                yield return null; yield return null;
                var portraits = root.Query<Image>(className: "portrait").ToList();
                Assert.That(portraits.Where(img => img.image.name == "crew-" + genre.id)
                    .Select(img => img.uv).Distinct().Count(), Is.EqualTo(8));
                Capture(target, "last-exit-portraits-" + genre.id);
            }
            root.Q<TextField>("player-name").value = "Riley";
            PressNamed(root, "portrait-5"); root.Q<DropdownField>("player-genre").value = "Folk";
            root.Q<DropdownField>("player-role").value = "Bass";
            yield return null; yield return null; Fits(root); Capture(target, "last-exit-character-creator");
            Press(root, "Next"); yield return null; yield return null; Fits(root);
            Assert.That(root.Query(className: "founder-card").ToList().Count, Is.EqualTo(3));
            Assert.That(root.Query<Button>().ToList().First(b => b.text == "Next").enabledInHierarchy, Is.False);
            var offered = root.Query(className: "founder-card").ToList().Select(c => c.Q<Label>(className: "card-title").text).ToArray();
            Press(root, "Previous"); Press(root, "Next");
            Assert.That(root.Query(className: "founder-card").ToList().Select(c => c.Q<Label>(className: "card-title").text), Is.EqualTo(offered));
            PressNamed(root, "choose-bandmate-1"); yield return null; yield return null; Capture(target, "last-exit-bandmate-choice");
            Garage.Record(new Tour { shows = 3 });
            Press(root, "Next"); PressNamed(root, "vehicle-wagon");
            yield return null; yield return null; Fits(root); Capture(target, "last-exit-setup-country");
            Press(root, "Next"); yield return null; yield return null;
            Assert.That(root.Q(className: "booking-steps").Query<Button>().ToList().Select(b => b.text),
                Is.EqualTo(new[] { "Band", "Character", "Bandmate", "Country", "Booking" }));
            Assert.That(root.Q<PlacematFrame>(), Is.Null);
            PressNamed(root, "contract-theater");
            yield return null; yield return null; Fits(root); Capture(target, "last-exit-setup-booking");
            Press(root, "Book the tour");
            if (root.Q(className: "modal") != null) Press(root, "Replace and start");
            yield return null; yield return null;
            Assert.That(game.Run.phase, Is.EqualTo("route"));
            Assert.That(root.Query(className: "route-choice").ToList().Count, Is.EqualTo(3));
            Assert.That(root.Q<PlacematFrame>().IsUnrolling);
            Assert.That(root.Q<PlacematFrame>().worldBound.size, Is.EqualTo(root.worldBound.size));
            yield return new WaitForSecondsRealtime(.64f);
            Assert.That(root.Q(className: "paper-roll"), Is.Not.Null);
            Capture(target, "last-exit-unrolling");
            yield return new WaitForSecondsRealtime(1.15f);
            Assert.That(root.Q<PlacematFrame>().IsUnrolling, Is.False);
            Assert.That(root.Q(className: "paper-roll"), Is.Null);
            Fits(root); Capture(target, "last-exit-route-picker");
            var pending = Checkpoint.Load(game.Data);
            Assert.That(pending.routeOptions.Select(r => r.id), Is.EqualTo(game.Run.routeOptions.Select(r => r.id)));
            Press(root, "Main menu"); Press(root, "CONTINUE"); yield return null; yield return null;
            Assert.That(root.Q<PlacematFrame>().IsUnrolling, Is.False);
            root.Q<Button>("route-choice-1").Focus(); yield return null; yield return null;
            Capture(target, "last-exit-route-selected");
            PressNamed(root, "route-choice-1"); yield return null; yield return null;
            Assert.That(game.Run.phase, Is.EqualTo("map"));
            Assert.That(game.Run.routeName, Is.EqualTo(pending.routeOptions[1].name));
            Assert.That(game.Run.name, Is.EqualTo("Satellite Kids"));
            Assert.That(game.Run.vehicle, Is.EqualTo("wagon")); Assert.That(game.Run.contract, Is.EqualTo("theater"));
            Assert.That(game.Run.nodes.Last().abbr, Is.EqualTo("NY")); Assert.That(game.Run.mapOpened, Is.True);
            var player = game.Run.crew[0];
            Assert.That(player.name, Is.EqualTo("Riley")); Assert.That(player.portrait, Is.EqualTo(5));
            Assert.That(player.genre, Is.EqualTo("folk")); Assert.That(player.role, Is.EqualTo("Bass"));
            Assert.That(player.isPlayer); Assert.That(player.items, Does.Contain("Bass guitar"));
            Assert.That(game.Run.crew[1].name, Is.EqualTo(offered[1]));
            Press(root, "Band & gear"); yield return null; yield return null;
            Assert.That(root.Query(className: "roster-card").ToList().Count, Is.EqualTo(2));
            PressNamed(root, "band-member-0"); yield return null; yield return null; Fits(root);
            Assert.That(root.Q(className: "member-profile"), Is.Not.Null);
            Assert.That(root.Query<Button>().ToList().Any(b => b.text == "Part ways"), Is.False);
            Press(root, "Close"); PressNamed(root, "band-member-1"); Press(root, "Part ways"); Press(root, "Keep in band"); Press(root, "Close");
            foreach (var source in game.Data.members)
                if (game.Run.crew.Count < 6 && game.Run.crew.All(m => m.name != source.name)) game.Run.crew.Add(game.Rules.Member(source.id, "rock"));
            game.Run.capacity = 6; game.RenderTour(); Press(root, "Band & gear");
            yield return null; yield return null; Fits(root); Capture(target, "last-exit-full-roster");
            Assert.That(root.Query(className: "roster-card").ToList().Count, Is.EqualTo(6));
            var departing = game.Run.crew[1];
            var stop = game.Run.nodes.First(n => n.type == "event" && n.links.Count > 0);
            game.Run.pos = stop.id; game.Run.phase = "stop"; stop.encounter = "hitch";
            stop.recruit = game.Data.members.First(m => m.name == departing.name).id;
            game.RenderTour(); yield return null; yield return null; Fits(root); Capture(target, "last-exit-full-recruitment");
            Assert.That(root.Query(className: "roster-card").ToList().Count, Is.EqualTo(6));
            var guest = game.Rules.Candidate(game.Run); int cash = game.Run.cash;
            Press(root, "View candidate"); yield return null; yield return null; Fits(root); Press(root, "Close");
            PressNamed(root, "band-member-1"); yield return null; yield return null; Fits(root); Capture(target, "last-exit-member-card");
            Press(root, "Styles & perks"); yield return null; yield return null; Fits(root); Press(root, "Items");
            Press(root, "Part ways & recruit " + guest.name); yield return null; yield return null;
            Assert.That(game.Run.crew.Count, Is.EqualTo(6)); Assert.That(game.Run.crew, Does.Contain(guest));
            Assert.That(game.Run.crew.Contains(departing), Is.False); Assert.That(game.Run.cash, Is.EqualTo(cash));
            var saved = Checkpoint.Load(game.Data);
            Assert.That(saved.crew.Count, Is.EqualTo(6)); Assert.That(saved.crew.First(m => m.isPlayer).name, Is.EqualTo("Riley"));
            Assert.That(saved.crew[0].items, Does.Contain("Bass guitar"));
            game.Run.crew = new System.Collections.Generic.List<Musician> { player };
            game.Run.crew.AddRange(game.Data.members.Where(m => m.role != "Drums").Take(5).Select(m => game.Rules.Member(m.id, "rock")));
            game.Run.contract = game.Data.contracts.First(c => c.drummer).id;
            game.Run.pos = game.Run.nodes.First(n => n.depth == game.Run.nodes.Last().depth - 1).id; game.Run.phase = "map";
            game.RenderTour(); Press(root, "Final booking desk"); Press(root, "Inspect band & choose drummer replacement");
            yield return null; yield return null; Fits(root); Capture(target, "last-exit-booking-roster");
            Assert.That(root.Query(className: "roster-card").ToList().Count, Is.EqualTo(6));
            PressNamed(root, "band-member-1"); yield return null; yield return null; Fits(root);
            Press(root, "Part ways & hire drummer · $65");
            Assert.That(game.Run.crew.Count, Is.EqualTo(6)); Assert.That(game.Run.crew.Any(m => m.role == "Drums"));
            Assert.That(game.Run.crew[0], Is.SameAs(player)); Assert.That(game.Run.cash, Is.EqualTo(cash - 65));
            Press(root, "Close"); Press(root, "Band & gear"); PressNamed(root, "band-member-2");
            Press(root, "Part ways"); Press(root, "Confirm parting"); yield return null; yield return null; Fits(root);
            Assert.That(game.Run.crew.Count, Is.EqualTo(5)); Assert.That(Checkpoint.Load(game.Data).crew.Count, Is.EqualTo(5));
            game.Run.phase = "encore"; Assert.That(game.Rules.International(game.Run, "club"));
            game.RenderTour(); yield return null; yield return null;
            Assert.That(game.Run.country, Is.EqualTo("CA"));
            Assert.That(root.Query(className: "paper-state").ToList().Count, Is.EqualTo(13));
            yield return new WaitForSecondsRealtime(1.8f); Fits(root); Capture(target, "last-exit-canada-routes");
            var internationalOffers = game.Run.routeOptions.Select(r => r.id).ToArray();
            game.Menu(); game.RenderTour(); yield return null; yield return null;
            Assert.That(root.Query<PlacematFrame>().ToList().Single().IsUnrolling, Is.False);
            Assert.That(game.Run.routeOptions.Select(r => r.id), Is.EqualTo(internationalOffers));
            Assert.That(Checkpoint.Load(game.Data).routeOptions.Select(r => r.id), Is.EqualTo(internationalOffers));
            PressNamed(root, "route-choice-1"); yield return null; yield return null; Fits(root);
            Assert.That(game.Run.nodes.Last().city, Is.EqualTo("Toronto"));
            Assert.That(game.Run.nodes.Last().depth, Is.InRange(13, 15));
            Assert.That(root.Query<PlacematFrame>().ToList().Single().IsUnrolling, Is.False);
            Capture(target, "last-exit-canada-map");
            var mapRun = game.Run;
            int totalStops = mapRun.nodes.Count;
            for (int i = 0; i < 7; i++)
            {
                mapRun.pos = mapRun.nodes[mapRun.pos].links.Last();
                mapRun.path.Add(mapRun.pos);
            }
            mapRun.vehicle = "bus";
            game.RenderTour(); yield return null; yield return null;
            Assert.That(root.Q("vehicle-pin").Q<Image>().uv, Is.EqualTo(RouteMap.Pin("bus").uv));
            Assert.That(root.Query<Button>(className: "map-stop").ToList().Count, Is.EqualTo(totalStops));
            Assert.That(Vector2.Distance(root.Q("vehicle-pin").worldBound.center,
                root.Q("tour-stop-" + mapRun.pos).worldBound.center), Is.LessThan(2));
            Capture(target, "last-exit-red-trail");
            var vehicle = root.Q("vehicle-pin");
            var origin = vehicle.worldBound.center;
            var destination = mapRun.nodes[mapRun.nodes[mapRun.pos].links.First()];
            var arrival = root.Q("tour-stop-" + destination.id).worldBound.center;
            yield return root.Q<RouteMap>().MovePin(destination);
            yield return null; yield return null;
            Assert.That(Vector2.Distance(vehicle.worldBound.center, arrival), Is.LessThan(2));
            Assert.That(Vector2.Distance(origin, arrival), Is.GreaterThan(48));
            Assert.That(mapRun.path.Count, Is.EqualTo(8));
        }
        finally
        {
            game.Menu(); document.panelSettings.targetTexture = null; target.Release(); Object.Destroy(target);
            if (hadMotion) PlayerPrefs.SetInt("LastExit.Motion", originalMotion); else PlayerPrefs.DeleteKey("LastExit.Motion");
            PlayerPrefs.Save();
            for (int i = 0; i < paths.Length; i++)
                if (originals[i] == null) { if (File.Exists(paths[i])) File.Delete(paths[i]); }
                else File.WriteAllBytes(paths[i], originals[i]);
        }
    }

    [UnityTest] public IEnumerator CompactSetupKeepsChoicesInViewAndRechecksRoutesWhenCountryChanges()
    {
        SceneManager.LoadScene("LastExit"); yield return null; yield return null;
        var document = Object.FindAnyObjectByType<LastExitGame>().GetComponent<UIDocument>();
        var root = document.rootVisualElement;
        var target = new RenderTexture(1024, 576, 0); target.Create();
        document.panelSettings.targetTexture = target;
        document.panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
        try
        {
            SkipOpening(root); Press(root, "NEW TOUR"); PressNamed(root, "mode-starter");
            root.Q<TextField>("band-name").value = "The Last Bus Out of Albuquerque";
            yield return null; yield return null; Fits(root); Capture(target, "last-exit-small-starter");
            PressNamed(root, "mode-normal"); Press(root, "Next");
            yield return null; yield return null; Fits(root); Capture(target, "last-exit-small-artist");
            Press(root, "Next"); PressNamed(root, "choose-bandmate-0");
            yield return null; yield return null; Fits(root);
            Press(root, "Next"); Assert.That(root.Q<Button>("vehicle-bus").enabledInHierarchy, Is.False); PressNamed(root, "vehicle-van");
            yield return null; yield return null; Fits(root); Capture(target, "last-exit-small-country");
            Press(root, "Next"); PressNamed(root, "contract-club"); Press(root, "Country");
            PressNamed(root, "country-CA");
            Assert.That(root.Query<Button>().ToList().First(b => b.text == "Booking").enabledInHierarchy, Is.False);
            Assert.That(root.Q<Button>("vehicle-van").ClassListContains("selected"));
            Press(root, "Next"); PressNamed(root, "contract-festival");
            yield return null; yield return null; Fits(root); Capture(target, "last-exit-small-booking");
            Assert.That(root.Q<Label>(className: "booking-summary").text, Does.Contain("Canada"));
        }
        finally
        {
            document.panelSettings.targetTexture = null; target.Release(); Object.Destroy(target);
        }
    }

    [UnityTest] public IEnumerator WindowModeChoicesPersistAcrossSceneReloadsAndSettingsStayWithinTheScreen()
    {
        const string key = "LastExit.WindowMode";
        const string motionKey = "LastExit.Motion";
        bool hadMotion = PlayerPrefs.HasKey(motionKey); int originalMotion = PlayerPrefs.GetInt(motionKey);
        bool hadMode = PlayerPrefs.HasKey(key); int original = PlayerPrefs.GetInt(key);
        var editorMode = Screen.fullScreenMode; int editorWidth = Screen.width, editorHeight = Screen.height;
        try
        {
            PlayerPrefs.DeleteKey(key);
            SceneManager.LoadScene("LastExit"); yield return null; yield return null;
            var root = Object.FindAnyObjectByType<LastExitGame>().GetComponent<UIDocument>().rootVisualElement;
            SkipOpening(root); Press(root, "SETTINGS"); yield return null; yield return null;
            root.Query<Toggle>().ToList().First(t => t.label.StartsWith("Animate")).value = false;
            var choice = root.Q<DropdownField>("window-mode");
            Assert.That(choice.choices, Is.EqualTo(new[] { "Windowed", "Borderless", "Fullscreen" }));
            Assert.That(choice.value, Is.EqualTo("Windowed")); Fits(root);
            choice.value = "Fullscreen";
            Assert.That(DisplaySettings.SavedMode, Is.EqualTo(FullScreenMode.ExclusiveFullScreen));
            choice.value = "Windowed";
            Assert.That(DisplaySettings.SavedMode, Is.EqualTo(FullScreenMode.Windowed));
            choice.value = "Borderless";
            Press(root, "Close");
            SceneManager.LoadScene("LastExit"); yield return null; yield return null;
            root = Object.FindAnyObjectByType<LastExitGame>().GetComponent<UIDocument>().rootVisualElement;
            Assert.That(root.Q("skip-intro"), Is.Null);
            Press(root, "SETTINGS"); yield return null; yield return null;
            Assert.That(root.Q<DropdownField>("window-mode").value, Is.EqualTo("Borderless")); Fits(root);
#if UNITY_EDITOR
            Assert.That(Screen.fullScreenMode, Is.EqualTo(editorMode));
            Assert.That(Screen.width, Is.EqualTo(editorWidth)); Assert.That(Screen.height, Is.EqualTo(editorHeight));
#endif
        }
        finally
        {
            if (hadMode) PlayerPrefs.SetInt(key, original); else PlayerPrefs.DeleteKey(key);
            if (hadMotion) PlayerPrefs.SetInt(motionKey, originalMotion); else PlayerPrefs.DeleteKey(motionKey);
            PlayerPrefs.Save();
        }
    }

    private static void Press(VisualElement root, string text)
    {
        var button = root.Query<Button>().ToList().First(b => b.text == text && b.enabledInHierarchy && Visible(b));
        using (var e = NavigationSubmitEvent.GetPooled()) { e.target = button; button.SendEvent(e); }
    }
    private static void Fits(VisualElement root)
    {
        foreach (var button in root.Query<Button>().ToList())
        {
            if (!Visible(button)) continue;
            Assert.That(button.worldBound.xMin, Is.GreaterThanOrEqualTo(root.worldBound.xMin - 1), button.text);
            Assert.That(button.worldBound.xMax, Is.LessThanOrEqualTo(root.worldBound.xMax + 1), button.text);
            Assert.That(button.worldBound.yMin, Is.GreaterThanOrEqualTo(root.worldBound.yMin - 1), button.text);
            Assert.That(button.worldBound.yMax, Is.LessThanOrEqualTo(root.worldBound.yMax + 1), button.text);
        }
    }
    private static bool Visible(VisualElement element)
    {
        for (var p = element; p != null; p = p.parent) if (p.resolvedStyle.display == DisplayStyle.None) return false;
        return true;
    }
    private static void Capture(RenderTexture target, string name)
    {
        var previous = RenderTexture.active; RenderTexture.active = target;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
        image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); image.Apply();
        File.WriteAllBytes(Path.Combine(Application.dataPath, "../Library/" + name + ".png"), image.EncodeToPNG());
        Object.Destroy(image); RenderTexture.active = previous;
    }
    [UnityTest] public IEnumerator OpeningDrivesInAndRevealsUsableOptionsOnce()
    {
        const string key = "LastExit.Motion";
        bool hadMotion = PlayerPrefs.HasKey(key); int original = PlayerPrefs.GetInt(key);
        PlayerPrefs.SetInt(key, 1);
        var target = new RenderTexture(1280, 720, 0); target.Create();
        UIDocument document = null;
        try
        {
            SceneManager.LoadScene("LastExit"); yield return null;
            var game = Object.FindAnyObjectByType<LastExitGame>();
            document = game.GetComponent<UIDocument>();
            document.panelSettings.targetTexture = target;
            document.panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
            yield return null; yield return null;
            var root = document.rootVisualElement;
            var actions = root.Q("opening-actions");
            var door = root.Q("sliding-door");
            Assert.That(actions.enabledInHierarchy, Is.False);
            Assert.That(door.worldBound.center.x, Is.GreaterThan(root.worldBound.center.x));
            Assert.That(door.worldBound.Contains(actions.worldBound.center));
            yield return new WaitForSecondsRealtime(.52f);
            Capture(target, "last-exit-drive-in");
            yield return new WaitForSecondsRealtime(.93f);
            Capture(target, "last-exit-van-arrived");
            Assert.That(door.worldBound.center.x, Is.EqualTo(root.worldBound.center.x).Within(42));
            yield return new WaitForSecondsRealtime(.58f);
            Capture(target, "last-exit-door-slide");
            yield return new WaitForSecondsRealtime(.52f);
            Assert.That(root.Q("skip-intro"), Is.Null);
            Assert.That(actions.enabledInHierarchy);
            Assert.That(door.worldBound.xMin, Is.GreaterThanOrEqualTo(actions.worldBound.xMax));
            Assert.That(actions.Query<Button>().ToList().Count, Is.EqualTo(6));
            foreach (var button in actions.Query<Button>().ToList())
                Assert.That(actions.worldBound.Contains(button.worldBound.center), button.text);
            Fits(root); Capture(target, "last-exit-menu");
            Press(root, "HOW TO PLAY"); Press(root, "Close");
            Press(root, "NEW TOUR"); yield return null; yield return null;
            Assert.That(game.ScreenName, Is.EqualTo("setup"));
            Press(root, "Main menu"); yield return null; yield return null;
            Assert.That(root.Q("skip-intro"), Is.Null);
            Press(root, "PRACTICE"); Press(root, "Close");
        }
        finally
        {
            if (document != null) document.panelSettings.targetTexture = null;
            target.Release(); Object.Destroy(target);
            if (hadMotion) PlayerPrefs.SetInt(key, original); else PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }

    [UnityTest] public IEnumerator MainMenuAndPracticeUseNativeUiWithoutChangingTourCheckpoint()
    {
        SceneManager.LoadScene("LastExit"); yield return null; yield return null;
        var game = Object.FindAnyObjectByType<LastExitGame>(); Assert.That(game, Is.Not.Null);
        Assert.That(game.ScreenName, Is.EqualTo("menu"));
        var root = game.GetComponent<UIDocument>().rootVisualElement;
        Assert.That(root.Q(className: "hero"), Is.Not.Null);
        string original = System.IO.File.Exists(Checkpoint.PathName) ? System.IO.File.ReadAllText(Checkpoint.PathName) : null;
        game.StartShow(true, game.Data.tracks[0]); yield return null; yield return null;
        Assert.That(game.Session, Is.Not.Null); Assert.That(game.Session.Practice);
        Assert.That(root.Query(className: "move-card").ToList().Count, Is.EqualTo(5));
        Assert.That(root.Query(className: "live-ticket").ToList().Count, Is.EqualTo(3));
        Assert.That(root.Q(className: "stage").worldBound.yMax, Is.LessThanOrEqualTo(root.worldBound.yMax));
        yield return new WaitForSecondsRealtime(.2f);
        Assert.That(game.SongTime, Is.GreaterThan(0));
        PressNamed(root, "group-1"); PressNamed(root, "special-ballad");
        Assert.That(game.Session.Groups[1].gained, Is.EqualTo(14));
        for (int i = 0; i < 5; i++) PressNamed(root, "end-round");
        Assert.That(game.Session, Is.Null);
        Press(root, "Close"); game.Menu();
        Assert.That(System.IO.File.Exists(Checkpoint.PathName) ? System.IO.File.ReadAllText(Checkpoint.PathName) : null, Is.EqualTo(original));
    }

    private static void Drag(VisualElement source, VisualElement destination)
    {
        var point = destination.worldBound.center;
        using (var e = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, button = 0, mousePosition = source.worldBound.center }))
        { e.target = source; source.SendEvent(e); }
        using (var e = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseDrag, button = 0, mousePosition = point }))
        { e.target = source; source.SendEvent(e); }
        using (var e = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, button = 0, mousePosition = point }))
        { e.target = source; source.SendEvent(e); }
    }

    [UnityTest] public IEnumerator RoadStoriesAndMerchDragWorkFromEventsAndShows()
    {
        string[] paths = { Checkpoint.PathName, Checkpoint.PathName + ".bak", Checkpoint.PathName + ".tmp" };
        var originals = paths.Select(p => File.Exists(p) ? File.ReadAllBytes(p) : null).ToArray();
        var tour = new TourRules(Catalog.Load(), 11).NewTour("High Beam", "US", "van", "starter", "emo", "club");
        tour.pos = tour.nodes.First(n => n.type == "event").id;
        tour.phase = "stop";
        var target = new RenderTexture(1280, 720, 0); target.Create();
        UIDocument document = null;
        try
        {
            Checkpoint.Save(tour);
            SceneManager.LoadScene("LastExit"); yield return null; yield return null;
            var game = Object.FindAnyObjectByType<LastExitGame>();
            document = game.GetComponent<UIDocument>();
            document.panelSettings.targetTexture = target;
            document.panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
            var root = document.rootVisualElement;
            SkipOpening(root);
            var run = game.Run;
            var stop = game.Rules.Current(run);
            foreach (var kind in new[] { "flat", "hitch", "seat", "lost", "session", "scene", "demo", "merch" })
            {
                stop.encounter = kind;
                for (int i = 0; i < 3; i++)
                {
                    stop.story = i;
                    game.RenderTour(); yield return null; yield return null; Fits(root);
                    Assert.That(root.Q<Image>(className: "road-picture").image.name, Is.EqualTo("road-stories-" + i));
                    Assert.That(root.Q<Label>(className: "road-copy").text, Is.Not.Empty);
                    if (kind == "merch" || (kind == "scene" && i == 1)) Capture(target, "last-exit-story-" + kind + i);
                }
            }
            PressNamed(root, "event-sell"); yield return new WaitForSecondsRealtime(.8f);
            Fits(root); Capture(target, "last-exit-merch-start");
            var firstFace = root.Q<Image>("customer-0");
            Assert.That(root.Query<Image>(className: "customer").ToList().Count, Is.EqualTo(1));
            var register = root.Q<Label>(className: "register-amount");
            Assert.That(register.text, Is.EqualTo("$0.00"));
            Assert.That(firstFace.worldBound.center.x, Is.GreaterThan(root.worldBound.width * .65f));
            Assert.That(root.Q("bag-0").worldBound.xMax, Is.LessThan(register.worldBound.xMin));
            yield return new WaitForSecondsRealtime(3);
            Assert.That(root.Q<Image>("customer-0"), Is.SameAs(firstFace));
            Assert.That(root.Q("customer-1"), Is.Not.Null);
            Capture(target, "last-exit-merch-arriving");
            // Leave the reserves intact and simulate four empty displays before the next arrival.
            var shift = game.CurrentShift;
            var full = (int[])shift.Table.Clone();
            System.Array.Clear(shift.Table, 0, shift.Table.Length);
            yield return new WaitForSecondsRealtime(10.5f);
            Fits(root);
            Capture(target, "last-exit-restock-all");
            for (int i = 0; i < 4; i++)
            {
                var pile = root.Q("pile-" + i);
                var tag = pile.Q<Image>(className: "restock-art");
                Assert.That(tag.uv.yMin, Is.Zero);
                Assert.That(tag.worldBound.height, Is.GreaterThan(100));
                Assert.That(Visible(tag), Is.True);
                Assert.That(pile.Q<Image>(className: "pile-image").resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden));
                Assert.That(pile.Q<Button>().tooltip, Does.Contain("Restock"));
                Assert.That(shift.Table[i], Is.Zero);
                PressNamed(root, "restock-" + i);
                Assert.That(shift.Table[i], Is.EqualTo(full[i]));
                yield return null; yield return null;
                Assert.That(Visible(tag), Is.False);
                Assert.That(pile.Q<Image>(className: "pile-image").resolvedStyle.visibility, Is.EqualTo(Visibility.Visible));
            }
            Assert.That(shift.Stock, Is.EqualTo(run.merch));
            Assert.That(shift.Revenue, Is.Zero);
            Assert.That(root.Query<Button>(className: "fan-bag").ToList().Count, Is.EqualTo(5));
            Assert.That(root.Q("box-0"), Is.Null);
            Assert.That(root.Query<Image>(className: "pile-image").ToList().All(a => a.image.name == "merch-displays"));
            yield return null; yield return null;
            Capture(target, "last-exit-merch-counter");
            var faces = root.Query<Image>(className: "customer").ToList();
            Assert.That(faces.Count, Is.EqualTo(5));
            var art = faces.Select(face => (face.image, face.uv.x)).ToArray();
            var bounds = faces.Select(face => face.worldBound).ToArray();
            Assert.That(art.Distinct().Count(), Is.EqualTo(5));
            Assert.That(bounds.All(b => b.height > 245 && b.width > 100));
            for (int i = 1; i < faces.Count; i++) Assert.That(bounds[i].xMax, Is.LessThanOrEqualTo(bounds[i-1].xMin));
            void SameFaces()
            {
                Assert.That(root.Query<Image>(className: "customer").ToList(), Is.EqualTo(faces));
                Assert.That(faces.Select(face => (face.image, face.uv.x)), Is.EqualTo(art));
                Assert.That(faces.Select(face => face.worldBound), Is.EqualTo(bounds));
            }
            float[] patience = shift.Line.Select(f => f.seconds).ToArray();
            float[] stages = { .08f, .4f, .9f, .45f, .9f };
            for (int i = 0; i < 5; i++) shift.Line[i].seconds = stages[i] * shift.Limit;
            yield return null; yield return null;
            SameFaces();
            Assert.That(faces[0].uv.y, Is.LessThan(faces[1].uv.y));
            Assert.That(faces[1].uv.y, Is.LessThan(faces[2].uv.y));
            Capture(target, "last-exit-fan-moods");
            for (int i = 0; i < 5; i++) shift.Line[i].seconds = patience[i];
            yield return null; yield return null;
            var bag = root.Q("bag-0");
            int Wanted(int n) => System.Array.FindIndex(Merch.Goods,
                g => root.Q("fan-" + n).Q<Label>(className: "ticket").text.StartsWith(g.name));
            int wanted = Wanted(0);
            var nextBag = root.Q("bag-1");
            int second = Wanted(1);
            Drag(root.Q("pile-" + second), nextBag); yield return null; yield return null;
            SameFaces();
            Assert.That(root.Q("fan-1").ClassListContains("partial"));
            Assert.That(root.Q("fan-0").ClassListContains("partial"), Is.False);
            PressNamed(root, "bag-1"); yield return null;
            Assert.That(root.Q("fan-1").ClassListContains("partial"), Is.False);
            Drag(root.Q("pile-" + second), nextBag); yield return null; yield return null;
            Capture(target, "last-exit-merch-packed");
            Drag(root.Q("pile-" + wanted), bag); yield return null; yield return null;
            Assert.That(root.Q("bag-1"), Is.SameAs(nextBag));
            Assert.That(root.Q("fan-1").ClassListContains("partial"));
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(root.Q("fan-0"), Is.Null);
            Assert.That(root.Q("fan-3").enabledInHierarchy);
            for (int j = 1; j < faces.Count; j++)
            {
                Assert.That(root.Q<Image>("customer-" + j), Is.SameAs(faces[j]));
                Assert.That((faces[j].image, faces[j].uv.x), Is.EqualTo(art[j]));
                Assert.That(faces[j].worldBound.center.x, Is.EqualTo(bounds[j-1].center.x).Within(1));
            }
            Assert.That(register.text, Is.EqualTo("$" + Merch.Goods[wanted].value + ".00"));
            Capture(target, "last-exit-merch-served");
            Assert.That(Checkpoint.Load(game.Data).cash, Is.EqualTo(tour.cash));
            Press(root, "Help & pause");
            float paused = shift.TimeLeft;
            yield return null; yield return null;
            Assert.That(shift.TimeLeft, Is.EqualTo(paused));
            Press(root, "Resume");
            Press(root, "End shift"); Press(root, "Pack up"); yield return null; yield return null;
            Assert.That(run.phase, Is.EqualTo("result"));
            Assert.That(Checkpoint.Load(game.Data).cash, Is.EqualTo(tour.cash + Merch.Goods[wanted].value));
            Capture(target, "last-exit-merch-result");
            run.pos = run.nodes.First(n => n.type == "show").id; run.phase = "stop";
            run.merch = new[] { 1, 0, 0, 0 };
            game.RenderTour();
            Assert.That(root.Query<Button>().ToList().Any(b => b.text == "Work the table"), Is.False);
            Assert.That(game.Rules.Settle(run, 80, 30, 40, run.tracks[0]));
            document.panelSettings.scale = 1.25f;
            game.RenderTour(); yield return null; yield return null; Fits(root);
            Press(root, "Work the table"); yield return new WaitForSecondsRealtime(.8f);
            yield return null; yield return null;
            Fits(root); Capture(target, "last-exit-merch-small");
            Assert.That(root.Q<Button>("restock-2").enabledSelf, Is.False);
            Assert.That(root.Q("pile-2").Q<Label>(className: "refill-text").text, Is.EqualTo("Sold out"));
            Drag(root.Q("pile-0"), root.Q("bag-0"));
            yield return new WaitForSecondsRealtime(1.1f);
            Press(root, "Back to review"); yield return null; yield return null;
            Assert.That(root.Query<Button>().ToList().Any(b => b.text == "Work the table"), Is.False);
            Assert.That(Checkpoint.Load(game.Data).merch.Sum(), Is.Zero);
            Assert.That(Checkpoint.Load(game.Data).nodes[run.pos].merchDone, Is.True);
            Assert.That(game.ScreenName, Is.EqualTo("after-show"));

            // With two kinds in stock, fan two always orders a record plus a sticker.
            run.pos = run.nodes.Last().id;
            run.phase = "encore";
            run.recap = new ShowRecap { track = run.tracks[0], hits = 1, notes = 2, crowd = 50, review = "Club show" };
            run.merch = new[] { 3, 9, 0, 0 };
            run.vehicle = "bus";
            int startCash = run.cash;
            game.RenderTour(); yield return null; yield return null;
            Press(root, "Work the table"); yield return new WaitForSecondsRealtime(.8f);
            yield return null; yield return null;
            int first = root.Q<Label>(className: "ticket").text.StartsWith("Record") ? 0 : 1;
            Drag(root.Q("pile-" + first), root.Q("bag-0"));
            yield return new WaitForSecondsRealtime(1.8f);
            Assert.That(root.Q("fan-1").Q<Label>(className: "patience-text").text, Does.Contain("$20"));
            var tradingFan = root.Q<Image>("customer-1");
            var original = (tradingFan.image, tradingFan.uv);
            for (int i = 0; i < 4; i++)
            {
                if (root.Q("pile-1").ClassListContains("empty"))
                {
                    yield return null; Capture(target, "last-exit-merch-restock");
                    PressNamed(root, "restock-1"); yield return null;
                }
                Drag(root.Q("pile-1"), root.Q("bag-1")); yield return null;
                Assert.That((tradingFan.image, tradingFan.uv), Is.EqualTo(original));
            }
            Assert.That(root.Q<Label>(className: "shift-feedback").text, Does.Contain("$18"));
            Assert.That(root.Q<Image>("customer-1"), Is.SameAs(tradingFan));
            yield return null; Capture(target, "last-exit-merch-trade");
            PressNamed(root, "trade-1"); yield return null;
            game.CurrentShift.Tick(game.CurrentShift.TimeLeft - .2f);
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(root.Q<Label>(className: "shift-clock").text, Is.EqualTo("0:00"));
            var closing = game.CurrentShift;
            int arrivals = closing.Arrived;
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That(game.CurrentShift, Is.SameAs(closing));
            Assert.That(closing.Revenue, Is.EqualTo(Merch.Goods[first].value + 18));
            Assert.That(closing.Stock[0], Is.EqualTo(first == 0 ? 2 : 3));
            Assert.That(closing.Stock[1], Is.EqualTo(first == 0 ? 5 : 4));
            Assert.That(closing.Line, Is.Not.Empty);
            Capture(target, "last-exit-last-call");
            foreach (var buyer in closing.Line.ToArray())
            {
                var lastBag = root.Q("bag-" + buyer.number);
                Assert.That(lastBag, Is.Not.Null);
                for (int i = 0; i < buyer.order.Length; i++)
                    for (int n = 0; n < buyer.order[i]; n++)
                    {
                        if (closing.Table[i] == 0)
                        {
                            PressNamed(root, "restock-" + i);
                            yield return null;
                        }
                        Drag(root.Q("pile-" + i), lastBag);
                        yield return null;
                    }
                yield return new WaitForSecondsRealtime(.35f);
            }
            yield return new WaitForSecondsRealtime(.8f);
            Assert.That(game.CurrentShift, Is.Null);
            Assert.That(closing.Arrived, Is.EqualTo(arrivals));
            var trade = Checkpoint.Load(game.Data);
            Assert.That(trade.cash, Is.EqualTo(startCash + closing.Revenue));
            Assert.That(trade.merch, Is.EqualTo(closing.Stock));
        }
        finally
        {
            if (document != null) document.panelSettings.targetTexture = null;
            target.Release(); Object.Destroy(target);
            for (int i = 0; i < paths.Length; i++)
                if (originals[i] == null) { if (File.Exists(paths[i])) File.Delete(paths[i]); }
                else File.WriteAllBytes(paths[i], originals[i]);
        }
    }

    [UnityTest] public IEnumerator ShopsSavePurchasesAndShowAllStockAtBothWindowSizes()
    {
        string[] paths = { Checkpoint.PathName, Checkpoint.PathName + ".bak", Checkpoint.PathName + ".tmp" };
        var originals = paths.Select(p => File.Exists(p) ? File.ReadAllBytes(p) : null).ToArray();
        var data = Catalog.Load();
        var tour = new TourRules(data, 24).NewTour("The Last Bus Out of Albuquerque", "US", "van", "starter", "rock", "club");
        var stop = tour.nodes.First(n => n.type == "shop");
        tour.pos = stop.id; tour.phase = "stop";
        stop.songStock = data.tracks.Where(t => !tour.tracks.Contains(t.id)).Take(2).Select(t => t.id).Append(tour.tracks[0]).ToList();
        try
        {
            Checkpoint.Save(tour);
            SceneManager.LoadScene("LastExit"); yield return null; yield return null;
            var game = Object.FindAnyObjectByType<LastExitGame>();
            var document = game.GetComponent<UIDocument>();
            var root = document.rootVisualElement;
            SkipOpening(root);
            var run = game.Run;
            foreach (int width in new[] { 1280, 1024 })
            {
                var target = new RenderTexture(width, width * 9 / 16, 0); target.Create();
                document.panelSettings.targetTexture = target;
                document.panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
                try
                {
                    foreach (var shop in data.shops)
                    {
                        run.phase = "stop"; run.stockBought.Clear();
                        game.Rules.Current(run).shop = shop.id;
                        game.RenderTour(); yield return null; yield return null; Fits(root);
                        Assert.That(root.Q<Image>(className: "shop-sticker").image.name, Is.EqualTo(shop.id == "press" ? "merch-props" : "shop-" + shop.id));
                        var items = root.Query(className: "shop-item").ToList();
                        Assert.That(items.Count, Is.EqualTo(shop.items.Length + (shop.id == "music" ? stop.songStock.Count : 0)));
                        foreach (var item in items)
                        {
                            Assert.That(item.Q<Button>().worldBound.height, Is.GreaterThanOrEqualTo(30));
                            foreach (var label in item.Query<Label>().ToList())
                            {
                                Assert.That(label.worldBound.yMin, Is.GreaterThanOrEqualTo(item.worldBound.yMin - 1), label.text);
                                Assert.That(label.worldBound.yMax, Is.LessThanOrEqualTo(item.worldBound.yMax + 1), label.text);
                            }
                        }
                        Capture(target, "last-exit-shop-" + shop.id + "-" + width);
                        Press(root, "Settings"); Press(root, "Exit game");
                        Assert.That(root.Query<Button>().ToList().Any(b => b.text == "Quit to desktop"));
                        Press(root, "Cancel"); Press(root, "Close");
                        Press(root, "Band & gear"); Press(root, "Back to stop");
                        Assert.That(root.Q(className: "shop-" + shop.id), Is.Not.Null);
                        if (width == 1280)
                        {
                            string id = shop.id == "music" ? stop.songStock[0] : shop.id == "mart" ? "seats" : shop.items[0];
                            int cash = run.cash;
                            PressNamed(root, "shop-buy-" + id);
                            Assert.That(root.Q<Button>("shop-buy-" + id).enabledInHierarchy, Is.EqualTo(shop.id == "press"));
                            var saved = Checkpoint.Load(data);
                            Assert.That(saved.cash, Is.EqualTo(cash - (shop.id == "music" ? TourRules.SongPrice : data.Product(id).price)));
                            if (shop.id == "music") Assert.That(saved.tracks, Does.Contain(id));
                            else if (shop.id == "press")
                            {
                                Assert.That(saved.merch[0], Is.EqualTo(11));
                                PressNamed(root, "shop-buy-records-5");
                                PressNamed(root, "shop-buy-records-5");
                                PressNamed(root, "shop-buy-records-10");
                                var bulk = Checkpoint.Load(data);
                                Assert.That(bulk.merch[0], Is.EqualTo(31));
                                Assert.That(bulk.cash, Is.EqualTo(cash - 21 * Merch.Goods[0].cost));
                            }
                            else if (shop.id == "mart") Assert.That(saved.capacity, Is.EqualTo(5));
                            else Assert.That(saved.cargo, Does.Contain(id));
                        }
                        Press(root, "Leave shop");
                        Assert.That(game.ScreenName, Is.EqualTo("map"));
                        Assert.That(root.ClassListContains("shop-mode"), Is.False);
                        Assert.That(Checkpoint.Load(data).phase, Is.EqualTo("map"));
                    }
                }
                finally { document.panelSettings.targetTexture = null; target.Release(); Object.Destroy(target); }
            }
        }
        finally
        {
            for (int i = 0; i < paths.Length; i++)
                if (originals[i] == null) { if (File.Exists(paths[i])) File.Delete(paths[i]); }
                else File.WriteAllBytes(paths[i], originals[i]);
        }
    }

    [UnityTest] public IEnumerator BackstageChoicesSaveAndFitBothLayouts()
    {
        string[] paths = { Checkpoint.PathName, Checkpoint.PathName + ".bak", Checkpoint.PathName + ".tmp" };
        var originals = paths.Select(p => File.Exists(p) ? File.ReadAllBytes(p) : null).ToArray();
        var rules = new TourRules(Catalog.Load(), 41);
        var tour = rules.NewTour("The Last Bus Out of Albuquerque", "US", "van", "starter", "rock", "club");
        tour.pos = tour.nodes.First(n => n.type == "show").id;
        tour.phase = "stop";
        rules.Settle(tour, 92, 63, 65, tour.tracks[0]);
        rules.Candidate(tour);
        var target = new RenderTexture(1280, 720, 0); target.Create();
        UIDocument document = null;
        try
        {
            Checkpoint.Save(tour);
            SceneManager.LoadScene("LastExit"); yield return null; yield return null;
            var game = Object.FindAnyObjectByType<LastExitGame>();
            document = game.GetComponent<UIDocument>();
            document.panelSettings.targetTexture = target;
            document.panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
            var root = document.rootVisualElement;
            SkipOpening(root); Press(root, "CONTINUE");
            Assert.That(game.ScreenName, Is.EqualTo("after-show"));
            var run = game.Run;
            var recap = run.recap;
            foreach (string kind in new[] { "recruit", "press", "fight", "leave" })
            {
                run.phase = "result"; run.recap = recap; recap.kind = kind; recap.decision = "";
                recap.member = run.crew[1].name;
                foreach (float scale in new[] { 1f, 1.25f })
                {
                    document.panelSettings.scale = scale;
                    game.RenderTour(); yield return null; yield return null;
                    Fits(root);
                    Assert.That(root.Q("close-recap"), Is.Null);
                    var illustration = root.Q<Image>(className: "backstage-print");
                    Assert.That(illustration.worldBound.height, Is.GreaterThan(100));
                    Assert.That(illustration.image.name, Is.EqualTo(kind == "press" ? "encore-journalist" : "encore-print"));
                    if (kind == "press") Assert.That(illustration.uv, Is.EqualTo(new Rect(0, 0, 1, 1)));
                    Capture(target, "last-exit-after-" + kind + (scale > 1 ? "-compact" : ""));
                }
                Press(root, "Band & gear"); Press(root, "Back to stop");
                PressNamed(root, "backstage-" + (kind == "fight" ? "clinic" : kind == "press" ? "interview" : kind == "leave" ? "stay" : "pass"));
                yield return null; yield return null; Fits(root);
                var saved = Checkpoint.Load(game.Data);
                Assert.That(saved.recap.decision, Is.Not.Empty);
                Assert.That(saved.recap.Pending, Is.False);
                PressNamed(root, "close-recap");
                Assert.That(game.ScreenName, Is.EqualTo("map"));
                Assert.That(Checkpoint.Load(game.Data).recap, Is.Null);
            }
        }
        finally
        {
            if (document != null) document.panelSettings.targetTexture = null;
            target.Release(); Object.Destroy(target);
            for (int i = 0; i < paths.Length; i++)
                if (originals[i] == null) { if (File.Exists(paths[i])) File.Delete(paths[i]); }
                else File.WriteAllBytes(paths[i], originals[i]);
        }
    }

    [UnityTest] public IEnumerator HighwayMovesEveryRideAndScrollsAtDifferentSpeeds()
    {
        SceneManager.LoadScene("LastExit"); yield return null; yield return null;
        var game = Object.FindAnyObjectByType<LastExitGame>();
        var document = game.GetComponent<UIDocument>(); var root = document.rootVisualElement;
        var target = new RenderTexture(1280, 720, 0); target.Create();
        document.panelSettings.targetTexture = target;
        document.panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
        try
        {
            SkipOpening(root);
            foreach (var ride in game.Data.vehicles)
            {
                var frame = new Highway(ride.id, new Stop { city = "El Paso" },
                    new Stop { city = "Albuquerque", abbr = "NM" }, new Trip { hours = 4.6f, miles = 266, cost = 43 });
                root.Add(frame); yield return null; yield return null;
                frame.Frame(.41f); yield return null; yield return null;
                var rim = frame.Q("front-rim");
                Assert.That(rim.resolvedStyle.rotate.angle.value, Is.Not.Zero);
                Assert.That(frame.Q("rear-rim").resolvedStyle.rotate, Is.EqualTo(rim.resolvedStyle.rotate));
                Assert.That(frame.Q("asphalt1").resolvedStyle.translate.x,
                    Is.GreaterThan(frame.Q("shoulder1").resolvedStyle.translate.x));
                Assert.That(frame.Q("suspension").resolvedStyle.translate.y, Is.Not.Zero);
                Capture(target, "last-exit-highway-" + ride.id);
                Assert.That(frame.Q("rack"), Is.Null);
                frame.RemoveFromHierarchy();

                var partial = new Highway(ride.id, new Stop { city = "El Paso" },
                    new Stop { city = "Albuquerque", abbr = "NM" }, new Trip { hours = 4.6f, miles = 266, cost = 43 },
                    new System.Collections.Generic.List<string> { "wheels", "spoiler", "beat", "door" });
                root.Add(partial); yield return null; yield return null;
                partial.Frame(.41f); yield return null; yield return null;
                Assert.That(partial.Q("rack"), Is.Null);
                Assert.That(partial.Q("tip"), Is.Null);
                Assert.That(partial.Q("door"), Is.Not.Null);
                Capture(target, "last-exit-custom-" + ride.id);
                partial.RemoveFromHierarchy();
                var mods = Garage.Parts.Select(part => part.id).ToList();
                var upgraded = new Highway(ride.id, new Stop { city = "El Paso" },
                    new Stop { city = "Albuquerque", abbr = "NM" }, new Trip { hours = 4.6f, miles = 266, cost = 43 }, mods);
                root.Add(upgraded); yield return null; yield return null;
                upgraded.Frame(.41f); yield return null; yield return null;
                foreach (var mod in mods.Where(id => id != "wheels"))
                    Assert.That(upgraded.Q<Image>(mod).image.name, Is.EqualTo(mod == "rack" ? "tour-racks" : "tour-parts"));
                Assert.That(upgraded.Q<Image>("front-rim").image.name, Is.EqualTo("tour-parts"));
                Assert.That(upgraded.Q("mobile-press") != null, Is.EqualTo(ride.id == "bus"));
                Capture(target, "last-exit-built-" + ride.id);
                upgraded.RemoveFromHierarchy();
            }
        }
        finally { document.panelSettings.targetTexture = null; target.Release(); Object.Destroy(target); }
    }

    [UnityTest] public IEnumerator TourScreensFitAndARealAudioSetSettlesAtACheckpoint()
    {
        string[] paths = { Checkpoint.PathName, Checkpoint.PathName + ".bak", Checkpoint.PathName + ".tmp" };
        var originals = paths.Select(p => File.Exists(p) ? File.ReadAllBytes(p) : null).ToArray();
        SceneManager.LoadScene("LastExit"); yield return null; yield return null;
        var game = Object.FindAnyObjectByType<LastExitGame>();
        var document = game.GetComponent<UIDocument>(); var root = document.rootVisualElement;
        var target = new RenderTexture(1280, 720, 0); target.Create();
        document.panelSettings.targetTexture = target;
        document.panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
        try
        {
            SkipOpening(root); yield return null; yield return null; Fits(root);
            Press(root, "NEW TOUR"); yield return null; yield return null; Fits(root);
            PressNamed(root, "mode-starter"); Press(root, "Rock");
            yield return null; yield return null; Fits(root); Capture(target, "last-exit-setup-starter");
            Press(root, "Next"); yield return null; yield return null; Fits(root);
            Press(root, "Next"); yield return null; yield return null; Fits(root);
            game.BeginTour(); yield return new WaitForSecondsRealtime(1.8f);
            PressNamed(root, "route-choice-0"); yield return null; yield return null; Fits(root);
            int previous = 0;
            string[] levels = { "light", "medium", "packed" };
            for (int level = 0; level < levels.Length; level++)
            {
                Press(root, "Settings");
                root.Q<DropdownField>("map-detail").index = level;
                Assert.That(RouteMap.SavedDetail, Is.EqualTo(level));
                Press(root, "Close");
                yield return null; yield return null;
                int count = root.Query<Image>(className: "map-print").ToList().Count(x => x.resolvedStyle.display != DisplayStyle.None);
                Assert.That(count, Is.GreaterThan(previous));
                previous = count;
                Capture(target, "last-exit-map-" + levels[level]);
            }
            Press(root, "Settings");
            root.Q<DropdownField>("map-detail").value = "Medium";
            Press(root, "Close");
            yield return null; yield return null;
            Assert.That(root.Q<Image>(className: "pin-face").image.name, Is.EqualTo("placemat-pins"));
            Assert.That(root.Q("vehicle-pin").Q<Image>().uv, Is.EqualTo(RouteMap.Pin(game.Run.vehicle).uv));
            Assert.That(root.Query<Image>(className: "map-engraving").ToList().Count, Is.GreaterThan(0));
            Capture(target, "last-exit-map");
            Assert.That(game.Run.crew.Count, Is.EqualTo(3));
            Assert.That(game.Run.crew.All(m => m.genre == "rock"));
            Assert.That(root.ClassListContains("map-mode"), Is.True);
            var fullMap = root.Q<PlacematFrame>();
            Assert.That(fullMap.worldBound.width, Is.EqualTo(root.worldBound.width).Within(1));
            Assert.That(fullMap.worldBound.height, Is.EqualTo(root.worldBound.height).Within(1));
            Assert.That(root.Query<Button>().ToList().Any(b => b.text == "Sound"), Is.False);
            Assert.That(root.Q(className: "paper-brand"), Is.Null);
            var nextStop = game.Run.nodes[game.Rules.Current(game.Run).links[0]];
            var nextPin = root.Q<Button>("tour-stop-" + nextStop.id);
            var nextPins = root.Query<Button>(className: "next-stop").ToList();
            foreach (var pin in nextPins) Assert.That(pin.worldBound.width, Is.GreaterThanOrEqualTo(48));
            for (int a = 0; a < nextPins.Count; a++) for (int b = a + 1; b < nextPins.Count; b++)
                Assert.That(Vector2.Distance(nextPins[a].worldBound.center, nextPins[b].worldBound.center), Is.GreaterThanOrEqualTo(50));
            using (var hover = PointerEnterEvent.GetPooled()) { hover.target = nextPin; nextPin.SendEvent(hover); }
            yield return null; yield return null;
            var info = root.Q("stop-hover-card"); Assert.That(info, Is.Not.Null);
            Assert.That(info.Q<Label>(className: "stop-card-title").text, Does.Contain(nextStop.city));
            Assert.That(info.Q<Label>(className: "stop-card-trip").text, Does.Contain("Fuel $"));
            Assert.That(info.worldBound.xMin, Is.GreaterThanOrEqualTo(root.worldBound.xMin));
            Assert.That(info.worldBound.xMax, Is.LessThanOrEqualTo(root.worldBound.xMax));
            Assert.That(info.worldBound.yMax, Is.LessThanOrEqualTo(root.worldBound.yMax));
            Capture(target, "last-exit-stop-hover");
            using (var leave = PointerLeaveEvent.GetPooled()) { leave.target = nextPin; nextPin.SendEvent(leave); }
            Assert.That(root.Q("stop-hover-card"), Is.Null);
            nextPin.Focus(); yield return null; Assert.That(root.Q("stop-hover-card"), Is.Not.Null);
            int beforeDrive = game.Run.cash, expectedFuel = game.Rules.TravelCost(game.Run, nextStop).cost;
            PressNamed(root, "tour-stop-" + nextStop.id); yield return new WaitForSecondsRealtime(2.3f);
            Assert.That(game.Run.pos, Is.EqualTo(nextStop.id)); Assert.That(game.Run.cash, Is.EqualTo(beforeDrive - expectedFuel));
            Assert.That(Checkpoint.Load(game.Data).pos, Is.EqualTo(nextStop.id));
            Assert.That(root.Q("stop-hover-card"), Is.Null); Assert.That(root.ClassListContains("map-mode"), Is.False);
            Press(root, "Band & gear"); yield return null; yield return null; Fits(root); Capture(target, "last-exit-band");
            Press(root, "GARAGE"); yield return null; yield return null; Fits(root);
            PressNamed(root, "install-rack"); yield return null; yield return null;
            Assert.That(game.Run.mods, Does.Contain("rack"));
            Assert.That(root.Q(className: "garage-preview").worldBound.height, Is.GreaterThan(85));
            Capture(target, "last-exit-garage");
            Press(root, "INSTRUMENTS"); yield return null; yield return null; Fits(root); Capture(target, "last-exit-instruments");
            Press(root, "GEAR"); yield return null; yield return null; Fits(root); Capture(target, "last-exit-gear");
            Press(root, "CARDS"); yield return null; yield return null; Fits(root);
            Press(root, "SETLIST"); yield return null; yield return null; Fits(root);
            var shop = game.Run.nodes.First(n => n.type == "shop"); game.Run.pos = shop.id; game.Run.phase = "stop"; shop.shop = "music";
            game.RenderTour(); yield return null; yield return null; Fits(root); Capture(target, "last-exit-shop");
            var mystery = game.Run.nodes.First(n => n.type == "event"); game.Run.pos = mystery.id; mystery.encounter = "scene";
            game.RenderTour(); yield return null; yield return null; Fits(root);
            game.Run.pos = game.Run.nodes.First(n => n.type == "show").id;
            game.RenderTour(); yield return null; yield return null; Fits(root);
            var setlist = root.Q<DropdownField>("show-setlist");
            for (int i = 0; i < game.Run.tracks.Count; i++)
            {
                setlist.index = i;
                var song = game.Data.Track(game.Run.tracks[i]);
                Assert.That(setlist.value, Does.Contain(song.title));
                Assert.That(setlist.value, Does.Contain(game.Data.Genre(song.genre).name));
                Assert.That(game.Rules.Selected(game.Run).id, Is.EqualTo(song.id));
            }
            yield return null; yield return null;
            Capture(target, "last-exit-soundcheck"); Press(root, "Start set"); yield return null; yield return null; Fits(root);
            Press(root, "Pause"); double atPause = game.SongTime;
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(game.SongTime, Is.EqualTo(atPause).Within(.025));
            Press(root, "Resume set"); yield return null; yield return null;
            var audio = game.GetComponent<AudioSource>();
            Assert.That(audio.loop);
            Capture(target, "last-exit-show");
            Press(root, "How to play"); yield return null; yield return null; Fits(root);
            Press(root, "Got it"); PressNamed(root, "redraw");
            int first = System.Array.FindIndex(game.Session.Hand, c => c.cost == 1);
            using (var key = KeyDownEvent.GetPooled(new Event { type = EventType.KeyDown,
                keyCode = (KeyCode)((int)KeyCode.Alpha1 + first) })) root.SendEvent(key);
            Assert.That(game.Session.Hand[first].spent);
            var small = new RenderTexture(1024, 576, 0); small.Create();
            try
            {
                document.panelSettings.targetTexture = small;
                yield return null; yield return null; yield return null;
                Fits(root);
                Assert.That(root.Q("play-0").worldBound.xMax, Is.LessThan(235));
                Capture(small, "last-exit-show-compact");
            }
            finally
            {
                document.panelSettings.targetTexture = target;
                small.Release(); Object.Destroy(small);
            }
            for (int turn = 1; turn <= 5; turn++)
            {
                var show = game.Session;
                Assert.That(show.Round, Is.EqualTo(turn));
                if (turn == 3) PressNamed(root, "special-chant");
                for (int j = 0; j < show.Hand.Length; j++)
                {
                    if (show.Hand[j].spent || show.Hand[j].cost > show.Energy) continue;
                    int index = System.Array.FindIndex(show.Groups, g => !g.Satisfied);
                    PressNamed(root, "group-" + (index < 0 ? show.Hand[j].sound : index));
                    PressNamed(root, "play-" + j);
                }
                if (turn == 4) PressNamed(root, "special-ballad");
                yield return null; yield return null;
                if (turn == 4) Capture(target, "last-exit-breakdown");
                PressNamed(root, "end-round");
            }
            yield return null; yield return null;
            Assert.That(audio.loop, Is.False);
            Assert.That(game.Run.recap.performance);
            Capture(target, "last-exit-crowd-result");
            Assert.That(game.Session, Is.Null); Assert.That(game.Run.phase, Is.EqualTo("result"));
            Assert.That(Checkpoint.Load(game.Data).phase, Is.EqualTo("result"));
            Fits(root);
        }
        finally
        {
            game.Menu(); document.panelSettings.targetTexture = null; target.Release(); Object.Destroy(target);
            for (int i = 0; i < paths.Length; i++)
                if (originals[i] == null) { if (File.Exists(paths[i])) File.Delete(paths[i]); }
                else File.WriteAllBytes(paths[i], originals[i]);
        }
    }
}
