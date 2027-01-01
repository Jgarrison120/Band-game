using System;
using System.Linq;

namespace LastExit
{
    public sealed class Merch
    {
        public readonly string id, name;
        public readonly int value, giveaway, cost;
        private Merch(string id, string name, int value, int giveaway, int cost)
        { this.id = id; this.name = name; this.value = value; this.giveaway = giveaway; this.cost = cost; }

        // Keep this order stable. Both the checkpoint counts and the artwork use these indices.
        public static readonly Merch[] Goods = {
            new Merch("records", "Record", 15, 3, 7),
            new Merch("stickers", "Sticker", 5, 9, 2),
            new Merch("shirts", "T-shirt", 20, 2, 10),
            new Merch("posters", "Poster", 10, 4, 4)
        };
        public ProductData Product => new ProductData { id = id, price = cost, name = name,
            detail = "Sell for $" + value + " each at the merch table." };
        public static int Index(string id) => Array.FindIndex(Goods, g => g.id == id);
        public static int Value(int[] counts) => Goods.Select((g, i) => counts[i] * g.value).Sum();
        public static string List(int[] counts) => string.Join("  +  ", Goods.Select((g, i) =>
            counts[i] == 0 ? null : (counts[i] == 1 ? g.name : g.name + " ×" + counts[i])).Where(s => s != null));

        public static bool Event(Stop stop) => stop.type == "event" && stop.encounter == "merch";
        public static bool CanOpen(Tour tour, Stop stop) => !stop.merchDone &&
            ((tour.phase == "stop" && Event(stop)) ||
             ((tour.phase == "result" || tour.phase == "encore" || tour.phase == "lost") &&
              tour.recap != null && !tour.recap.warmup && (stop.type == "show" || stop.type == "final") && tour.merch.Sum() > 0));
    }

    // Stock includes the shelf, the reserve and every unfinished bag. The checkpoint changes only at close.
    public sealed class MerchShift
    {
        public const int Customers = 5;
        public const int Patience = 25, Duration = 60, FacesPerGenre = 5;
        public enum Expression { Happy, Frustrated, Furious }
        private static readonly string[] Genres = { "country", "folk", "punk", "emo", "rock" };
        public float TimeLeft { get; private set; } = Duration;
        private readonly int[] portraitPool;
        private readonly float pace;
        private int lastPortrait = -1;
        public Expression Mood(Fan fan) => fan.seconds <= Limit / 10f + .0001f ? Expression.Furious :
            fan.seconds <= Limit / 2f + .0001f ? Expression.Frustrated : Expression.Happy;
        public sealed class Fan
        {
            public int number, portrait;
            public string Genre => Genres[portrait / FacesPerGenre];
            public int Column => portrait % FacesPerGenre;
            public int[] order = new int[4];
            public readonly int[] bag = new int[4];
            public bool Trade => Merch.Value(bag) == Merch.Value(order) && !order.SequenceEqual(bag);
            public float seconds;
        }
        public readonly System.Collections.Generic.List<Fan> Line = new System.Collections.Generic.List<Fan>();
        private float arrival;
        public int Arrived { get; private set; }
        public readonly int[] Stock, Table = new int[4];
        private readonly int extraSpace;
        public int Served { get; private set; }
        public int Lost { get; private set; }
        public int Revenue { get; private set; }
        public int Tips { get; private set; }
        public int LastSale { get; private set; }
        public int LastTip { get; private set; }
        public bool LastCall => TimeLeft <= 0;
        public bool Finished => settled || (LastCall && Line.Count == 0) || Stock.Sum() == 0;
        public readonly int Discount, Limit, TipChance;
        private readonly int bonus;
        public int Payout(Fan fan)
        {
            int total = Merch.Value(fan.order);
            return total + (total * bonus + 50) / 100 - (fan.Trade ? (total * Discount + 50) / 100 : 0);
        }
        private readonly Random random;
        private readonly Stop stop;
        private bool settled;

