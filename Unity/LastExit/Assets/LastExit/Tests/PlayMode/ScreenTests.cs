using System.Collections;
using LastExit;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

public sealed class ScreenTests
{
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
}
