using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LastExit
{
    [Serializable]
    public sealed class InstrumentItem
    {
        public string role;
        public int tune, condition, look;
        public string Name => Musician.Instrument(role);
        public string Stats => $"Tune {tune}  /  Condition {condition}  /  Look {look}";
    }

    public static class Garage
    {
        public static readonly (string id, string label, int price)[] Parts = {
            ("wheels", "Alloys   /   +3 MPG", 55), ("spoiler", "Spoiler   /   +5 mph", 35),
            ("stereo", "Sound system   /   +5 opening crowd", 60), ("rack", "Carrier rack   /   +3 cargo", 65),
            ("beat", "On Beat sticker   /   +1 redraw per show", 40), ("line", "No Rush sticker   /   +8s per fan", 30),
            ("door", "Sold Out sticker   /   +10% door pay", 55), ("tip", "Big Spender sticker   /   +15% merch", 45)
        };
        public static bool Unlocked(string id) => id == "van" || PlayerPrefs.GetInt("LastExit.Ride." + id) == 1;
        public static void Record(Tour tour)
        {
            void Unlock(string id, bool earned)
            {
                if (earned && !Unlocked(id)) PlayerPrefs.SetInt("LastExit.Ride." + id, 1);
            }
            Unlock("wagon", tour.shows >= 3);
            Unlock("bus", tour.phase == "encore" || tour.phase == "won" || tour.legNumber > 1);
            Unlock("hybrid", tour.miles >= 1000);
            Unlock("pickup", tour.merchRevenue >= 150);
            Unlock("rv", tour.fans >= 100);
            PlayerPrefs.Save();
        }
        public static bool Install(Tour r, string id)
        {
            var part = Parts.FirstOrDefault(p => p.id == id);
            if (part.price <= 0 || r.cash <= part.price || r.mods.Contains(id)) return false;
            r.cash -= part.price;
            r.mods.Add(id);
            return true;
        }
    }

    public sealed partial class TourRules
    {
        public static readonly string[] Roles = { "Vocals", "Guitar", "Bass", "Drums", "Keys" };
        public int Cargo(Tour r) => Data.Vehicle(r.vehicle).trunk + (r.mods.Contains("rack") ? 3 : 0);
        public int Mpg(Tour r) => Data.Vehicle(r.vehicle).mpg + (r.mods.Contains("wheels") ? 3 : 0);
        public int Speed(Tour r) => Data.Vehicle(r.vehicle).speed + (r.mods.Contains("spoiler") ? 5 : 0);
        private InstrumentItem RollInstrument(string role) => new InstrumentItem {
            role = role, tune = random.Next(35, 101), condition = random.Next(55, 101), look = random.Next(25, 101)
        };
        public bool BuySpare(Tour r, string role)
        {
            if (!Roles.Contains(role) || r.cash <= 55 || r.spares.Count >= 6) return false;
            r.cash -= 55;
            r.spares.Add(RollInstrument(role));
            return true;
        }
        public bool Equip(Tour r, Musician m, InstrumentItem item)
        {
            if (!r.crew.Contains(m) || item == null || !m.learned.Contains(item.role) || item.condition <= 0 ||
                !r.spares.Remove(item)) return false;
            m.items.Remove(m.equipped.Name);
            r.spares.Add(m.equipped);
            m.equipped = item;
            m.role = item.role;
            m.items.Add(item.Name);
            return true;
        }
        public bool Service(Tour r, InstrumentItem item, bool tune)
        {
            if (!r.spares.Contains(item) && !r.crew.Any(m => m.equipped == item)) return false;
            if (tune)
            {
                if (item.tune >= 100 || r.cash <= 8) return false;
                item.tune = 100; r.cash -= 8;
            }
            else
            {
                if (item.condition >= 100) return false;
                if (!r.cargo.Remove("repair"))
                {
                    if (r.cash <= 25) return false;
                    r.cash -= 25;
                }
                item.condition = 100;
            }
            return true;
        }
        private string Wear(Tour r, Musician m, int amount)
        {
            var item = m.equipped;
            item.tune = Math.Max(0, item.tune - 12);
            item.condition = Math.Max(0, item.condition - amount);
            if (item.condition <= 25 && random.Next(3) == 0) item.condition = 0;
            if (item.condition > 0) return "";
            var spare = r.spares.FirstOrDefault(s => s.role == m.role && s.condition > 0);
            string problem = m.role == "Guitar" || m.role == "Bass" ? "snapped a string" : "broke down";
            return $"{m.name}’s {item.Name} {problem}. " + (Equip(r, m, spare) ? "Spare equipped. " : "Repair or replace it in Band & gear. ");
        }
        public bool MissFinale(Tour r, int id)
        {
            if (!AtDesk(r) || !Current(r).links.Contains(id) || r.nodes[id].type != "final") return false;
            var missing = Goals(r, TravelCost(r, r.nodes[id]).cost).Where(g => !g.Met)
                .Select(g => $"{g.name} {g.value}/{g.target}").ToArray();
            if (missing.Length == 0) return false;
            r.phase = "lost"; r.resultTitle = "Booking canceled";
            r.resultBody = "The promoter canceled the final show in " + r.nodes[id].city + ". Missing requirements — " + string.Join(" · ", missing);
            return true;
        }
    }
}
