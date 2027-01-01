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

    // The counter shares one bag and a private ledger. The checkpoint changes only at close.
    public sealed class MerchShift
    {
        public const int Customers = 5;
        public const int Patience = 25;
        public sealed class Fan
        {
            public int number, portrait;
            public int[] order = new int[4];
            public float seconds;
        }
        public readonly System.Collections.Generic.List<Fan> Line = new System.Collections.Generic.List<Fan>();
        private readonly System.Collections.Generic.List<Fan> incoming = new System.Collections.Generic.List<Fan>();
        private float arrival;
        public int Arrived { get; private set; }
        public readonly int[] Stock, Table = new int[4], Bag = new int[4];
        public Fan Active { get; private set; }
        public int[] Order => Active.order;
        public float Seconds => Active.seconds;
        public bool Waiting => Active != null && Line.Contains(Active);
        public int Served { get; private set; }
        public int Lost { get; private set; }
        public int Revenue { get; private set; }
        public int Tips { get; private set; }
        public int LastSale { get; private set; }
        public int LastTip { get; private set; }
        public bool Finished => (Line.Count == 0 && incoming.Count == 0) || Stock.Sum() == 0;
        public bool HasShortage => Order.Where((count, i) => count > Stock[i]).Any();
        public bool Correct => Waiting && Matches(Stock, Order, Bag);
        public bool Trade => Correct && !Order.SequenceEqual(Bag);
        public readonly int Discount, Limit, TipChance;
        private readonly int bonus;
        public int Payout => Correct ? Merch.Value(Order) + (Merch.Value(Order) * bonus + 50) / 100 -
            (Trade ? (Merch.Value(Order) * Discount + 50) / 100 : 0) : 0;
        public bool WrongItem => !Correct && (!HasShortage || Merch.Value(Bag) > Merch.Value(Order)) &&
            Bag.Where((count, i) => count > Order[i]).Any();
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
            Limit = (score < 40 ? 16 : score >= 75 ? 34 : Patience) + (tour.mods.Contains("line") ? 8 : 0);
            TipChance = Merch.Event(stop) ? 0 : Math.Max(0, score - 50) + recap.tipBoost;
            bonus = tour.mods.Contains("tip") ? 15 : 0;

            // Allocate actual stock once, so simultaneous orders are initially fulfillable.
            var remaining = (int[])Stock.Clone();
            var portraits = Enumerable.Range(0, 15).OrderBy(_ => random.Next()).ToArray();
            for (int i = 0; i < Customers && remaining.Sum() > 0; i++)
            {
                var fan = new Fan { number = i, portrait = portraits[i], seconds = Limit };
                var kinds = Enumerable.Range(0, Stock.Length).Where(k => remaining[k] > 0).OrderBy(_ => random.Next()).ToArray();
                int first = kinds[0];
                fan.order[first]++; remaining[first]--;
                if (i % 2 == 1 && remaining.Sum() > Customers - i - 1)
                {
                    int second = kinds.Length > 1 ? kinds[1] : first;
                    fan.order[second]++; remaining[second]--;
                }
                incoming.Add(fan);
            }
            Arrive();
        }

        private void Arrive()
        {
            if (incoming.Count == 0) return;
            Line.Add(incoming[0]);
            incoming.RemoveAt(0);
            Arrived++;
            arrival = 1.75f + (float)random.NextDouble() * 1.75f;
        }

        public static bool Matches(int[] stock, int[] order, int[] bag)
        {
            for (int i = 0; i < Merch.Goods.Length; i++)
                if (bag[i] < 0 || bag[i] > stock[i]) return false;
            return Merch.Value(order) > 0 && Merch.Value(bag) == Merch.Value(order);
        }

        public void Next()
        {
            if (!settled && Line.Count > 0 && !Waiting) Active = Line[0];
        }
        public bool Select(Fan fan)
        {
            if (!Waiting || !Line.Contains(fan)) return false;
            Active = fan;
            return true;
        }

        public int Reserve(int i) => Stock[i] - Table[i] - Bag[i];
        public int Space(int i) => (i == 1 ? 3 : 2) - Table[i];
        public bool Restock(int i)
        {
            int amount = Math.Min(Space(i), Reserve(i));
            if (Finished || amount == 0) return false;
            Table[i] += amount;
            return true;
        }
        public bool Pack(int i)
        {
            if (!Waiting || Table[i] == 0) return false;
            Table[i]--; Bag[i]++;
            return true;
        }
        public void Remove(int i)
        {
            if (!Waiting || Bag[i] == 0) return;
            Bag[i]--;
            if (Space(i) > 0) Table[i]++;
        }
        public void Tick(float delta)
        {
            if (settled || Finished || delta < 0) return;
            // Charge each clock only for time spent at the counter, even across a long frame.
            foreach (var fan in Line) fan.seconds -= delta;
            while (incoming.Count > 0 && delta >= arrival)
            {
                delta -= arrival;
                Arrive();
                Line[Line.Count - 1].seconds -= delta;
            }
            arrival -= delta;
            Lost += Line.RemoveAll(f => f.seconds <= 0);
            if (Line.Count == 0) arrival = Math.Min(arrival, .75f);
            if (!Waiting)
                for (int i = 0; i < Bag.Length; i++) while (Bag[i] > 0)
                {
                    Bag[i]--;
                    if (Space(i) > 0) Table[i]++;
                }
        }
        public bool HandOver()
        {
            if (!Waiting) return false;
            if (!Correct)
            {
                Active.seconds -= 5;
                Tick(0);
                return false;
            }
            LastTip = !Trade && random.Next(100) < TipChance ? Math.Max(1, Payout * (10 + TipChance / 3) / 100) : 0;
            Tips += LastTip;
            LastSale = Payout + LastTip;
            Revenue += LastSale;
            for (int i = 0; i < Bag.Length; i++) { Stock[i] -= Bag[i]; Bag[i] = 0; }
            Served++;
            Line.Remove(Active);
            // A substitution can deplete stock promised to someone else.
            var remaining = (int[])Stock.Clone();
            foreach (var fan in Line.Concat(incoming).ToArray())
            {
                if (fan.order.Where((n, i) => n > remaining[i]).Any())
                {
                    int next = Array.FindIndex(remaining, n => n > 0);
                    if (next < 0)
                    {
                        if (Line.Remove(fan)) Lost++;
                        else incoming.Remove(fan);
                        continue;
                    }
                    fan.order = new int[4]; fan.order[next] = 1;
                }
                for (int i = 0; i < remaining.Length; i++) remaining[i] -= fan.order[i];
            }
            if (Line.Count == 0) arrival = Math.Min(arrival, .75f);
            return true;
        }
        public string Summary => $"{Served} served · {Lost} walked away · ${Revenue} including ${Tips} in tips.";
        public bool Settle(Tour tour)
        {
            if (settled || stop != tour.nodes[tour.pos] || !Merch.CanOpen(tour, stop)) return false;
            settled = true;
            stop.merchDone = true;
            Line.Clear(); incoming.Clear();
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
