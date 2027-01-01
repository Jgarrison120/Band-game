using System.Linq;
using LastExit;
using NUnit.Framework;
using UnityEngine;

public sealed class TourTests
{
    private Catalog data;
    private TourRules rules;
    [SetUp] public void Setup() { data = Catalog.Load(); rules = new TourRules(data, 1234); }
    private Tour Fresh(string mode = "normal")
    {
        var player = rules.CreateMainCharacter("Alex", 0, "punk", "Bass");
        return rules.NewTour("Test band", "US", "van", mode, "punk", "club", player, rules.StartingCandidates(player)[0]);
    }

    [Test] public void NormalStartsWithTwoMembersAndOneSongPerMember()
    {
        var tour = Fresh();
        Assert.That(tour.crew.Count, Is.EqualTo(2));
        Assert.That(tour.capacity, Is.EqualTo(4));
        Assert.That(tour.tracks.Count, Is.EqualTo(2));
        Assert.That(tour.cards, Is.EquivalentTo(new[] { "ballad" }));
        Assert.That(tour.crew.Count(m => m.isPlayer), Is.EqualTo(1));
        foreach (var m in tour.crew) Assert.That(tour.tracks.Any(id => data.Track(id).genre == m.genre));
    }
    [Test] public void MainCharacterChoicesAndStartingCandidatesAreDistinctAndKeepTheirItems()
    {
        var player = rules.CreateMainCharacter("Riley", 6, "folk", "Drums");
        Assert.That(player.name, Is.EqualTo("Riley")); Assert.That(player.portrait, Is.EqualTo(6));
        Assert.That(player.genre, Is.EqualTo("folk")); Assert.That(player.role, Is.EqualTo("Drums"));
        Assert.That(player.isPlayer); Assert.That(player.items, Does.Contain("Drum kit"));
        var choices = rules.StartingCandidates(player);
        Assert.That(choices.Count, Is.EqualTo(3)); Assert.That(choices.Select(m => m.name).Distinct().Count(), Is.EqualTo(3));
        Assert.That(choices.All(m => !m.isPlayer && m.portrait != player.portrait && m.name != player.name));
        var tour = rules.NewTour("Test", "US", "van", "normal", "punk", "club", player, choices[1]);
        Assert.That(tour.crew[0].genre, Is.EqualTo("folk")); Assert.That(tour.crew[1].name, Is.EqualTo(choices[1].name));
        Assert.That(tour.crew[0], Is.Not.SameAs(player));
        Assert.That(JsonUtility.FromJson<Tour>(JsonUtility.ToJson(tour)).crew[0].items, Does.Contain("Drum kit"));
    }
    [Test] public void NormalModeRequiresTheMainCharacterAndChosenBandmate()
    {
        Assert.Throws<System.ArgumentException>(() => rules.NewTour("Test", "US", "van", "normal", "punk", "club"));
    }
    [Test] public void PartingKeepsTheMainCharacterAndAlreadyLearnedSongs()
    {
        var tour = Fresh(); var songs = tour.tracks.ToArray();
        Assert.That(rules.PartWays(tour, tour.crew[0]), Is.False);
        Assert.That(rules.PartWays(tour, tour.crew[1]), Is.True);
        Assert.That(tour.crew.Count, Is.EqualTo(1)); Assert.That(tour.crew[0].isPlayer);
        Assert.That(tour.tracks, Is.EquivalentTo(songs));
        var starter = Fresh("starter"); starter.crew.RemoveRange(1, 2);
        Assert.That(rules.PartWays(starter, starter.crew[0]), Is.False);
    }
    private void FillBand(Tour tour, int size)
    {
        foreach (var source in data.members)
            if (tour.crew.Count < size && tour.crew.All(m => m.name != source.name)) tour.crew.Add(rules.Member(source.id, "rock"));
        tour.capacity = size;
    }
    [TestCase(3)] [TestCase(6)] public void FullRecruitmentReplacesAnInspectedMemberWithoutRerollingOrChargingForASeat(int size)
    {
        var tour = Fresh(); FillBand(tour, size);
        var stop = tour.nodes.First(n => n.type == "event" && n.links.Count > 0);
        tour.pos = stop.id; tour.phase = "stop"; stop.encounter = "hitch";
        var departing = tour.crew[1]; stop.recruit = data.members.First(m => m.name == departing.name).id;
        var guest = rules.Candidate(tour); int cash = tour.cash;
        Assert.That(rules.Event(tour).choices.First(c => c.id == "recruit").enabled, Is.EqualTo(size < 6));
        Assert.That(rules.ReplaceWithCandidate(tour, departing));
        Assert.That(tour.crew.Count, Is.EqualTo(size)); Assert.That(tour.capacity, Is.EqualTo(size));
        Assert.That(tour.cash, Is.EqualTo(cash)); Assert.That(tour.crew, Does.Contain(guest));
        Assert.That(tour.crew.Contains(departing), Is.False); Assert.That(guest.home, Is.GreaterThanOrEqualTo(0));
        Assert.That(tour.tracks.Any(id => data.Track(id).genre == guest.genre));
    }
    [Test] public void DismissingDuringAnOfferKeepsTheSameCandidateAcrossSaveReload()
    {
        var tour = Fresh(); FillBand(tour, 6);
        var stop = tour.nodes.First(n => n.type == "event" && n.links.Count > 0);
        tour.pos = stop.id; tour.phase = "stop"; stop.encounter = "session";
        stop.recruit = data.members.First(m => m.name == tour.crew[1].name).id;
        var guest = rules.Candidate(tour);
        Assert.That(rules.ReplaceWithCandidate(tour, tour.crew[0]), Is.False);
        Assert.That(rules.PartWays(tour, tour.crew[1])); Assert.That(rules.Candidate(tour), Is.SameAs(guest));
        var loaded = JsonUtility.FromJson<Tour>(JsonUtility.ToJson(tour)); Checkpoint.UpgradeMembers(loaded);
        Assert.That(rules.Candidate(loaded).name, Is.EqualTo(guest.name));
        Assert.That(rules.Choose(loaded, "recruit")); Assert.That(loaded.crew.Count, Is.EqualTo(6));
    }
    [Test] public void FailedShowsNeverRemoveTheMainCharacter()
    {
        var tour = Fresh(); tour.pos = tour.nodes.First(n => n.type == "show").id; tour.phase = "stop";
        var player = tour.crew[0]; player.stamina = 0;
        Assert.That(rules.Settle(tour, 0, 0, 40, tour.tracks[0]));
        Assert.That(tour.recap.kind, Is.EqualTo("leave"));
        var paid = JsonUtility.FromJson<Tour>(JsonUtility.ToJson(tour));
        Assert.That(rules.RespondToShow(paid, "stay"));
        Assert.That(paid.cash, Is.EqualTo(tour.cash - 40)); Assert.That(paid.crew.Count, Is.EqualTo(2));
        Assert.That(rules.CloseRecap(tour), Is.False);
        Assert.That(rules.RespondToShow(tour, "goodbye"));
        Assert.That(tour.crew.Count, Is.EqualTo(1)); Assert.That(tour.crew[0], Is.SameAs(player));
    }
    private Tour SuccessfulShow(string kind)
    {
        var source = Fresh();
        source.pos = source.nodes.First(n => n.type == "show").id;
        source.phase = "stop"; source.crew[1] = rules.Member(3, "rock");
        for (int seed = 0; seed < 100; seed++)
        {
            var tour = JsonUtility.FromJson<Tour>(JsonUtility.ToJson(source));
            Assert.That(new TourRules(data, seed).Settle(tour, 98, 39, 40, tour.tracks[0]));
            if (tour.recap.kind == kind)
            {
                var saved = JsonUtility.FromJson<Tour>(JsonUtility.ToJson(tour));
                Checkpoint.UpgradeMembers(saved);
                Assert.That(saved.recap.review, Is.EqualTo(tour.recap.review));
                Assert.That(saved.recap.kind, Is.EqualTo(kind));
                Assert.That(saved.resultTitle, Is.EqualTo("One more song!"));
                return saved;
            }
        }
        throw new AssertionException("No event of kind " + kind);
    }