        public MerchShift(Tour tour, int seed)
        {
            stop = tour.nodes[tour.pos];
            if (!Merch.CanOpen(tour, stop)) throw new InvalidOperationException("No table available at this stop.");
            Stock = (int[])tour.merch.Clone();
            if (Merch.Event(stop) && Stock.Sum() == 0) Stock = new[] { 1, 4, 1, 1 };
            random = new Random(seed);
            var recap = tour.recap;
            int score = Merch.Event(stop) ? 50 : recap.pay < 0 ? 0 :
                (recap.crowd + 100 * recap.hits / Math.Max(1, recap.notes)) / 2;
            Discount = score < 40 ? 30 : score >= 75 ? 5 : 10;
            Limit = (score < 40 ? 16 : score >= 75 ? 34 : Patience)
                + (tour.mods.Contains("line") ? 8 : 0) + (tour.vehicle == "wagon" ? 5 : 0);
            TipChance = Merch.Event(stop) ? 0 : Math.Max(0, score - 50) + recap.tipBoost;
            bonus = (tour.mods.Contains("tip") ? 15 : 0) + (tour.vehicle == "pickup" ? 10 : 0);
            extraSpace = tour.vehicle == "van" ? 1 : 0;

            // Use the venue's advertised tastes. Merch Detours belong to the local scene.
            var genres = Genres.Where(id => Merch.Event(stop) ? id == stop.sceneGenre :
                stop.likes != null && stop.likes.Contains(id)).ToArray();
            if (genres.Length == 0) genres = Genres.Contains(stop.sceneGenre) ? new[] { stop.sceneGenre } : Genres;
            portraitPool = genres.SelectMany(id => Enumerable.Range(Array.IndexOf(Genres, id) * FacesPerGenre,
                FacesPerGenre)).ToArray();
            pace = 1.5f - Math.Min(100, Math.Max(0, score)) / 100f;
            Arrive();
            for (int i = 0; i < Stock.Length; i++) Restock(i);
        }

        private void Arrive()
        {
            // A live order reserves its requested goods. Also protect substitutes already in bags.
            var remaining = (int[])Stock.Clone();
            foreach (var other in Line)
                for (int i = 0; i < remaining.Length; i++)
                    remaining[i] -= Math.Max(other.order[i], other.bag[i]);
            var kinds = Enumerable.Range(0, remaining.Length).Where(i => remaining[i] > 0)
                .OrderBy(_ => random.Next()).ToArray();
            if (kinds.Length == 0)
            {
                // All merchandise is spoken for. A returned item or a sale may free some up.
                arrival = .5f;
                return;
            }
            var faces = portraitPool.Where(id => !Line.Any(f => f.portrait == id)).ToList();
            if (faces.Count > 1) faces.Remove(lastPortrait);
            lastPortrait = faces[random.Next(faces.Count)];
            var fan = new Fan { number = Arrived, portrait = lastPortrait, seconds = Limit };
            fan.order[kinds[0]]++;
            if (Arrived % 2 == 1 && remaining.Sum() > Customers - Line.Count)
                fan.order[kinds.Length > 1 ? kinds[1] : kinds[0]]++;
            Line.Add(fan);
            Arrived++;
            arrival = pace * (1.75f + (float)random.NextDouble() * 1.5f);
        }

        public static bool Matches(int[] stock, int[] order, int[] bag)
        {
            for (int i = 0; i < Merch.Goods.Length; i++)
                if (bag[i] < 0 || bag[i] > stock[i]) return false;
            return Merch.Value(order) > 0 && Merch.Value(bag) == Merch.Value(order);
        }

        public int Reserve(int i) => Stock[i] - Table[i] - Line.Sum(fan => fan.bag[i]);
        private int Capacity(int i) => (i == 1 ? 3 : 2) + extraSpace;
        public bool Restock(int i)
        {
            if (Finished || Table[i] > 0) return false;
            Table[i] = Math.Min(Capacity(i), Reserve(i));
            return Table[i] > 0;
        }

        public bool Drop(Fan fan, int i)
        {
            if (Finished || !Line.Contains(fan) || Table[i] == 0 || fan.Trade) return false;
            if (Merch.Value(fan.bag) + Merch.Goods[i].value > Merch.Value(fan.order))
            {
                if (LastCall) return false;
                fan.seconds -= 5;
                Tick(0);
                return false;
            }
            Table[i]--;
            fan.bag[i]++;
            if (fan.order.SequenceEqual(fan.bag)) Sell(fan);
            return true;
        }

