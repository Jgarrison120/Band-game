using System.Linq;
using LastExit;
using NUnit.Framework;
using UnityEngine;

public sealed class TourTests
{
    private Catalog data;
    private TourRules rules;
    [SetUp] public void Setup() { data = Catalog.Load(); rules = new TourRules(data, 1234); }
    private Tour Fresh(string mode = "normal") => rules.NewTour("Test band", "US", "van", mode, "punk", "club");

    [Test] public void NormalStartsWithTwoMembersAndOneSongPerMember()
    {
        var tour = Fresh();
        Assert.That(tour.crew.Count, Is.EqualTo(2));
        Assert.That(tour.capacity, Is.EqualTo(3));
        Assert.That(tour.tracks.Count, Is.EqualTo(2));
        Assert.That(tour.cards, Is.EquivalentTo(new[] { "ballad" }));
        foreach (var m in tour.crew) Assert.That(tour.tracks.Any(id => data.Track(id).genre == m.genre));
    }
    [Test] public void StarterHasSharedTrioThreeCardsAndChemistry()
    {
        var tour = Fresh("starter");
        Assert.That(tour.crew.Count, Is.EqualTo(3));
        Assert.That(tour.crew.All(m => m.genre == "punk"));
        Assert.That(tour.cards.Count, Is.EqualTo(3));
        Assert.That(rules.Chemistry(tour).name, Is.EqualTo("In Sync"));
        Assert.That(tour.tracks.Count, Is.EqualTo(3));
    }
    [Test] public void EveryRouteHasReachableFinaleAndNoBackwardLinks()
    {
        foreach (var country in data.countries)
            for (int seed = 0; seed < 24; seed++)
            {
                var route = new TourRules(data, seed).Route(country.id, 1);
                var reachable = new System.Collections.Generic.HashSet<int> { 0 };
                foreach (var node in route)
                {
                    foreach (int id in node.links) Assert.That(route[id].depth, Is.EqualTo(node.depth + 1));
                    if (reachable.Contains(node.id)) foreach (int id in node.links) reachable.Add(id);
                }
                Assert.That(route.Any(n => n.type == "final" && reachable.Contains(n.id)));
            }
    }
    [Test] public void FinaleChecksMoneyAfterFuelAndFans()
    {
        var tour = Fresh(); tour.pos = tour.nodes.First(n => n.depth == tour.nodes.Last().depth - 1).id;
        int id = rules.Current(tour).links[0]; int fuel = rules.TravelCost(tour, tour.nodes[id]).cost;
        tour.cash = rules.Terms(tour).cash + fuel; tour.fans = rules.Terms(tour).fans;
        Assert.That(rules.CanTravel(tour, id), Is.True);
        tour.cash--; Assert.That(rules.CanTravel(tour, id), Is.False);
        tour.cash++; tour.fans--; Assert.That(rules.CanTravel(tour, id), Is.False);
    }
    [Test] public void ExtraStyleStacksOnceAndCanCreateSharedChemistry()
    {
        var tour = Fresh(); tour.crew.Clear();
        var a = rules.Member(0, "punk"); var b = rules.Member(1, "folk");
        tour.crew.Add(a); tour.crew.Add(b);
        Assert.That(rules.Chemistry(tour).name, Is.EqualTo("Genre Bender"));
        b.styles.Add("punk"); b.styles.Add("punk");
        Assert.That(rules.Trait(b, g => g.window), Is.EqualTo(data.Genre("punk").window + data.Genre("folk").window).Within(.0001));
        Assert.That(rules.Chemistry(tour).name, Is.EqualTo("In Sync"));
    }
    [Test] public void InternationalPreservesBandAssetsAndResetsLocalGoals()
    {
        var tour = Fresh(); int count = tour.nodes.Last().depth; var band = tour.crew[0];
        tour.phase = "encore"; tour.fans = 100; tour.cash = 800;
        var songs = tour.tracks.ToArray();
        Assert.That(rules.International(tour, "club"));
        Assert.That(tour.country, Is.EqualTo("CA"));
        Assert.That(tour.nodes.Last().depth, Is.GreaterThan(count));
        Assert.That(tour.crew[0], Is.SameAs(band)); Assert.That(tour.tracks, Is.EquivalentTo(songs));
        Assert.That(tour.cash, Is.EqualTo(800)); Assert.That(tour.fansAtEntry, Is.EqualTo(100));
        Assert.That(rules.Goals(tour)[1].value, Is.Zero);
    }
    [Test] public void SongUnlocksArePermanentAndShopCanOnlySellItsOwnStock()
    {
        var tour = Fresh(); var node = tour.nodes.First(n => n.type == "shop"); tour.pos = node.id; tour.phase = "stop"; node.shop = "music";
        string song = data.tracks.First(t => !tour.tracks.Contains(t.id)).id; node.songStock = new System.Collections.Generic.List<string> { song };
        Assert.That(rules.BuySong(tour, song)); Assert.That(tour.cash, Is.EqualTo(305));
        Assert.That(rules.BuySong(tour, song), Is.False);
        Assert.That(rules.BuySong(tour, data.tracks.First(t => !tour.tracks.Contains(t.id)).id), Is.False);
        Assert.That(JsonUtility.FromJson<Tour>(JsonUtility.ToJson(tour)).tracks, Does.Contain(song));
    }
    [Test] public void NativeCheckpointSerializationKeepsTheRouteAndMultipleStyles()
    {
        var tour = Fresh(); tour.crew[0].styles.Add("rock"); tour.showTrack = tour.tracks[0];
        var loaded = JsonUtility.FromJson<Tour>(JsonUtility.ToJson(tour));
        Assert.That(loaded.nodes.Count, Is.EqualTo(tour.nodes.Count));
        Assert.That(loaded.nodes[0].links, Is.EqualTo(tour.nodes[0].links));
        Assert.That(loaded.crew[0].styles, Is.EqualTo(tour.crew[0].styles));
        Assert.That(loaded.showTrack, Is.EqualTo(tour.showTrack));
    }
    [Test] public void MusicianCountControlsLanesAndDrumsUseSpace()
    {
        var tour = Fresh(); tour.crew.Clear();
        tour.crew.Add(rules.Member(data.members.First(m => m.role == "Drums").id, "rock"));
        tour.crew.Add(rules.Member(data.members.First(m => m.role != "Drums").id, "punk"));
        var session = new RhythmSession(rules, tour, data.tracks[0], true);
        Assert.That(session.Band.Length, Is.EqualTo(2));
        Assert.That(session.KeyLabel(0), Is.EqualTo("A")); Assert.That(session.KeyLabel(1), Is.EqualTo("SPACE"));
        Assert.That(session.Notes.All(n => n.lane >= 0 && n.lane < 2));
    }
    [Test] public void TimingJudgmentAndCardsRespectWindowsAndSingleUse()
    {
        var session = new RhythmSession(rules, Fresh(), data.tracks[0], true);
        var note = session.Notes[0]; var hit = session.Hit(note.lane, note.time + .02);
        Assert.That(hit.perfect, Is.True); Assert.That(session.Hits, Is.EqualTo(1));
        var next = session.Notes[1]; var early = session.Hit(next.lane, next.time - .1);
        Assert.That(early.hit, Is.True); Assert.That(early.perfect, Is.False);
        var late = session.Notes[2]; session.Missed(late.time + .5).ToArray(); Assert.That(late.done, Is.True);
        Assert.That(session.PlayCard("ballad", 0)); Assert.That(session.PlayCard("ballad", 1), Is.False);
    }
    [Test] public void AllFifteenAudioClipsAndBeatMapsAreImported()
    {
        Assert.That(data.tracks.Length, Is.EqualTo(15));
        foreach (var track in data.tracks)
        {
            var clip = Resources.Load<AudioClip>(track.resource);
            Assert.That(clip, Is.Not.Null, track.id); Assert.That(clip.length, Is.EqualTo(track.duration).Within(.5));
            Assert.That(track.beats.Length, Is.GreaterThan(25));
            Assert.That(track.beats.SequenceEqual(track.beats.OrderBy(t => t)));
        }
    }
}