    [TestCase("rest", 2, 0)]
    [TestCase("clinic", 1, 35)]
    public void InjuriesSkipOnlySubsequentSetsAndRestoreDrummer(string choice, int duration, int cost)
    {
        var tour = SuccessfulShow("fight");
        int cash = tour.cash;
        var member = tour.crew[1];
        Assert.That(rules.RespondToShow(tour, choice));
        Assert.That(rules.RespondToShow(tour, choice), Is.False);
        Assert.That(tour.cash, Is.EqualTo(cash - cost));
        Assert.That(member.injuredShows, Is.EqualTo(duration));
        Assert.That(rules.CloseRecap(tour));
        Assert.That(rules.Chemistry(tour).name, Is.EqualTo("No lineup bonus"));
        for (int i = duration; i > 0; i--)
        {
            tour.phase = "warmup";
            var session = new CrowdSession(rules, tour, rules.Selected(tour), false);
            Assert.That(session.Band, Has.Length.EqualTo(1));
            Assert.That(session.Hand.All(c => c.player == session.Band[0]));
            Assert.That(member.injuredShows, Is.EqualTo(i));
            Assert.That(rules.Settle(tour, 78, 31, 40, tour.tracks[0]));
            Assert.That(member.injuredShows, Is.EqualTo(i - 1));
            Assert.That(tour.recap.Pending, Is.False);
            Assert.That(rules.CloseRecap(tour));
        }
        var healed = new CrowdSession(rules, tour, rules.Selected(tour), false);
        Assert.That(healed.Band, Has.Length.EqualTo(2));
        Assert.That(healed.Band.Any(m => m.role == "Drums"));
    }

    [Test] public void InterviewIsOptionalAndRewardsOnlyOnce()
    {
        var tour = SuccessfulShow("press");
        int fans = tour.fans, energy = tour.crew[0].stamina;
        Assert.That(rules.RespondToShow(tour, "interview"));
        Assert.That(tour.fans, Is.EqualTo(fans + 25));
        Assert.That(tour.crew[0].stamina, Is.EqualTo(energy - 1));
        var saved = JsonUtility.FromJson<Tour>(JsonUtility.ToJson(tour));
        Checkpoint.UpgradeMembers(saved);
        Assert.That(rules.RespondToShow(saved, "interview"), Is.False);
        Assert.That(rules.CloseRecap(saved)); Assert.That(saved.phase, Is.EqualTo("map"));
        Assert.That(saved.fans, Is.EqualTo(fans + 25));
    }

    [Test] public void BackstageRecruitRespectsCapacityAndGrantsSong()
    {
        var tour = SuccessfulShow("recruit"); tour.capacity = tour.crew.Count;
        int cash = tour.cash;
        var guest = rules.Candidate(tour);
        var song = rules.MemberSong(tour, guest);
        Assert.That(rules.RespondToShow(tour, "invite"));
        Assert.That(tour.capacity, Is.EqualTo(3)); Assert.That(tour.cash, Is.EqualTo(cash - 45));
        Assert.That(tour.crew.Last(), Is.SameAs(guest));
        Assert.That(tour.tracks, Does.Contain(song.id));
        Assert.That(rules.RespondToShow(tour, "invite"), Is.False);
    }

    [TestCase(false)] [TestCase(true)] public void FinaleRecapPreservesTourOutcome(bool passed)
    {
        var tour = Fresh(); tour.pos = tour.nodes.Last().id; tour.phase = "stop";
        Assert.That(rules.Settle(tour, passed ? 100 : 0, 40, 40, tour.tracks[0]));
        Assert.That(tour.recap.bonus, Is.EqualTo(passed ? rules.Terms(tour).reward : 0));
        Assert.That(tour.recap.Pending, Is.False);
        Assert.That(rules.CloseRecap(tour));
        Assert.That(tour.phase, Is.EqualTo(passed ? "encore" : "lost"));
    }