        public bool AcceptTrade(Fan fan)
        {
            if (Finished || !Line.Contains(fan) || !fan.Trade || !Matches(Stock, fan.order, fan.bag)) return false;
            // At last call a substitution must leave enough for every other ticket.
            if (LastCall)
                for (int i = 0; i < Stock.Length; i++)
                    if (Stock[i] - fan.bag[i] < Line.Where(f => f != fan).Sum(f => f.order[i])) return false;
            Sell(fan);
            return true;
        }

        public void Unpack(Fan fan)
        {
            if (!Line.Contains(fan)) return;
            for (int i = 0; i < Table.Length; i++)
            {
                Table[i] = Math.Min(Capacity(i), Table[i] + fan.bag[i]);
                fan.bag[i] = 0;
            }
        }

        public void Tick(float delta)
        {
            if (LastCall || Finished || delta < 0) return;
            // Step through arrivals and patience deadlines in order, even after a long frame.
            delta = Math.Min(delta, TimeLeft);
            TimeLeft -= delta;
            do
            {
                bool room = Line.Count < Customers;
                float step = room ? Math.Min(arrival, delta) : delta;
                foreach (var fan in Line) step = Math.Min(step, Math.Max(0, fan.seconds));
                foreach (var fan in Line) fan.seconds -= step;
                if (room) arrival -= step;
                delta -= step;
                // At the buzzer, freeze the line before any simultaneous arrival or departure.
                if (delta <= 0 && LastCall) return;
                for (int i = Line.Count - 1; i >= 0; i--)
                {
                    if (Line[i].seconds > 0) continue;
                    Unpack(Line[i]);
                    Line.RemoveAt(i);
                    Lost++;
                }
                if (arrival <= 0 && Line.Count < Customers) Arrive();
            } while (delta > 0);
        }

        private void Sell(Fan customer)
        {
            int payout = Payout(customer);
            LastTip = !customer.Trade && random.Next(100) < TipChance ? Math.Max(1, payout * (10 + TipChance / 3) / 100) : 0;
            Tips += LastTip;
            LastSale = payout + LastTip;
            Revenue += LastSale;
            for (int i = 0; i < Stock.Length; i++) Stock[i] -= customer.bag[i];
            Served++;
            Line.Remove(customer);
            if (customer.Trade && !LastCall) ReconcileOrders();
            if (Line.Count == 0) arrival = Math.Min(arrival, .75f * pace);
        }

        private void ReconcileOrders()
        {
            // Honour partially filled bags first. A trade may have consumed a later order.
            var remaining = (int[])Stock.Clone();
            foreach (var fan in Line.OrderByDescending(f => f.bag.Sum()).ToArray())
            {
                var claim = fan.Trade ? fan.bag : fan.order;
                if (claim.Where((n, i) => n > remaining[i]).Any())
                {
                    int next = Array.FindIndex(remaining, n => n > 0);
                    Unpack(fan);
                    if (next < 0)
                    {
                        Line.Remove(fan);
                        Lost++;
                        continue;
                    }
                    fan.order = claim = new int[4];
                    claim[next] = 1;
                }
                for (int i = 0; i < remaining.Length; i++) remaining[i] -= claim[i];
            }
        }
        public string Summary => $"{Served} served · {Lost} walked away · ${Revenue} including ${Tips} in tips.";
        public bool Settle(Tour tour)
        {
            if (settled || stop != tour.nodes[tour.pos] || !Merch.CanOpen(tour, stop)) return false;
            settled = true;
            stop.merchDone = true;
            Line.Clear();
            tour.merchRevenue += Revenue;
            tour.cash += Revenue;
            tour.merch = (int[])Stock.Clone();
            if (Merch.Event(stop))
            {
                foreach (var member in tour.crew) member.stamina = Math.Max(0, member.stamina - 1);
                tour.phase = "result";
                tour.resultTitle = "Table packed up";
                tour.resultBody = Summary + " The crew lost 1 stamina each.";
            }
            return true;
        }
    }
}
