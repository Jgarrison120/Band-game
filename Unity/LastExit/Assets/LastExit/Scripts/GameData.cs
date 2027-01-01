using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace LastExit
{
    [Serializable] public sealed class VehicleData
    {
        public string id, name, perk, ability;
        public int mpg, speed, trunk, seats;
        public int StartingStock => trunk * 5 / 3;
    }
    [Serializable] public sealed class PlaceData { public string city, region, abbr; public float x, y; }
    [Serializable] public sealed class LayerData { public PlaceData[] places; }
    [Serializable] public sealed class CountryData { public string id, name, ends, outline; public LayerData[] layers, extendedLayers; }
    [Serializable] public sealed class GenreData
    {
        public string id, name, perk, drawback, venue, offer;
        public float fee, recovery, hit, miss, perfect, ordinary, longDrive;
    }
    [Serializable] public sealed class MemberData { public int id, talent, stamina, charisma; public string name, role; }
    [Serializable] public sealed class ContractData { public string id, name; public int cash, fans, reward, crowd, accuracy; public bool drummer, strings; }
    [Serializable] public sealed class ProductData { public string id, name, detail; public int price; }
    [Serializable] public sealed class ShopData { public string id, name; public string[] items; }
    [Serializable] public sealed class TrackData { public string id, title, genre, resource; public float bpm, duration; public double[] beats; }
    [Serializable] public sealed class Catalog
    {
        public VehicleData[] vehicles;
        public CountryData[] countries;
        public GenreData[] genres;
        public MemberData[] members;
        public ContractData[] contracts;
        public ProductData[] products;
        public ShopData[] shops;
        public TrackData[] tracks;
        public static Catalog Load()
        {
            var data = JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("LastExit/Catalog").text);
            data.shops = data.shops.Append(new ShopData { id = "press", name = "The Press",
                items = Merch.Goods.Select(g => g.id).ToArray() }).ToArray();
            data.products = data.products.Append(new ProductData { id = "repair", name = "Repair kit", price = 18,
                detail = "Restores one instrument to full condition. Use in Instruments." }).Concat(Merch.Goods.Select(g => g.Product)).ToArray();
            return data;
        }
        public VehicleData Vehicle(string id) => vehicles.First(v => v.id == id);
        public CountryData Country(string id) => countries.First(v => v.id == id);
        public GenreData Genre(string id) => genres.First(v => v.id == id);
        public TrackData Track(string id) => tracks.First(v => v.id == id);
        public ProductData Product(string id) => products.First(v => v.id == id);
    }
    [Serializable] public sealed class Musician
    {
        public string name, role, genre, legend;
        public List<string> learned = new List<string>();
        public InstrumentItem equipped;
        public bool Ready => injuredShows <= 0 && equipped != null && equipped.role == role && equipped.condition > 0 && learned.Contains(role);
        public string Status => injuredShows > 0 ? Recovery : Ready ? $"Stamina {stamina}/{maxStamina}" : "Out · needs instrument";
        public string Ability => legend == "draw" ? "LEGEND · +25% fans" : legend == "closer" ? "LEGEND · +20% door pay" : "";
        public bool isPlayer;
        public int portrait, talent, stamina, maxStamina, charisma, home = -1;
        public int injuredShows;
        public string Recovery => injuredShows == 1 ? "Out for 1 show" : $"Out for {injuredShows} shows";
        public List<string> styles = new List<string>();
        public List<string> items = new List<string>();
        public static string Instrument(string role) => role == "Vocals" ? "Microphone" : role == "Guitar" ? "Electric guitar" :
            role == "Bass" ? "Bass guitar" : role == "Drums" ? "Drum kit" : "Keyboard";
    }
    [Serializable] public sealed class Stop
    {
        public int id, depth, recruit, story;
        public bool merchDone;
        public string damage;
        public float x, y;
        public float latitude, longitude;
        public string city, region, abbr, type, shop, encounter, effect, sceneGenre, recruitGenre, songReward;
        public List<int> links = new List<int>();
        public List<string> likes, dislikes, songStock;
        public Musician candidate;
    }
    [Serializable] public sealed class Tour
    {
        public int version = 1, pos, cash = 350, capacity = 3, legNumber = 1, fans, fansAtEntry, miles, shows, earnings;
        public string name, country, vehicle, mode, contract, phase = "map", showTrack, resultTitle, resultBody;
        public string routeName;
        public int mapLayoutVersion;
        public bool mapOpened;
        public int merchRevenue;
        public List<string> mods = new List<string>();
        public List<InstrumentItem> spares = new List<InstrumentItem>();
        public List<TourRoute> routeOptions;
        public List<Musician> crew = new List<Musician>();
        public IEnumerable<Musician> Performers => crew.Where(m => m.Ready);
        public ShowRecap recap;
        public List<Stop> nodes = new List<Stop>();
        public List<int> path = new List<int> { 0 };
        public int[] merch = new int[Merch.Goods.Length];
        public List<string> tracks = new List<string>(), cargo = new List<string> { "snacks" },
            cards = new List<string>(), stockBought = new List<string>();
    }
    public sealed class Trip { public int miles, cost, fatigue; public float hours; }
    public sealed class Goal { public string name; public int value, target; public bool Met => value >= target; }
    public sealed class Taste
    {
        public string name;
        public float cash = 1, fans = 1, opening;
        public string Description => $"{name} · {cash:P0} door pay · {fans:P0} fan gains";
    }
    public sealed class LineupBonus { public string name; public float opening, hit; }
    public sealed class EventOption
    {
        public string id, label;
        public bool enabled;
        public EventOption(string id, string label, bool enabled = true) { this.id = id; this.label = label; this.enabled = enabled; }
    }
    public sealed class Encounter { public string title, body; public List<EventOption> choices = new List<EventOption>(); }

    public static class Checkpoint
    {
        public static string PathName => Path.Combine(Application.persistentDataPath, "tour.json");
        public static void Save(Tour run)
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            string temporary = PathName + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(run, true));
            if (File.Exists(PathName)) File.Replace(temporary, PathName, PathName + ".bak");
            else File.Move(temporary, PathName);
        }
        public static Tour Load(Catalog data)
        {
            foreach (string file in new[] { PathName, PathName + ".bak" })
            {
                try
                {
                    if (!File.Exists(file)) continue;
                    Tour run = JsonUtility.FromJson<Tour>(File.ReadAllText(file));
                    if (run == null || run.version != 1 || run.nodes == null ||
                        (run.phase == "route"
                            ? run.routeOptions == null || run.routeOptions.Count != 3 ||
                              run.routeOptions.Any(r => r.country != run.country || r.nodes == null || r.nodes.Count == 0)
                            : run.pos < 0 || run.pos >= run.nodes.Count) ||
                        run.crew == null || run.crew.Count == 0 || !data.countries.Any(c => c.id == run.country) ||
                        !data.vehicles.Any(v => v.id == run.vehicle) || run.tracks == null ||
                        run.tracks.Any(id => !data.tracks.Any(t => t.id == id))) continue;
                    UpgradeMembers(run);
                    return run;
                }
                catch (Exception error) { Debug.LogWarning("Checkpoint recovery: " + error.Message); }
            }
            return null;
        }
        public static void UpgradeMembers(Tour run)
        {
            run.mods ??= new List<string>();
            run.spares ??= new List<InstrumentItem>();
            run.spares.RemoveAll(i => string.IsNullOrEmpty(i?.role));
            if (run.vehicle == "van") run.capacity = Math.Max(4, run.capacity);
            Array.Resize(ref run.merch, Merch.Goods.Length);
            // Unity serializes null inline classes as empty objects; these are not recruitment offers.
            if (string.IsNullOrEmpty(run.recap?.track)) run.recap = null;
            foreach (var node in run.nodes) if (string.IsNullOrWhiteSpace(node.candidate?.name)) node.candidate = null;
            foreach (var m in run.crew.Concat(run.nodes.Where(n => n.candidate != null).Select(n => n.candidate)))
            {
                m.learned ??= new List<string>();
                if (!m.learned.Contains(m.role)) m.learned.Add(m.role);
                if (string.IsNullOrEmpty(m.equipped?.role))
                    m.equipped = new InstrumentItem { role = m.role, condition = 85, tune = 75, look = 70 };
                if (m.items == null || m.items.Count == 0) m.items = new List<string> { Musician.Instrument(m.role) };
                if (m.styles == null) m.styles = new List<string> { m.genre };
            }
            if (run.mode == "normal" && !run.crew.Any(m => m.isPlayer)) run.crew[0].isPlayer = true;
            foreach (var m in run.crew.Where(m => m.isPlayer)) m.home = -1;
        }
    }
}