    [Test] public void OlderCheckpointsGainPersonalInstrumentsAndAnExistingFounder()
    {
        var tour = Fresh(); tour.crew[0].isPlayer = false; tour.crew[0].items = null; tour.crew[0].home = 3;
        Checkpoint.UpgradeMembers(tour);
        Assert.That(tour.crew[0].isPlayer); Assert.That(tour.crew[0].home, Is.EqualTo(-1));
        Assert.That(tour.crew[0].items, Does.Contain("Bass guitar"));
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
        Assert.That(rules.MissFinale(tour, id));
        Assert.That(tour.phase, Is.EqualTo("lost"));
        Assert.That(tour.resultBody, Does.Contain("Fans this leg"));
    }
    [Test] public void ExtraStyleStacksOnceAndCanCreateSharedChemistry()
    {
        var tour = Fresh(); tour.crew.Clear();
        var a = rules.Member(0, "punk"); var b = rules.Member(1, "folk");
        tour.crew.Add(a); tour.crew.Add(b);
        Assert.That(rules.Chemistry(tour).name, Is.EqualTo("Genre Bender"));
        b.styles.Add("punk"); b.styles.Add("punk");
        Assert.That(rules.Trait(b, g => g.hit), Is.EqualTo(data.Genre("punk").hit + data.Genre("folk").hit).Within(.0001));
        Assert.That(rules.Chemistry(tour).name, Is.EqualTo("In Sync"));
    }
    [Test] public void InternationalPreservesBandAssetsAndResetsLocalGoals()
    {
        var tour = Fresh(); int count = tour.nodes.Last().depth; var band = tour.crew[0];
        tour.phase = "encore"; tour.fans = 100; tour.cash = 800;
        var songs = tour.tracks.ToArray();
        Assert.That(rules.International(tour, "club"));
        Assert.That(tour.phase, Is.EqualTo("route")); Assert.That(tour.routeOptions.Count, Is.EqualTo(3));
        Assert.That(rules.ChooseRoute(tour, tour.routeOptions[0].id));
        Assert.That(tour.country, Is.EqualTo("CA"));
        Assert.That(tour.nodes.Last().depth, Is.GreaterThan(count));
        Assert.That(tour.crew[0], Is.SameAs(band)); Assert.That(tour.tracks, Is.EquivalentTo(songs));
        Assert.That(tour.cash, Is.EqualTo(800)); Assert.That(tour.fansAtEntry, Is.EqualTo(100));
        Assert.That(rules.Goals(tour)[1].value, Is.Zero);
    }
    [Test] public void ThreeRoutesHaveRandomDeparturesAllowedFinalesAndTenToFifteenUnskippableStops()
    {
        var starts = new System.Collections.Generic.HashSet<string>();
        foreach (string country in new[] { "US", "CA" })
            for (int seed = 0; seed < 24; seed++)
            {
                var options = new TourRules(data, seed).RouteOptions(country, seed % 2 + 1);
                Assert.That(options.Count, Is.EqualTo(3));
                Assert.That(options.Select(p => p.nodes[0].city).Distinct().Count(), Is.EqualTo(3));
                Assert.That(options.Select(p => p.nodes.Last().abbr), Is.EquivalentTo(country == "US" ? new[] { "CA", "NY", "FL" } : new[] { "BC", "ON", "QC" }));
                foreach (var route in options)
                {
                    Vector2 origin = new Vector2(route.nodes[0].x, route.nodes[0].y);
                    Vector2 direction = new Vector2(route.nodes.Last().x, route.nodes.Last().y) - origin;
                    starts.Add(route.nodes[0].city);
                    Assert.That(route.stops, Is.InRange(10, 15)); Assert.That(route.nodes.Last().depth, Is.EqualTo(route.stops));
                    Assert.That(route.nodes.Count(n => n.type == "final"), Is.EqualTo(1));
                    var forks = route.nodes.GroupBy(n => n.depth).Where(g => g.Count() > 1).ToList();
                    Assert.That(forks.Count, Is.GreaterThanOrEqualTo(5));
                    Assert.That(forks.All(g => g.Key >= 2 && g.Key <= route.stops - 2));
                    Assert.That(forks.All(g => g.Select(n => n.type).Distinct().Count() == g.Count()));
                    Assert.That(route.nodes.Skip(1).All(n => route.nodes.Any(from => from.links.Contains(n.id))));
                    Assert.That(route.nodes[0].type, Is.EqualTo("start"));
                    foreach (var node in route.nodes)
                    {
                        Assert.That(node.latitude, Is.Not.Zero); Assert.That(node.longitude, Is.Not.Zero);
                        foreach (int id in node.links)
                        {
                            var next = route.nodes[id]; Assert.That(next.depth, Is.EqualTo(node.depth + 1));
                            float advance = Vector2.Dot(new Vector2(next.x - node.x, next.y - node.y), direction);
                            Assert.That(advance, Is.GreaterThanOrEqualTo(-.01f), "Every branch should advance toward the finale.");
                        }
                        if (node.type != "final") Assert.That(node.links.Count, Is.GreaterThan(0));
                        if (node.type == "shop") Assert.That(data.shops.Any(s => s.id == node.shop));
                    }
                }
            }
        Assert.That(starts.Count, Is.GreaterThan(15));
    }
    [Test] public void RouteChoiceKeepsItsExactNodesAndPendingInternationalChoicesSurviveSerialization()
    {
        var player = rules.CreateMainCharacter("Riley", 2, "punk", "Bass"); var buddy = rules.StartingCandidates(player)[0];
        var options = rules.RouteOptions("US"); var picked = options[2];
        var tour = rules.NewTour("Test", "US", "van", "normal", "punk", "club", player, buddy, picked);
        Assert.That(tour.nodes.Last().abbr, Is.EqualTo("FL"));
        Assert.That(JsonUtility.ToJson(new TourRoute { nodes = tour.nodes }), Is.EqualTo(JsonUtility.ToJson(new TourRoute { nodes = picked.nodes })));
        Assert.That(tour.mapLayoutVersion, Is.EqualTo(1));
        tour.mapOpened = true; tour.phase = "encore"; Assert.That(rules.International(tour, "club"));
        var pending = JsonUtility.FromJson<Tour>(JsonUtility.ToJson(tour));
        string id = pending.routeOptions[1].id; string destination = pending.routeOptions[1].finish;
        Assert.That(rules.ChooseRoute(pending, "unknown"), Is.False); Assert.That(rules.ChooseRoute(pending, id));
        Assert.That(pending.nodes.Last().city, Is.EqualTo(destination)); Assert.That(pending.routeOptions, Is.Null);
    }
    [Test] public void AtlasContainsTheWholeCountriesIncludingAlaskaHawaiiAndTheCanadianTerritories()
    {
        var atlas = MapAtlas.Load(); Assert.That(atlas.Country("US").regions.Length, Is.EqualTo(51));
        foreach (string id in new[] { "AK", "HI", "CA", "NY", "FL" }) Assert.That(atlas.Country("US").regions.Any(r => r.abbr == id && r.polygons.Length > 0));
        Assert.That(atlas.Country("CA").regions.Length, Is.EqualTo(13));
        foreach (string id in new[] { "YT", "NT", "NU" }) Assert.That(atlas.Country("CA").regions.Any(r => r.abbr == id));
    }
    [Test] public void CrowdedStopsAreSeparatedWithoutChangingSavedGeographyOrTravelCosts()
    {
        var tour = Fresh(); var coordinates = tour.nodes.Select(n => new Vector2(n.x, n.y)).ToArray();
        var next = new System.Collections.Generic.HashSet<int>(tour.nodes[0].links);
        int cost = rules.TravelCost(tour, tour.nodes[tour.nodes[0].links[0]]).cost;
        var positions = TourMapLayout.SpaceStops(tour.nodes, _ => new Vector2(500, 350), new Rect(40, 100, 1100, 530));
        foreach (var p in positions.Values) Assert.That(new Rect(40, 100, 1100, 530).Contains(p), Is.True);
        var ids = next.ToArray();
        if (ids.Length > 1) Assert.That(Vector2.Distance(positions[ids[0]], positions[ids[1]]), Is.GreaterThan(50));
        Assert.That(tour.nodes.Select(n => new Vector2(n.x, n.y)), Is.EqualTo(coordinates));
        Assert.That(rules.TravelCost(tour, tour.nodes[tour.nodes[0].links[0]]).cost, Is.EqualTo(cost));
    }
    [Test] public void MerchAcceptsAnyAvailableEqualValueBag()
    {
        int[] record = { 1, 0, 0, 0 }, stickers = { 0, 3, 0, 0 };
        Assert.That(MerchShift.Matches(stickers, record, stickers));
        Assert.That(MerchShift.Matches(new[] { 1, 3, 0, 0 }, record, stickers));
        Assert.That(MerchShift.Matches(new[] { 1, 2, 0, 0 }, record, stickers), Is.False);
        Assert.That(MerchShift.Matches(stickers, record, new[] { 0, 2, 0, 0 }), Is.False);
        Assert.That(MerchShift.Matches(new[] { 0, 5, 0, 1 }, new[] { 1, 0, 0, 1 }, new[] { 0, 5, 0, 0 }));
        Assert.That(MerchShift.Matches(new[] { 0, 3, 0, 1 }, new[] { 1, 0, 0, 1 }, new[] { 0, 3, 0, 1 }));
        var tour = Fresh();
        tour.pos = tour.nodes.First(n => n.type == "show").id;
        tour.phase = "result"; tour.recap = new ShowRecap { crowd = 50, hits = 1, notes = 2 };
        tour.merch = new[] { 1, 3, 0, 0 };
        var shift = new MerchShift(tour, 35);
        var fan = shift.Line.Single();
        record.CopyTo(fan.order, 0);
        for (int i = 0; i < 3; i++) Assert.That(shift.Drop(fan, 1));
        Assert.That(fan.Trade);
        Assert.That(shift.Payout(fan), Is.EqualTo(13));
        Assert.That(shift.AcceptTrade(fan));
        Assert.That(shift.AcceptTrade(fan), Is.False);
        Assert.That(shift.LastSale, Is.EqualTo(13));
        Assert.That(shift.Stock, Is.EqualTo(record));
    }

