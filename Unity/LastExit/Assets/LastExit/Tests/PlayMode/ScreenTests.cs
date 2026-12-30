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
    [UnityTest] public IEnumerator WindowModeChoicesPersistAcrossSceneReloadsAndSettingsStayWithinTheScreen()
    {
        const string key = "LastExit.WindowMode";
        bool hadMode = PlayerPrefs.HasKey(key); int original = PlayerPrefs.GetInt(key);
        var editorMode = Screen.fullScreenMode; int editorWidth = Screen.width, editorHeight = Screen.height;
        try
        {
            PlayerPrefs.DeleteKey(key);
            SceneManager.LoadScene("LastExit"); yield return null; yield return null;
            var root = Object.FindAnyObjectByType<LastExitGame>().GetComponent<UIDocument>().rootVisualElement;
            Press(root, "Settings"); yield return null; yield return null;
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
            Press(root, "Settings"); yield return null; yield return null;
            Assert.That(root.Q<DropdownField>("window-mode").value, Is.EqualTo("Borderless")); Fits(root);
#if UNITY_EDITOR
            Assert.That(Screen.fullScreenMode, Is.EqualTo(editorMode));
            Assert.That(Screen.width, Is.EqualTo(editorWidth)); Assert.That(Screen.height, Is.EqualTo(editorHeight));
#endif
        }
        finally
        {
            if (hadMode) PlayerPrefs.SetInt(key, original); else PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }

    private static void Press(VisualElement root, string text)
    {
        var button = root.Query<Button>().ToList().First(b => b.text == text && b.enabledInHierarchy);
        using (var e = NavigationSubmitEvent.GetPooled()) { e.target = button; button.SendEvent(e); }
    }
    private static void Fits(VisualElement root)
    {
        foreach (var button in root.Query<Button>().ToList())
        {
            Assert.That(button.worldBound.xMin, Is.GreaterThanOrEqualTo(root.worldBound.xMin - 1), button.text);
            Assert.That(button.worldBound.xMax, Is.LessThanOrEqualTo(root.worldBound.xMax + 1), button.text);
            Assert.That(button.worldBound.yMin, Is.GreaterThanOrEqualTo(root.worldBound.yMin - 1), button.text);
            Assert.That(button.worldBound.yMax, Is.LessThanOrEqualTo(root.worldBound.yMax + 1), button.text);
        }
    }
    private static void Capture(RenderTexture target, string name)
    {
        var previous = RenderTexture.active; RenderTexture.active = target;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
        image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); image.Apply();
        File.WriteAllBytes(Path.Combine(Application.dataPath, "../Library/" + name + ".png"), image.EncodeToPNG());
        Object.Destroy(image); RenderTexture.active = previous;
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
        Assert.That(root.Query(className: "lane").ToList().Count, Is.EqualTo(game.Session.Band.Length));
        foreach (var lane in root.Query(className: "lane").ToList()) Assert.That(lane.resolvedStyle.height, Is.GreaterThan(10));
        Assert.That(root.Query(className: "perfect-window").ToList().Count, Is.EqualTo(game.Session.Band.Length));
        Assert.That(root.Q(className: "stage").worldBound.yMax, Is.LessThanOrEqualTo(root.worldBound.yMax));
        yield return new WaitForSecondsRealtime(.2f);
        Assert.That(game.SongTime, Is.GreaterThan(0));
        game.Menu();
        Assert.That(System.IO.File.Exists(Checkpoint.PathName) ? System.IO.File.ReadAllText(Checkpoint.PathName) : null, Is.EqualTo(original));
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
            yield return null; yield return null; Fits(root); Capture(target, "last-exit-menu");
            Press(root, "New tour"); yield return null; yield return null; Fits(root);
            Press(root, "Starter · shared trio"); Press(root, "Next"); yield return null; yield return null; Fits(root);
            Press(root, "Next"); yield return null; yield return null; Fits(root);
            // BeginTour uses the same command as the booking button, without replacing a user's existing checkpoint through a confirmation dialog.
            game.BeginTour(); yield return null; yield return null; Fits(root); Capture(target, "last-exit-map");
            Assert.That(game.Run.crew.Count, Is.EqualTo(3));
            Press(root, "Band & gear"); yield return null; yield return null; Fits(root); Capture(target, "last-exit-band");
            Press(root, "GEAR"); yield return null; yield return null; Fits(root);
            Press(root, "CARDS"); yield return null; yield return null; Fits(root);
            Press(root, "SETLIST"); yield return null; yield return null; Fits(root);
            var shop = game.Run.nodes.First(n => n.type == "shop"); game.Run.pos = shop.id; game.Run.phase = "stop"; shop.shop = "music";
            game.RenderTour(); yield return null; yield return null; Fits(root); Capture(target, "last-exit-shop");
            var mystery = game.Run.nodes.First(n => n.type == "event"); game.Run.pos = mystery.id; mystery.encounter = "scene";
            game.RenderTour(); yield return null; yield return null; Fits(root);
            var show = game.Run.nodes.First(n => n.type == "show"); game.Run.pos = show.id;
            game.RenderTour(); yield return null; yield return null; Fits(root);
            Press(root, "Start set"); yield return null; yield return null; Fits(root);
            Press(root, "Pause"); double atPause = game.SongTime;
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(game.SongTime, Is.EqualTo(atPause).Within(.025));
            Press(root, "Resume set"); yield return null; yield return null;
            var audio = game.GetComponent<AudioSource>();
            var first = game.Session.Notes[0]; audio.timeSamples = Mathf.RoundToInt((float)first.time * audio.clip.frequency);
            var keys = new[] { KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.F, KeyCode.G, KeyCode.H };
            using (var key = KeyDownEvent.GetPooled(new Event { type = EventType.KeyDown,
                keyCode = game.Session.KeyLabel(first.lane) == "SPACE" ? KeyCode.Space : keys[first.lane] })) root.SendEvent(key);
            Assert.That(game.Session.Hits, Is.EqualTo(1), "Native keyboard events should hit the scheduled lane.");
            yield return null; yield return null; Capture(target, "last-exit-show");
            foreach (var note in game.Session.Notes.Where(n => !n.done)) game.Session.Hit(note.lane, note.time);
            audio.timeSamples = audio.clip.samples - 100;
            yield return new WaitForSecondsRealtime(.8f);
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
