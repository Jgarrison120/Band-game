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
        public const int Patience = 25;
        public sealed class Fan
        {
            public int number, portrait;
            public int[] order = new int[4];
            public readonly int[] bag = new int[4];
            public bool Trade => Merch.Value(bag) == Merch.Value(order) && !order.SequenceEqual(bag);
            public float seconds;
        }
        public readonly System.Collections.Generic.List<Fan> Line = new System.Collections.Generic.List<Fan>();
        private readonly System.Collections.Generic.List<Fan> incoming = new System.Collections.Generic.List<Fan>();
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
        public bool Finished => (Line.Count == 0 && incoming.Count == 0) || Stock.Sum() == 0;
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
            for (int i = 0; i < Stock.Length; i++) Restock(i);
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
            if (!Line.Contains(fan) || Table[i] == 0 || fan.Trade) return false;
            if (Merch.Value(fan.bag) + Merch.Goods[i].value > Merch.Value(fan.order))
            {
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
            if (!Line.Contains(fan) || !fan.Trade || !Matches(Stock, fan.order, fan.bag)) return false;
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
            for (int i = Line.Count - 1; i >= 0; i--)
            {
                if (Line[i].seconds > 0) continue;
                Unpack(Line[i]);
                Line.RemoveAt(i);
                Lost++;
            }
            if (Line.Count == 0) arrival = Math.Min(arrival, .75f);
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
            if (customer.Trade) ReconcileOrders();
            if (Line.Count == 0) arrival = Math.Min(arrival, .75f);
        }

        private void ReconcileOrders()
        {
            // Honour partially filled bags first. A trade may have consumed a later order.
            var remaining = (int[])Stock.Clone();
            foreach (var fan in Line.OrderByDescending(f => f.bag.Sum()).Concat(incoming).ToArray())
            {
                var claim = fan.Trade ? fan.bag : fan.order;
                if (claim.Where((n, i) => n > remaining[i]).Any())
                {
                    int next = Array.FindIndex(remaining, n => n > 0);
                    Unpack(fan);
                    if (next < 0)
                    {
                        if (Line.Remove(fan)) Lost++;
                        else incoming.Remove(fan);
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