    [Test] public void MerchOrdersRecoverFromMistakesAndSettleOnlyOnce()
    {
        var tour = Fresh();
        var node = tour.nodes.First(n => n.type == "show");
        tour.pos = node.id; tour.phase = "stop";
        Assert.That(Merch.CanOpen(tour, node), Is.False);
        tour.phase = "result"; tour.recap = new ShowRecap { crowd = 50, hits = 1, notes = 2 };
        tour.merch = new[] { 0, 9, 0, 0 };
        var shift = new MerchShift(tour, 72);
        var first = shift.Line.Single();
        Assert.That(shift.Drop(first, 2), Is.False);
        Assert.That(shift.Drop(first, 1));
        Assert.That(shift.Drop(first, 1), Is.False);
        shift.Tick(1);
        var second = shift.Line.Single();
        Assert.That(shift.Drop(second, 1));
        shift.Tick(second.seconds + .1f);
        Assert.That(shift.Lost, Is.EqualTo(1)); Assert.That(second.bag.Sum(), Is.Zero);
        Assert.That(shift.Stock[1], Is.EqualTo(8));
        var third = shift.Line.First();
        third.order[1] = 0; third.order[0] = 1;
        for (int i = 0; i < 3; i++) Assert.That(shift.Drop(third, 1));
        Assert.That(shift.AcceptTrade(third));
        Assert.That(tour.cash, Is.EqualTo(350)); Assert.That(tour.merch[1], Is.EqualTo(9));
        Assert.That(shift.Settle(tour)); Assert.That(shift.Settle(tour), Is.False);
        Assert.That(tour.phase, Is.EqualTo("result"));
        Assert.That(tour.cash, Is.EqualTo(350 + shift.Revenue));
        Assert.That(tour.merch[1], Is.EqualTo(8 - Merch.Value(third.order) / 5));
        Assert.That(Merch.CanOpen(tour, node), Is.False);
    }

    [Test] public void ThePressAndEventStockDoNotUseCargoOrPayForAnUnplayedShift()
    {
        var tour = Fresh();
        tour.phase = "stop";
        tour.pos = tour.nodes.First(n => n.shop == "press").id;
        tour.cash = 550;
        while (tour.cargo.Count < data.Vehicle(tour.vehicle).trunk) tour.cargo.Add("coffee");
        foreach (var item in Merch.Goods)
        {
            Assert.That(rules.Buy(tour, item.id));
            Assert.That(rules.Buy(tour, item.id, 10));
            Assert.That(rules.Buy(tour, item.id, 10));
            Assert.That(tour.merch[Merch.Index(item.id)], Is.EqualTo(31));
        }
        Assert.That(tour.cash, Is.EqualTo(67));
        Assert.That(rules.Buy(tour, "shirts", 10), Is.False);
        Assert.That(rules.Buy(tour, "shirts", -1), Is.False);
        int total = tour.merch.Sum();
        var stop = tour.nodes.First(n => n.type == "event");
        tour.pos = stop.id;
        stop.encounter = "demo";
        Assert.That(rules.Choose(tour, "stock")); Assert.That(tour.merch.Sum(), Is.GreaterThan(total));
        stop.encounter = "merch"; tour.phase = "stop";
        int cash = tour.cash, stamina = tour.crew[0].stamina;
        Assert.That(rules.Choose(tour, "sell"), Is.False);
        var shift = new MerchShift(tour, 44);
        shift.Tick(30); Assert.That(shift.Settle(tour));
        Assert.That(tour.cash, Is.EqualTo(cash)); Assert.That(tour.phase, Is.EqualTo("result"));
        Assert.That(tour.crew[0].stamina, Is.EqualTo(stamina - 1));
        tour.merch = null;
        Checkpoint.UpgradeMembers(tour); Assert.That(tour.merch, Has.Length.EqualTo(4));
    }

