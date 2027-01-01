using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LastExit
{
    public sealed partial class TourRules
    {
        public readonly Catalog Data;
        private readonly System.Random random;
        public TourRules(Catalog data, int seed = -1) { Data = data; random = seed < 0 ? new System.Random() : new System.Random(seed); }
        public List<T> Shuffle<T>(IEnumerable<T> source) => source.OrderBy(_ => random.Next()).ToList();
        internal bool Chance(int percent) => random.Next(100) < percent;
        public T Pick<T>(IEnumerable<T> source) { var items = source.ToList(); return items[random.Next(items.Count)]; }
        public Musician Member(int index, string genre)
        {
            var source = Data.members[index];
            return new Musician { name = source.name, role = source.role, portrait = index, genre = genre,
                learned = new List<string> { source.role }, equipped = RollInstrument(source.role),
                styles = new List<string> { genre }, talent = source.talent, stamina = source.stamina,
                maxStamina = source.stamina, charisma = source.charisma, items = new List<string> { Musician.Instrument(source.role) } };
        }
        public Musician CreateMainCharacter(string name, int portrait, string genre, string role)
        {
            if (string.IsNullOrWhiteSpace(name) || portrait < 0 || portrait >= Data.members.Length ||
                !Data.genres.Any(g => g.id == genre) || !Data.members.Any(m => m.role == role))
                throw new ArgumentException("Choose a name, portrait, genre and band position for your main character.");
            return new Musician { name = name.Trim().Substring(0, Math.Min(24, name.Trim().Length)), portrait = portrait,
                learned = new List<string> { role }, equipped = RollInstrument(role),
                genre = genre, role = role, isPlayer = true, talent = 4, stamina = 5, maxStamina = 5, charisma = 3,
                styles = new List<string> { genre }, items = new List<string> { Musician.Instrument(role) } };
        }
        public List<Musician> StartingCandidates(Musician player) => Shuffle(Enumerable.Range(0, Data.members.Length))
            .Where(i => i != player.portrait && !string.Equals(Data.members[i].name, player.name, StringComparison.OrdinalIgnoreCase))
            .Take(3).Select(i => Member(i, Pick(Data.genres).id)).ToList();
        public float Trait(Musician m, Func<GenreData, float> value) => m.styles.Append(m.genre).Distinct().Sum(g => value(Data.Genre(g)));
        public LineupBonus Chemistry(Tour run)
        {
            var band = run.Performers.ToList();
            if (band.Count > 1 && band[0].styles.Any(g => band.All(m => m.styles.Contains(g))))
                return new LineupBonus { name = "In Sync", opening = 10 };
            var groups = band.GroupBy(m => m.genre).ToArray();
            if (groups.Length == 2 && groups[0].Count() == groups[1].Count())
                return new LineupBonus { name = "Genre Bender", hit = .6f };
            return new LineupBonus { name = "No lineup bonus" };
        }
        public Tour NewTour(string name, string country, string vehicle, string mode, string genre, string contract,
            Musician player = null, Musician bandmate = null, TourRoute route = null)
        {
            var run = CreateBand(name, country, vehicle, mode, genre, contract, player, bandmate);
            var selected = route ?? RouteOptions(country, 1)[0];
            if (selected.country != country) throw new ArgumentException("Choose a route in the selected country.");
            AssignRoute(run, selected);
            return run;
        }

        public Tour BookTour(string name, string country, string vehicle, string mode, string genre, string contract,
            Musician player = null, Musician bandmate = null)
        {
            var run = CreateBand(name, country, vehicle, mode, genre, contract, player, bandmate);
            run.phase = "route";
            run.routeOptions = RouteOptions(country);
            return run;
        }

        private Tour CreateBand(string name, string country, string vehicle, string mode, string genre, string contract,
            Musician player, Musician bandmate)
        {
            if (mode == "normal" && (player == null || !player.isPlayer || bandmate == null || bandmate.isPlayer ||
                string.Equals(player.name, bandmate.name, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Normal mode needs your main character and a selected bandmate.");
            var run = new Tour { name = string.IsNullOrWhiteSpace(name) ? "Dead Air Club" : name.Trim().Substring(0, Math.Min(32, name.Trim().Length)),
                country = country, vehicle = vehicle, mode = mode, contract = contract };
            run.capacity = Data.Vehicle(vehicle).seats;
            Array.Fill(run.merch, Data.Vehicle(vehicle).StartingStock);
            if (mode == "normal")
                run.crew.AddRange(new[] { Clone(player), Clone(bandmate) });
            else foreach (int id in Shuffle(Enumerable.Range(0, Data.members.Length)).Take(3))
            {
                run.crew.Add(Member(id, genre));
            }
            foreach (var m in run.crew) GrantSong(run, m);
            run.cards.Add("ballad");
            if (mode == "starter") run.cards.AddRange(new[] { "shield", "chant" });
            return run;
        }
        private static Musician Clone(Musician m) => JsonUtility.FromJson<Musician>(JsonUtility.ToJson(m));
        public List<TourRoute> RouteOptions(string country, int leg = 1) => new TourPlanner(Data, random).Options(country, leg);
        public List<Stop> Route(string country, int leg) => Pick(RouteOptions(country, leg)).nodes;
        private static void AssignRoute(Tour r, TourRoute route)
        {
            r.nodes = JsonUtility.FromJson<TourRoute>(JsonUtility.ToJson(route)).nodes;
            foreach (var node in r.nodes) if (string.IsNullOrWhiteSpace(node.candidate?.name)) node.candidate = null;
            r.routeName = route.name; r.mapLayoutVersion = 1; r.mapOpened = false;
            r.pos = 0; r.path = new List<int> { 0 }; r.stockBought.Clear(); r.phase = "map";
        }
        public bool ChooseRoute(Tour r, string id)
        {
            if (r.phase != "route" || r.routeOptions == null) return false;
            var route = r.routeOptions.FirstOrDefault(p => p.id == id && p.country == r.country);
            if (route == null) return false;
            bool opened = r.mapOpened; AssignRoute(r, route); r.mapOpened = opened; r.routeOptions = null; return true;
        }
        public Stop Current(Tour r) => r.nodes[r.pos];
        public TrackData Selected(Tour r) => Data.Track(r.tracks.Contains(r.showTrack) ? r.showTrack : r.tracks[0]);
        public TrackData MemberSong(Tour r, Musician m) => Data.tracks.FirstOrDefault(t => t.genre == m.genre && !r.tracks.Contains(t.id)) ??
            Data.tracks.First(t => t.genre == m.genre);
        public string GrantSong(Tour r, Musician m)
        { var song = MemberSong(r, m); if (!r.tracks.Contains(song.id)) r.tracks.Add(song.id); return song.title; }
        public Taste Venue(Tour r, TrackData song)
        {
            if (Current(r).likes.Contains(song.genre)) return new Taste { name = "Local favorite", cash = 1.25f, fans = 1.5f, opening = 8 };
            if (Current(r).dislikes.Contains(song.genre)) return new Taste { name = "Tough room", cash = .85f, fans = .75f, opening = -6 };
            return new Taste { name = "Open-minded crowd" };
        }
        public ContractData Terms(Tour r)
        {
            var source = Data.contracts.First(c => c.id == r.contract); int level = Math.Min(r.legNumber - 1, 6);
            return new ContractData { name = source.name, cash = source.cash + level * 20, fans = source.fans + level * 8,
                reward = source.reward + level * 50, crowd = source.crowd + level * 2, accuracy = source.accuracy + level * 2,
                drummer = source.drummer, strings = source.strings };
        }
        public Trip TravelCost(Tour r, Stop dest)
        {
            var n = Current(r);
            int miles = Mathf.RoundToInt(Vector2.Distance(new Vector2(n.x, n.y), new Vector2(dest.x, dest.y)) *
                (r.country == "CA" ? 3.45f : 3.05f) / 5) * 5;
            if (n.latitude != 0 && dest.latitude != 0) miles = TourPlanner.Miles(n, dest);
            float hours = (float)miles / Speed(r);
            return new Trip { miles = miles, hours = hours, fatigue = hours >= 7 && r.vehicle != "rv" ? 2 : 1,
                cost = Math.Max(1, Mathf.CeilToInt((float)miles / Mpg(r) * 3.45f * (r.vehicle == "hybrid" ? .8f : 1f)) - (r.cargo.Contains("fuel") ? 35 : 0)) };
        }
        public List<Goal> Goals(Tour r, int fuel = 0)
        {
            var t = Terms(r);
            var goals = new List<Goal> { new Goal { name = "Cash after fuel", value = Math.Max(0, r.cash - fuel), target = t.cash },
                new Goal { name = "Fans this leg", value = r.fans - r.fansAtEntry, target = t.fans } };
            if (t.drummer) goals.Add(new Goal { name = "Drummer", value = r.Performers.Any(m => m.role == "Drums") ? 1 : 0, target = 1 });
            if (t.strings) goals.Add(new Goal { name = "Fresh strings", value = r.cargo.Contains("strings") ? 1 : 0, target = 1 });
            return goals;
        }
        public bool CanTravel(Tour r, int id) => r.phase == "map" && Current(r).links.Contains(id) &&
            (r.nodes[id].type != "final" || Goals(r, TravelCost(r, r.nodes[id]).cost).All(g => g.Met));
        public bool Arrive(Tour r, int id)
        {
            if (!CanTravel(r, id)) return false;
            var trip = TravelCost(r, r.nodes[id]); r.cash -= trip.cost; r.miles += trip.miles;
            r.cargo.Remove("fuel");
            if (r.vehicle == "bus")
                foreach (string idToPrint in new[] { "stickers", "shirts", "posters" })
                    r.merch[Merch.Index(idToPrint)]++;
            foreach (var m in r.crew) m.stamina = Math.Max(0, m.stamina - trip.fatigue - (trip.hours >= 7 ? (int)Trait(m, g => g.longDrive) : 0));
            r.pos = id; r.path.Add(id); r.stockBought.Clear();
            r.phase = r.crew.Any(m => m.home == id) ? "homecoming" : "stop";
            var stop = Current(r);
            if (stop.type == "event" && (stop.encounter == "hitch" || stop.encounter == "session")) Candidate(r);
            if (stop.type == "event" && (stop.encounter == "flat" || stop.encounter == "lost") && r.Performers.Any() && random.Next(100) < 35)
            {
                var victim = Pick(r.Performers);
                stop.damage = Wear(r, victim, 100);
            }
            if (r.cash <= 0) Result(r, "Out of tour money", "The drive emptied the fuel fund.");
            return true;
        }
        public void Result(Tour r, string title, string body)
        { r.resultTitle = title; r.resultBody = body; r.phase = r.cash <= 0 ? "lost" : "result"; }
        public void Recover(Tour r, int amount) { foreach (var m in r.crew) m.stamina = Math.Min(m.maxStamina, m.stamina + amount); }
        public bool Use(Tour r, string id)
        {
            if (!(id == "coffee" || id == "snacks") || !r.cargo.Remove(id)) return false;
            Recover(r, id == "coffee" ? 2 : 1); return true;
        }
        public const int SongPrice = 45;
        public bool CanBuy(Tour r, string id) => PurchaseBlock(r, id) == null;
        public string PurchaseBlock(Tour r, string id, int quantity = 1)
        {
            var p = Data.products.FirstOrDefault(v => v.id == id);
            if (p == null) return "Unavailable";
            if (Merch.Index(id) >= 0)
            {
                if (quantity != 1 && quantity != 5 && quantity != 10) return "Invalid quantity";
                int total = p.price * quantity;
                return r.cash < total ? "Short $" + (total - r.cash) : null;
            }
            if (quantity != 1) return "Invalid quantity";
            if (r.stockBought.Contains(id)) return "Purchased";
            if (id == "seats")
            {
                if (r.capacity >= 6) return "Max seats";
            }
            else if (id == "shield" || id == "chant")
            {
                if (r.cards.Contains(id)) return "Owned";
            }
            else
            {
                if (id == "strings" && r.cargo.Contains(id)) return "Equipped";
                if (r.cargo.Count >= Cargo(r)) return "Trunk full";
            }
            return r.cash < p.price ? "Short $" + (p.price - r.cash) : null;
        }
        public bool Buy(Tour r, string id, int quantity = 1)
        {
            if (r.phase != "stop" || Current(r).type != "shop" ||
                !Data.shops.First(s => s.id == Current(r).shop).items.Contains(id) || PurchaseBlock(r, id, quantity) != null) return false;
            r.cash -= Data.Product(id).price * quantity;
            int merch = Merch.Index(id);
            if (merch >= 0) r.merch[merch] += quantity;
            else
            {
                r.stockBought.Add(id);
                if (id == "seats") r.capacity++; else if (id == "shield" || id == "chant") r.cards.Add(id); else r.cargo.Add(id);
            }
            if (r.cash <= 0) Result(r, "Out of tour money", "The last purchase emptied your fund.");
            return true;
        }
        public bool BuySong(Tour r, string id)
        {
            if (r.phase != "stop" || Current(r).type != "shop" || Current(r).shop != "music" ||
                !Current(r).songStock.Contains(id) || r.tracks.Contains(id) || r.cash < SongPrice) return false;
            r.cash -= SongPrice; r.tracks.Add(id);
            if (r.cash <= 0) Result(r, "Out of tour money", "The sheet music took the remaining cash.");
            return true;
        }
        public Musician Candidate(Tour r)
        {
            var n = Current(r);
            if (!string.IsNullOrWhiteSpace(n.candidate?.name)) return r.crew.Any(m => string.Equals(m.name, n.candidate.name, StringComparison.OrdinalIgnoreCase)) ? null : n.candidate;
            for (int i = 0; i < Data.members.Length; i++)
            {
                var m = Member((n.recruit + i) % Data.members.Length, n.recruitGenre);
                if (r.crew.All(old => !string.Equals(old.name, m.name, StringComparison.OrdinalIgnoreCase))) {
                    if (random.Next(100) < 16)
                    {
                        m.legend = random.Next(2) == 0 ? "draw" : "closer";
                        m.talent += 2; m.charisma += 2; m.stamina = m.maxStamina += 2;
                    }
                    n.candidate = m; return m;
                }
            }
            return null;
        }
        public bool CanPartWays(Tour r, Musician m) => r.crew.Contains(m) && !m.isPlayer &&
            r.crew.Count > 1 && (r.crew.All(v => v.injuredShows <= 0) || r.Performers.Any(other => other != m && other.home < 0)) &&
            !(r.recap?.Pending == true && (r.recap.kind == "fight" || r.recap.kind == "leave")) &&
            (r.phase == "map" || r.phase == "route" || r.phase == "stop" || r.phase == "result" || r.phase == "warmup" || r.phase == "homecoming");
        public bool PartWays(Tour r, Musician m)
        {
            if (!CanPartWays(r, m)) return false;
            r.crew.Remove(m);
            if (r.phase == "homecoming" && !r.crew.Any(v => v.home == r.pos)) r.phase = "stop";
            return true;
        }
        public bool CanRecruit(Tour r) => r.phase == "stop" && Current(r).type == "event" &&
            (Current(r).encounter == "hitch" || Current(r).encounter == "session") && HomeNode(r) >= 0 && Candidate(r) != null;
        public bool ReplaceWithCandidate(Tour r, Musician departing)
        {
            if (!CanRecruit(r) || !CanPartWays(r, departing)) return false;
            int index = r.crew.IndexOf(departing);
            r.crew.RemoveAt(index);
            if (Choose(r, "recruit")) { r.resultBody = departing.name + " left with their personal gear. " + r.resultBody; return true; }
            r.crew.Insert(index, departing); return false;
        }
        public TrackData Demo(Tour r)
        {
            int first = Array.FindIndex(Data.tracks, t => t.id == Current(r).songReward);
            return Enumerable.Range(0, Data.tracks.Length).Select(i => Data.tracks[(Math.Max(first, 0) + i) % Data.tracks.Length])
                .FirstOrDefault(t => !r.tracks.Contains(t.id));
        }
        public int HomeNode(Tour r)
        {
            var links = Current(r).links;
            return links.Count == 0 ? -1 : r.nodes[links[0]].links.DefaultIfEmpty(links[0]).First();
        }
        public Encounter Event(Tour r)
        {
            var n = Current(r); var e = new Encounter(); var demo = Demo(r);
            switch (n.encounter)
            {
                case "scene":
                    var g = Data.Genre(n.sceneGenre); int matches = r.Performers.Count(m => m.styles.Contains(g.id));
                    int pay = matches > 0 ? 40 + 12 * matches : 22;
                    e.title = g.venue; e.body = g.offer;
                    e.choices.Add(new EventOption("guest", $"Play the slot · +$"+pay+" · -"+(matches > 0 ? 1 : 2)+" stamina", r.Performers.Any()));
                    for (int i = 0; i < r.crew.Count; i++) if (!r.crew[i].styles.Contains(g.id))
                        e.choices.Add(new EventOption("lesson-" + i, "Teach " + r.crew[i].name + " " + g.name + " · $18", r.cash >= 18));
                    if (demo != null) e.choices.Add(new EventOption("demo", "Learn " + demo.title + " · free"));
                    e.choices.Add(new EventOption("pass", "Skip the booking")); break;
                case "demo":
                    e.title = "Homemade demos"; e.body = demo == null ? "You know every song in this box." : "A songwriter offers " + demo.title + ".";
                    if (demo != null) e.choices.Add(new EventOption("demo", "Take the sheet music")); e.choices.Add(new EventOption("pass", "Leave it")); break;
                case "hitch": case "session":
                    var guest = Candidate(r); e.title = n.encounter == "hitch" ? "Thumb out" : "The opening act";
                    e.body = guest == null ? "The local musicians trade tour stories." :
                        $"{guest.name} plays {Data.Genre(guest.genre).name} {guest.role.ToLower()} and brings {MemberSong(r, guest).title}.";
                    e.choices.Add(new EventOption("recruit", r.crew.Count < r.capacity ? "Invite them along" : "Fit another seat · $45",
                        guest != null && r.crew.Count < 6 && HomeNode(r) >= 0 && (r.crew.Count < r.capacity || r.cash >= 45)));
                    e.choices.Add(new EventOption("pass", "Trade numbers")); break;
                case "flat":
                    e.title = "Flat on the shoulder"; e.body = "A tow truck pulls in behind your stricken van.";
                    e.choices.Add(new EventOption("spare", "Fit a spare", r.cargo.Contains("tire")));
                    e.choices.Add(new EventOption("tow", "Roadside service · $48")); e.choices.Add(new EventOption("patch", "Patch it · -2 stamina")); break;
                case "merch":
                    e.title = "Bootleg merch table";
                    e.body = r.merch.Sum() == 0 ? "The shop throws in a sample box if you work the table." : "Bring your stock and keep what you sell.";
                    e.choices.Add(new EventOption("sell", "Work the table · -1 stamina", Merch.CanOpen(r, n)));
                    e.choices.Add(new EventOption("rest", "Rest · +2 stamina")); break;
                case "seat":
                    e.title = "The salvage yard"; e.body = "A mechanic has a folding bench for the van.";
                    e.choices.Add(new EventOption("bench", "Fit a bench · $35", r.capacity < 6 && r.cash >= 35));
                    e.choices.Add(new EventOption("rest", "Take a breather · +2 stamina")); break;
                default:
                    e.title = "Wrong turn"; e.body = "A locked gate leaves a toll road or a long detour.";
                    e.choices.Add(new EventOption("toll", "Take the toll road · $26"));
                    e.choices.Add(new EventOption("patch", "Double back · -2 stamina")); break;
            }
            if ((n.encounter == "demo" || n.encounter == "scene") && !r.cards.Contains("dive"))
                e.choices.Add(new EventOption("dive", "Learn Stage Dive · +6 to all groups once per show"));
            if (n.encounter == "demo" || n.encounter == "scene" || n.encounter == "seat")
            {
                int i = Giveaway(n);
                var pack = Merch.Goods[i];
                e.choices.Insert(e.choices.Count - 1, new EventOption("stock", $"Take the spare {pack.name.ToLowerInvariant()}s ×{pack.giveaway}"));
            }
            if (n.encounter == "scene" || n.encounter == "demo" || n.encounter == "seat" || n.encounter == "flat" || n.encounter == "lost")
            {
                var damaged = r.crew.Select(m => m.equipped).Concat(r.spares).OrderBy(i => i.condition).First();
                if (damaged.condition < 100) e.choices.Add(new EventOption("fix", "Repair " + damaged.Name + " · free"));
                e.choices.Add(new EventOption("tool", "Take a repair kit", r.cargo.Count < Cargo(r)));
                for (int i = 0; i < r.crew.Count; i++)
                {
                    var m = r.crew[i];
                    var roles = Roles.Except(m.learned).ToArray();
                    if (roles.Length == 0) continue;
                    string role = roles[(n.id + n.story + i) % roles.Length];
                    e.choices.Add(new EventOption($"train-{i}-{role}", $"Teach {m.name} {role} · free"));
                }
            }
            return e;
        }
        private static int Giveaway(Stop n) => (n.recruit + n.story + n.id) % Merch.Goods.Length;
        public bool Choose(Tour r, string id)
        {
            if (r.phase != "stop" || Current(r).type != "event" || !Event(r).choices.Any(c => c.id == id && c.enabled)) return false;
            var n = Current(r); string body = "You leave the stop behind.";
            if (id.StartsWith("train-"))
            {
                var fields = id.Split('-');
                var student = r.crew[int.Parse(fields[1])];
                student.learned.Add(fields[2]);
                body = student.name + " learned " + fields[2] + ". Equip a matching instrument in Band & gear.";
            }
            else if (id.StartsWith("lesson-"))
            {
                var m = r.crew[int.Parse(id.Substring(7))]; m.styles.Add(n.sceneGenre); r.cash -= 18;
                body = m.name + " learned " + Data.Genre(n.sceneGenre).name + ". Perks and drawbacks stack.";
            }
            else switch (id)
            {
                case "dive": r.cards.Add("dive"); body = "Stage Dive added to your show cards."; break;
                case "tool": r.cargo.Add("repair"); body = "Packed a repair kit for the next breakdown."; break;
                case "fix":
                    var damaged = r.crew.Select(m => m.equipped).Concat(r.spares).OrderBy(i => i.condition).First();
                    damaged.condition = 100; body = damaged.Name + " restored to full condition."; break;
                case "demo": var song = Demo(r); r.tracks.Add(song.id); body = "You learned " + song.title + "."; break;
                case "guest":
                    int matches = r.Performers.Count(m => m.styles.Contains(n.sceneGenre));
                    int pay = matches > 0 ? 40 + 12 * matches : 22; r.cash += pay; r.fans += 8;
                    foreach (var m in r.Performers) m.stamina = Math.Max(0, m.stamina - (matches > 0 ? 1 : 2));
                    body = $"The slot paid $"+pay+" and won 8 fans."; break;
                case "recruit":
                    var guest = Candidate(r); if (r.crew.Count == r.capacity) { r.capacity++; r.cash -= 45; }
                    guest.home = HomeNode(r); r.crew.Add(guest);
                    body = guest.name + " joined and brought " + GrantSong(r, guest) + ". Their hometown is " + r.nodes[guest.home].city + "."; break;
                case "spare": r.cargo.Remove("tire"); body = "The spare is on."; break;
                case "tow": r.cash -= 48; body = "Roadside service cost $48."; break;
                case "patch": foreach (var m in r.crew) m.stamina = Math.Max(0, m.stamina - 2); body = "Everyone lost 2 stamina."; break;
                case "sell": return false; // Only a completed merch shift can settle sales.
                case "stock":
                    int i = Giveaway(n); var pack = Merch.Goods[i];
                    r.merch[i] += pack.giveaway;
                    body = $"You packed {pack.giveaway} {pack.name.ToLowerInvariant()}s for the next merch table."; break;
                case "rest": Recover(r, 2); body = "Everyone recovered 2 stamina."; break;
                case "bench": r.cash -= 35; r.capacity++; body = "The lineup now has " + r.capacity + " seats."; break;
                case "toll": r.cash -= 26; body = "The toll road cost $26."; break;
            }
            Result(r, "Back on the bill", body); return true;
        }
        public bool Homecoming(Tour r, bool keep)
        {
            if (r.phase != "homecoming" || (keep && r.cash < 40)) return false;
            var m = r.crew.FirstOrDefault(v => v.home == r.pos && !v.isPlayer); if (m == null) return false;
            if (keep) { r.cash -= 40; m.home = -1; } else r.crew.Remove(m);
            r.phase = r.crew.Any(v => v.home == r.pos) ? "homecoming" : "stop";
            if (r.cash <= 0 || r.crew.Count == 0) { r.phase = "lost"; r.resultTitle = "End of the road"; r.resultBody = "The band cannot continue this tour."; }
            return true;
        }
        public bool AtDesk(Tour r) => r.phase == "map" && Current(r).links.Any(id => r.nodes[id].type == "final");
        public bool Hire(Tour r, int replace = -1)
        {
            if (!AtDesk(r) || r.cash <= 65 || r.crew.Any(m => m.role == "Drums")) return false;
            var source = Data.members.FirstOrDefault(m => m.role == "Drums" && r.crew.All(old => old.name != m.name));
            if (source == null || (r.crew.Count == 6 && (replace < 0 || replace >= 6 || r.crew[replace].isPlayer))) return false;
            var guest = Member(source.id, Current(r).recruitGenre);
            if (r.crew.Count == 6) r.crew[replace] = guest; else r.crew.Add(guest);
            r.capacity = Math.Max(r.capacity, r.crew.Count); r.cash -= 65; GrantSong(r, guest); return true;
        }
        public bool SupplyStrings(Tour r, int replace = -1)
        {
            if (!AtDesk(r) || r.cash <= 36 || r.cargo.Contains("strings")) return false;
            if (r.cargo.Count == Cargo(r))
            { if (replace < 0 || replace >= r.cargo.Count) return false; r.cargo[replace] = "strings"; }
            else r.cargo.Add("strings");
            r.cash -= 36; return true;
        }
        public bool Settle(Tour r, CrowdSession show)
        {
            if (show.Practice || !show.Finished) return false;
            return Settle(r, show.Crowd, show.Met, CrowdSession.Rounds, show.Track.id, show);
        }
        public bool Settle(Tour r, float crowd, int hits, int notes, string track) =>
            Settle(r, crowd, hits, notes, track, null);

        // Preserve the existing score fraction in checkpoints, including old rhythm recaps.
        private bool Settle(Tour r, float crowd, int hits, int notes, string track, CrowdSession show)
        {
            bool warmup = r.phase == "warmup", final = !warmup && Current(r).type == "final";
            if ((!warmup && (r.phase != "stop" || (Current(r).type != "show" && !final))) || !r.tracks.Contains(track) || notes < 1) return false;
            var t = Terms(r); bool good = crowd >= (final ? t.crowd : 35) && hits >= Math.Ceiling(notes * (final ? t.accuracy : 30) / 100d);
            var taste = Venue(r, Data.Track(track));
            var played = r.Performers.ToArray();
            if (played.Length == 0) return false;
            float basePay = warmup ? 35 + crowd * .35f : 65 + crowd * .8f + played.Sum(m => m.charisma) * 2;
            int pay = good ? Mathf.RoundToInt((basePay + played.Sum(m => Trait(m, g => g.fee))) * taste.cash) : -30;
            int fans = good ? Mathf.RoundToInt((8 + 16f * hits / notes + crowd * .1f) * taste.fans) : 0;
            if (good)
            {
                pay = Mathf.RoundToInt(pay * (1 + .20f * played.Count(m => m.legend == "closer") + (r.mods.Contains("door") ? .1f : 0)));
                fans = Mathf.RoundToInt(fans * (1 + .25f * played.Count(m => m.legend == "draw")));
            }
            if (good && show != null) { pay += show.ExtraPay; fans += show.ExtraFans; }
            r.cash += pay; r.earnings += Math.Max(0, pay); r.fans += fans; r.shows++;
            var recap = r.recap = new ShowRecap { track = track, hits = hits, notes = notes, crowd = Mathf.RoundToInt(crowd),
                pay = pay, fans = fans, warmup = warmup };
            if (show != null)
            {
                recap.performance = true;
                if (good)
                {
                    recap.tipBoost = show.TipBoost;
                    recap.crowdRewards = string.Join("   /   ", show.Groups.Where(g => g.Won).Select(g => g.name + " " + g.reward));
                }
            }
            string unit = show == null ? "notes" : "rounds";
            Result(r, "", $"Door pay ${pay} · {fans} new fans. {hits}/{notes} {unit}. {taste.name}.");
            WriteReview(r, recap, good);
            if (!final) Backstage(r, recap, played, good);
            foreach (var m in played) recap.damage += Wear(r, m, random.Next(8, 17));
            foreach (var m in r.crew)
            {
                if (m.injuredShows > 0) m.injuredShows--;
                m.stamina = Math.Min(m.maxStamina, m.stamina + (good ? 2 : 1) + (int)Trait(m, g => g.recovery));
            }
            if (final)
            {
                r.phase = good && r.cash > 0 ? "encore" : "lost";
                if (r.phase == "encore") { recap.bonus = t.reward; r.cash += t.reward; r.earnings += t.reward; r.resultBody += " Headliner bonus $" + t.reward + "."; }
            }
            return true;
        }
        public bool International(Tour r, string contract)
        {
            if (r.phase != "encore" || !Data.contracts.Any(c => c.id == contract)) return false;
            r.country = r.country == "US" ? "CA" : "US"; r.legNumber++; r.contract = contract;
            r.routeOptions = RouteOptions(r.country, r.legNumber); r.mapOpened = false;
            r.fansAtEntry = r.fans; r.phase = "route";
            foreach (var m in r.crew) m.home = -1;
            return true;
        }
    }
}