    [Test] public void ShopAvailabilityExplainsCashCargoAndUniqueUpgrades()
    {
        var tour = Fresh();
        tour.cash = data.Product("tire").price - 1;
        Assert.That(rules.PurchaseBlock(tour, "tire"), Is.EqualTo("Short $1"));
        tour.cash = 350;
        tour.cargo.Add("strings");
        while (tour.cargo.Count < data.Vehicle(tour.vehicle).trunk) tour.cargo.Add("coffee");
        Assert.That(rules.PurchaseBlock(tour, "strings"), Is.EqualTo("Equipped"));
        Assert.That(rules.PurchaseBlock(tour, "tire"), Is.EqualTo("Trunk full"));
        Assert.That(rules.CanBuy(tour, "seats"), Is.True);
        Assert.That(rules.CanBuy(tour, "chant"), Is.True);
        tour.capacity = 6;
        tour.cards.Add("chant");
        Assert.That(rules.PurchaseBlock(tour, "seats"), Is.EqualTo("Max seats"));
        Assert.That(rules.PurchaseBlock(tour, "chant"), Is.EqualTo("Owned"));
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
    [Test] public void PlayersSupplyMovesAndUnplayableMembersStayOut()
    {
        var tour = Fresh();
        tour.crew[1].equipped.condition = 0;
        var show = new CrowdSession(rules, tour, data.tracks[0], true);
        Assert.That(show.Band.Single(), Is.SameAs(tour.crew[0]));
        Assert.That(show.Hand.All(c => c.player == show.Band[0]));
        Assert.That(show.Hand.Distinct().Count(), Is.EqualTo(5));
        Assert.That(show.Redraw());
        Assert.That(show.Redraw(), Is.False);
    }

    [Test] public void PlayCostsEnergyAndEachSpecialCanOnlyBeUsedOnce()
    {
        var show = new CrowdSession(rules, Fresh(), data.tracks[0], true);
        int i = System.Array.FindIndex(show.Hand, m => m.cost == 1);
        var move = show.Hand[i];
        Assert.That(show.Select(move.sound));
        int gain = show.Gain(move);
        Assert.That(show.Use("chant"));
        Assert.That(show.Gain(move), Is.EqualTo(gain * 2));
        Assert.That(show.Play(i));
        Assert.That(show.Energy, Is.EqualTo(move.trick == CrowdSession.Trick.Refund ? 3 : 2));
        Assert.That(show.Play(i) || show.Use("chant") || show.Redraw(), Is.False);
        Assert.That(show.Groups[move.sound].gained, Is.GreaterThanOrEqualTo(gain * 2));
        Assert.That(show.Use("ballad"));
        Assert.That(show.Ready);
        show.EndRound();
        Assert.That(show.Met, Is.EqualTo(1));
        Assert.That(show.Use("ballad"), Is.False);
        Assert.That(show.Use("shield"));
        int crowd = show.Crowd;
        show.EndRound();
        Assert.That(show.Met, Is.EqualTo(1));
        Assert.That(show.Crowd, Is.EqualTo(crowd));
    }

    [Test] public void AChorusTrioLiftsEveryGroupAndShowsRemainingSounds()
    {
        var show = new CrowdSession(rules, Fresh(), data.tracks[0], true);
        Assert.That(show.TrioBonus, Is.EqualTo(6));
        show.EndRound();
        Assert.That(show.Twist, Does.Contain("Spotlight"));
        show.EndRound();
        Assert.That(show.Hand.Select(c => c.title).Distinct().Count(), Is.EqualTo(5));
        Assert.That(show.Hand.Select(c => c.player).Distinct(), Is.EquivalentTo(show.Band));
        show.Select(0);
        for (int i = 0; i < 3; i++)
        {
            var card = show.Hand[i];
            card.sound = i; card.cost = 1; card.trick = CrowdSession.Trick.None;
            Assert.That(show.MissingSounds, Does.Contain(CrowdSession.Sounds[i]));
            Assert.That(show.Play(i));
            Assert.That(show.MissingSounds, Does.Not.Contain(CrowdSession.Sounds[i]));
            Assert.That(show.Groups[1].gained, Is.EqualTo(i == 2 ? 10 : 0));
        }
        Assert.That(show.Groups[2].gained, Is.EqualTo(10));
    }

    [Test] public void WinningAllSectionsAddsRewardsOnceAndCarriesTipsToTheTable()
    {
        var tour = Fresh();
        tour.pos = tour.nodes.First(n => n.type == "show").id;
        tour.phase = "stop";
        var baseline = JsonUtility.FromJson<Tour>(JsonUtility.ToJson(tour));
        var show = new CrowdSession(rules, tour, rules.Selected(tour), false);
        while (!show.Finished)
        {
            foreach (var group in show.Groups) { group.hype = 80; group.gained = group.request; }
            show.EndRound();
        }
        Assert.That(rules.Settle(baseline, 80, 5, 5, show.Track.id));
        Assert.That(rules.Settle(tour, show));
        Assert.That(rules.Settle(tour, show), Is.False);
        Assert.That(tour.recap.pay, Is.EqualTo(baseline.recap.pay + 20));
        Assert.That(tour.recap.fans, Is.EqualTo(baseline.recap.fans + 6));
        var restored = JsonUtility.FromJson<Tour>(JsonUtility.ToJson(tour));
        Assert.That(new MerchShift(restored, 15).TipChance, Is.EqualTo(55));
    }

    [Test] public void MissingEveryRequestLosesTheFinaleAndCannotPayTwice()
    {
        var tour = Fresh();
        tour.pos = tour.nodes.Last().id; tour.phase = "stop";
        var show = new CrowdSession(rules, tour, rules.Selected(tour), false);
        Assert.That(rules.Settle(tour, show), Is.False);
        for (int i = 0; i < CrowdSession.Rounds; i++) Assert.That(show.EndRound());
        Assert.That(show.Twist, Is.Not.Empty);
        Assert.That(show.EndRound() || show.Play(0) || show.Use("ballad"), Is.False);
        Assert.That(rules.Settle(tour, show));
        Assert.That(tour.phase, Is.EqualTo("lost"));
        Assert.That(rules.Settle(tour, show), Is.False);
        Assert.That(tour.recap.performance && tour.recap.notes == 5 && tour.recap.hits == 0);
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

    [Test] public void VanStockFivePacksAndRackSaveTogether()
    {
        var tour = Fresh();
        Assert.That(data.vehicles.Length, Is.EqualTo(6));
        Assert.That(tour.merch, Is.EqualTo(new[] {10,10,10,10}));
        Assert.That(rules.Mpg(tour), Is.EqualTo(30));
        Assert.That(rules.Cargo(tour), Is.EqualTo(6));
        tour.pos = tour.nodes.First(n => n.shop == "press").id;
        tour.phase = "stop";
        Assert.That(rules.Buy(tour, "records", 5));
        Assert.That(tour.merch[0], Is.EqualTo(15));
        Assert.That(tour.cash, Is.EqualTo(315));
        Assert.That(Garage.Install(tour, "rack"));
        Assert.That(Garage.Install(tour, "rack"), Is.False);
        Assert.That(Garage.Install(tour, "wheels"));
        var loaded = JsonUtility.FromJson<Tour>(JsonUtility.ToJson(tour));
        Checkpoint.UpgradeMembers(loaded);
        Assert.That(rules.Cargo(loaded), Is.EqualTo(9));
        Assert.That(rules.Mpg(loaded), Is.EqualTo(33));
        Assert.That(loaded.merch, Is.EqualTo(tour.merch));
    }

    [Test] public void BagsReserveItemsIndependentlyAndTimeoutReturnsOnlyThatFansItems()
    {
        var tour = Fresh();
        tour.pos = tour.nodes.First(n => n.type == "show").id;
        tour.phase = "result"; tour.recap = new ShowRecap { crowd = 50, hits = 1, notes = 2 };
        tour.merch = new[] { 4, 9, 0, 0 };
        var shift = new MerchShift(tour, 22);
        shift.Tick(14);
        var fans = shift.Line.ToArray();
        foreach (var fan in fans) fan.order = new[] { 1, 1, 0, 0 };
        for (int i = 0; i < 3; i++) Assert.That(shift.Drop(fans[i], 0));
        Assert.That(shift.Reserve(0), Is.EqualTo(1));
        Assert.That(shift.Restock(0)); Assert.That(shift.Table[0], Is.EqualTo(1));
        Assert.That(shift.Drop(fans[3], 0));
        Assert.That(shift.Restock(0), Is.False);
        shift.Tick(fans[0].seconds + .01f);
        Assert.That(shift.Table[0], Is.EqualTo(1));
        Assert.That(fans[0].bag[0], Is.Zero);
        Assert.That(fans[1].bag[0], Is.EqualTo(1));
        Assert.That(shift.Drop(fans[2], 1));
        Assert.That(shift.Served, Is.EqualTo(1));
        Assert.That(shift.Reserve(0), Is.Zero);
        shift.Unpack(fans[3]);
        Assert.That(shift.Table[0], Is.EqualTo(2));
        Assert.That(shift.Settle(tour));
        Assert.That(tour.merch, Is.EqualTo(new[] { 3, 8, 0, 0 }));
    }

    [Test] public void CargoDeterminesStartingStockAndMobilePressPrintsOnlyOnArrival()
    {
        var vehicles = data.vehicles.OrderBy(v => v.trunk).ToArray();
        Assert.That(vehicles.Select(v => v.StartingStock), Is.Ordered.Ascending);
        Assert.That(vehicles.Select(v => v.StartingStock).Distinct().Count(), Is.EqualTo(6));
        foreach (var vehicle in vehicles)
        {
            var tour = rules.NewTour("Opener", "US", vehicle.id, "starter", "rock", "club");
            Assert.That(tour.merch, Is.All.EqualTo(vehicle.StartingStock));
            Assert.That(vehicle.ability, Is.Not.Empty);
            int next = rules.Current(tour).links.First();
            Assert.That(rules.Arrive(tour, next));
            Assert.That(rules.Arrive(tour, next), Is.False);
            int n = vehicle.StartingStock;
            int printed = n + (vehicle.id == "bus" ? 1 : 0);
            Assert.That(tour.merch, Is.EqualTo(new[] { n, printed, printed, printed }));
        }
    }

    [Test] public void RideBonusesApplyToLiveStockPayTimersFuelAndFatigue()
    {
        var tour = Fresh();
        tour.pos = tour.nodes.First(n => n.type == "show").id;
        tour.phase = "result";
        tour.recap = new ShowRecap { crowd = 50, hits = 1, notes = 2 };
        var van = new MerchShift(tour, 1);
        Assert.That(van.Table, Is.EqualTo(new[] { 3, 4, 3, 3 }));
        tour.vehicle = "wagon";
        var wagon = new MerchShift(tour, 1);
        Assert.That(wagon.Limit, Is.EqualTo(van.Limit + 5));
        Assert.That(wagon.Table, Is.EqualTo(new[] { 2, 3, 2, 2 }));
        tour.vehicle = "pickup";
        var truck = new MerchShift(tour, 1);
        truck.Line.Single().order = new[] { 0, 0, 1, 0 };
        Assert.That(truck.Drop(truck.Line.Single(), 2));
        Assert.That(truck.LastSale, Is.EqualTo(22));
        var dest = new Stop { x = rules.Current(tour).x + 500, y = rules.Current(tour).y };
        tour.vehicle = "hybrid";
        var trip = rules.TravelCost(tour, dest);
        Assert.That(trip.cost, Is.EqualTo(Mathf.CeilToInt(trip.miles / 48f * 3.45f * .8f)));
        Assert.That(trip.fatigue, Is.EqualTo(2));
        tour.vehicle = "rv";
        Assert.That(rules.TravelCost(tour, dest).fatigue, Is.EqualTo(1));
    }

    [Test] public void WalkInsKeepTheShiftOpenAndUseTheWholePortraitPool()
    {
        var tour = Fresh();
        tour.pos = tour.nodes.First(n => n.type == "event").id;
        tour.nodes[tour.pos].encounter = "merch";
        tour.phase = "stop";
        var faces = new System.Collections.Generic.HashSet<int>();
        var gaps = new System.Collections.Generic.HashSet<float>();
        for (int seed = 0; seed < 40; seed++)
        {
            var scene = data.genres[seed % data.genres.Length].id;
            tour.nodes[tour.pos].sceneGenre = scene;
            var shift = new MerchShift(tour, seed);
            shift.Tick(1.5f);
            Assert.That(shift.Line.Count, Is.EqualTo(1));
            shift.Tick(2);
            Assert.That(shift.Line.Count, Is.EqualTo(2));
            gaps.Add(shift.Line[1].seconds - shift.Line[0].seconds);
            shift.Tick(11);
            Assert.That(shift.Line.All(f => f.Genre == scene));
            foreach (var fan in shift.Line) faces.Add(fan.portrait);
            shift.Tick(60);
            Assert.That(shift.LastCall && shift.Lost > 5);
            Assert.That(shift.Finished, Is.False);
            Assert.That(shift.Line, Is.Not.Empty);
        }
        Assert.That(faces.Count, Is.EqualTo(25));
        Assert.That(gaps.Count, Is.GreaterThan(5));
        var fast = new MerchShift(tour, 12);
        var buyer = fast.Line.Single();
        int item = System.Array.IndexOf(buyer.order, 1);
        Assert.That(fast.Drop(buyer, item));
        Assert.That(fast.Line.Count, Is.Zero);
        Assert.That(fast.Finished, Is.False);
        fast.Tick(.8f);
        Assert.That(fast.Line.Count, Is.EqualTo(1));
    }

    [Test] public void StrongerSetsBringMoreFansFromTheVenueThroughoutTheMinute()
    {
        var tour = Fresh();
        tour.pos = tour.nodes.First(n => n.type == "show").id;
        tour.phase = "result";
        tour.merch = new[] { 100, 100, 100, 100 };
        int Buyers(int score)
        {
            tour.recap = new ShowRecap { notes = 100, hits = score, crowd = score, pay = 100 };
            var shift = new MerchShift(tour, 999);
            Assert.That(shift.TimeLeft, Is.EqualTo(60));
            for (int t = 0; t < 240; t++)
            {
                Assert.That(shift.Line.Count, Is.LessThanOrEqualTo(5));
                if (shift.Line.Count > 0)
                {
                    var fan = shift.Line[0];
                    Assert.That(tour.nodes[tour.pos].likes, Does.Contain(fan.Genre));
                    for (int i = 0; i < fan.order.Length; i++)
                        for (int n = 0; n < fan.order[i]; n++)
                        {
                            if (shift.Table[i] == 0) Assert.That(shift.Restock(i));
                            Assert.That(shift.Drop(fan, i));
                        }
                }
                shift.Tick(.25f);
            }
            Assert.That(shift.TimeLeft, Is.Zero);
            Assert.That(shift.LastCall);
            Assert.That(shift.Finished, Is.EqualTo(shift.Line.Count == 0));
            Assert.That(shift.Served, Is.GreaterThan(5));
            return shift.Arrived;
        }
        int weak = Buyers(0), average = Buyers(50), strong = Buyers(100);
        Assert.That(weak, Is.LessThan(average));
        Assert.That(average, Is.LessThan(strong));
    }

    [Test] public void LastCallFreezesIndividualPatienceAndKeepsPartialBags()
    {
        var tour = Fresh();
        tour.pos = tour.nodes.First(n => n.type == "show").id;
        tour.phase = "result";
        tour.mods.Add("line");
        tour.recap = new ShowRecap { notes = 5, hits = 5, crowd = 100, pay = 100 };
        var shift = new MerchShift(tour, 12);
        var fan = shift.Line.Single();
        Assert.That(shift.Mood(fan), Is.EqualTo(MerchShift.Expression.Happy));
        fan.seconds = shift.Limit * .5f;
        Assert.That(shift.Mood(fan), Is.EqualTo(MerchShift.Expression.Frustrated));
        fan.seconds = shift.Limit * .1f;
        Assert.That(shift.Mood(fan), Is.EqualTo(MerchShift.Expression.Furious));
        shift.Tick(59);
        fan = shift.Line.Last();
        fan.order = new[] { 2, 0, 0, 0 };
        Assert.That(shift.Drop(fan, 0));
        fan.seconds = 1;
        shift.Tick(1);
        Assert.That(shift.LastCall);
        Assert.That(shift.Finished, Is.False);
        Assert.That(fan.bag[0], Is.EqualTo(1));
        var waiting = shift.Line.ToArray();
        int arrived = shift.Arrived, lost = shift.Lost;
        var patience = waiting.Select(f => f.seconds).ToArray();
        Assert.That(shift.Drop(fan, 2), Is.False);
        shift.Tick(600);
        Assert.That(shift.Line, Is.EqualTo(waiting));
        Assert.That(shift.Line.Select(f => f.seconds), Is.EqualTo(patience));
        Assert.That(shift.Drop(fan, 0));
        foreach (var buyer in waiting.Where(f => f != fan))
        {
            Assert.That(shift.Finished, Is.False);
            for (int i = 0; i < buyer.order.Length; i++)
                for (int n = 0; n < buyer.order[i]; n++)
                {
                    if (shift.Table[i] == 0) Assert.That(shift.Restock(i));
                    Assert.That(shift.Drop(buyer, i));
                }
            shift.Tick(120);
        }
        Assert.That(shift.Arrived, Is.EqualTo(arrived));
        Assert.That(shift.Lost, Is.EqualTo(lost));
        Assert.That(shift.Finished);
        Assert.That(shift.Served, Is.EqualTo(waiting.Length));
        Assert.That(shift.Line, Is.Empty);
        int cash = tour.cash;
        Assert.That(shift.Settle(tour));
        Assert.That(shift.Settle(tour), Is.False);
        Assert.That(tour.cash, Is.EqualTo(cash + shift.Revenue));
    }

    [Test] public void LastCallProtectsTheLastTicketFromSwaps()
    {
        var tour = Fresh();
        tour.pos = tour.nodes.First(n => n.type == "show").id;
        tour.phase = "result";
        tour.recap = new ShowRecap { notes = 5, hits = 5, crowd = 100, pay = 100 };
        tour.merch = new[] { 1, 3, 0, 0 };
        var shift = new MerchShift(tour, 77);
        shift.Tick(60);
        var record = shift.Line.Single(f => f.order[0] == 1);
        for (int i = 0; i < 3; i++) Assert.That(shift.Drop(record, 1));
        Assert.That(shift.AcceptTrade(record), Is.False);
        shift.Unpack(record);
        Assert.That(shift.Drop(record, 0));
        foreach (var buyer in shift.Line.ToArray()) Assert.That(shift.Drop(buyer, 1));
        Assert.That(shift.Finished);
        Assert.That(shift.Served, Is.EqualTo(4));
    }

    [Test] public void FiveFansKeepSeparateClocksAndShowQualityAffectsTheTill()
    {
        var tour = Fresh();
        tour.pos = tour.nodes.First(n => n.type == "show").id;
        tour.phase = "result";
        tour.recap = new ShowRecap { notes = 40, hits = 0, crowd = 0, pay = -30 };
        tour.mods.Add("line");
        var bad = new MerchShift(tour, 10);
        Assert.That(bad.Line.Count, Is.EqualTo(1));
        var first = bad.Line.Single();
        bad.Tick(20);
        Assert.That(bad.Line.Count, Is.EqualTo(5));
        Assert.That(bad.Line.Select(f => f.portrait).Distinct().Count(), Is.EqualTo(5));
        Assert.That(first.seconds, Is.EqualTo(bad.Limit - 20).Within(.001));
        Assert.That(bad.Line[1].seconds, Is.GreaterThan(first.seconds));
        var third = bad.Line[2];
        third.order = new[] { 0, 1, 0, 0 };
        float seconds = third.seconds;
        Assert.That(bad.Drop(third, 2), Is.False);
        Assert.That(third.seconds, Is.EqualTo(seconds - 5));
        Assert.That(first.seconds, Is.EqualTo(bad.Limit - 20).Within(.001));
        bad.Tick(first.seconds);
        Assert.That(bad.Line.Contains(first), Is.False);
        Assert.That(bad.Line, Is.Not.Empty);
        tour.recap = new ShowRecap { notes = 40, hits = 40, crowd = 100, pay = 120 };
        int tips = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            var good = new MerchShift(tour, seed);
            Assert.That(good.Limit, Is.GreaterThan(bad.Limit));
            Assert.That(good.Discount, Is.LessThan(bad.Discount));
            Assert.That(good.TipChance, Is.GreaterThan(bad.TipChance));
            var buyer = good.Line.Single();
            int i = System.Array.IndexOf(buyer.order, 1);
            Assert.That(good.Drop(buyer, i));
            Assert.That(good.Revenue, Is.EqualTo(Merch.Goods[i].value + good.Tips));
            tips += good.Tips;
        }
        Assert.That(tips, Is.GreaterThan(0));
    }

    [Test] public void BreakageSparePartsLessonsAndLegacySavesRespectRoles()
    {
        var tour = Fresh(); var player = tour.crew[0];
        var bass = player.equipped;
        bass.condition = 1;
        tour.pos = tour.nodes.First(n => n.type == "show").id; tour.phase = "stop";
        Assert.That(rules.Settle(tour, 88, 32, 40, tour.tracks[0]));
        Assert.That(tour.Performers.Contains(player), Is.False);
        Assert.That(tour.recap.damage, Does.Contain("snapped a string"));
        var loaded = JsonUtility.FromJson<Tour>(JsonUtility.ToJson(tour)); Checkpoint.UpgradeMembers(loaded);
        Assert.That(loaded.crew[0].Ready, Is.False);
        tour.cargo.Add("repair"); int cash = tour.cash;
        Assert.That(rules.Service(tour, bass, false));
        Assert.That(tour.cash, Is.EqualTo(cash)); Assert.That(player.Ready);
        Assert.That(tour.cargo, Does.Not.Contain("repair"));
        var stop = tour.nodes.First(n => n.type == "event");
        tour.recap = null; tour.pos = stop.id; tour.phase = "stop"; stop.encounter = "demo";
        var lesson = rules.Event(tour).choices.First(c => c.id.StartsWith("train-0-"));
        string role = lesson.id.Split('-')[2];
        Assert.That(rules.BuySpare(tour, role));
        Assert.That(rules.Equip(tour, player, tour.spares[0]), Is.False);
        Assert.That(rules.Choose(tour, lesson.id));
        Assert.That(rules.Equip(tour, player, tour.spares[0]));
        Assert.That(player.role, Is.EqualTo(role)); Assert.That(tour.spares, Does.Contain(bass));
        player.learned = null; player.equipped = null; tour.mods = null; tour.spares = null;
        Checkpoint.UpgradeMembers(tour);
        Assert.That(player.Ready); Assert.That(player.equipped.role, Is.EqualTo(role));
    }

    [Test] public void SpareAutomaticallyReplacesBrokenGearAndLegendsEarnTheirBonuses()
    {
        var tour = Fresh();
        tour.phase = "stop"; tour.pos = tour.nodes.First(n => n.type == "show").id;
        var spare = new InstrumentItem { role = "Bass", condition = 99, tune = 50, look = 50 };
        tour.spares.Add(spare); tour.crew[0].equipped.condition = 1;
        var control = JsonUtility.FromJson<Tour>(JsonUtility.ToJson(tour));
        tour.crew[0].legend = "closer"; tour.crew[1].legend = "draw";
        Assert.That(rules.Settle(tour, 95, 40, 40, tour.tracks[0]));
        Assert.That(rules.Settle(control, 95, 40, 40, control.tracks[0]));
        Assert.That(tour.crew[0].equipped, Is.SameAs(spare));
        Assert.That(tour.spares.Single().condition, Is.Zero);
        Assert.That(tour.recap.pay, Is.GreaterThan(control.recap.pay));
        Assert.That(tour.recap.fans, Is.GreaterThan(control.recap.fans));
    }

    [Test] public void DifficultyRaisesRequestsAndStickerAddsARedraw()
    {
        var tour = Fresh("starter"); var track = rules.Selected(tour);
        tour.pos = tour.nodes.First(n => n.type == "show").id;
        rules.Current(tour).dislikes.Clear();
        var easy = new CrowdSession(rules, tour, track, false);
        tour.crew[0].styles.Clear(); tour.crew[0].styles.Add("folk");
        int clash = CrowdSession.Level(tour, track);
        Assert.That(clash, Is.GreaterThan(easy.Difficulty));
        tour.pos = tour.nodes.Last().id;
        var hard = new CrowdSession(rules, tour, track, false);
        Assert.That(hard.Difficulty, Is.GreaterThan(clash));
        Assert.That(hard.Groups.Max(g => g.request), Is.GreaterThan(easy.Groups.Max(g => g.request)));
        Assert.That(hard.Decay, Is.GreaterThan(easy.Decay));
        Assert.That(Garage.Install(tour, "beat"));
        var helped = new CrowdSession(rules, tour, track, false);
        Assert.That(helped.Redraws, Is.EqualTo(hard.Redraws + 1));
    }
}
