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
        public static bool CanOpen(Tour tour, Stop stop) => tour.phase == "stop" && !stop.merchDone &&
            (Event(stop) || ((stop.type == "show" || stop.type == "final") && tour.merch.Sum() > 0));
    }

    // Work on a private stock ledger until the end of the shift. Reloading resumes at the stop.
    public sealed class MerchShift
    {
        public const int Customers = 4;
        public const float Patience = 25;
        public readonly int[] Stock, Table = new int[4], Bag = new int[4], Order = new int[4];
        public int Served { get; private set; }
        public int Lost { get; private set; }
        public int Revenue { get; private set; }
        public int LastSale { get; private set; }
        public float Seconds { get; private set; }
        public bool Waiting { get; private set; }
        public bool Finished => Served + Lost >= Customers || Stock.Sum() == 0;
        public bool HasShortage => Order.Where((count, i) => count > Stock[i]).Any();
        public bool Correct => Waiting && Matches(Stock, Order, Bag);
        public bool Trade => Correct && !Order.SequenceEqual(Bag);
        // The till handles whole dollars. Round a 10% discount to the nearest dollar.
        public int Payout => !Correct ? 0 : Merch.Value(Order) - (Trade ? (Merch.Value(Order) + 5) / 10 : 0);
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
        }

        public static bool Matches(int[] stock, int[] order, int[] bag)
        {
            for (int i = 0; i < Merch.Goods.Length; i++)
                if (bag[i] < 0 || bag[i] > stock[i]) return false;
            return Merch.Value(order) > 0 && Merch.Value(bag) == Merch.Value(order);
        }

        // Never ask for a sold-out item unless an exact alternative is in the boxes.
        private bool CanMake(int value, int i = 0)
        {
            if (value == 0) return true;
            if (i == Stock.Length) return false;
            int price = Merch.Goods[i].value;
            for (int n = 0; n <= Stock[i] && n * price <= value; n++)
                if (CanMake(value - n * price, i + 1)) return true;
            return false;
        }
        public void Next()
        {
            if (settled || Waiting || Finished) return;
            Array.Clear(Order, 0, Order.Length);
            int index = Served + Lost;
            var kinds = Enumerable.Range(0, Stock.Length).OrderBy(_ => random.Next()).ToArray();
            int first = kinds.First(i => Stock[i] > 0);
            if (index == 2)
            {
                foreach (int i in kinds)
                    if (Stock[i] == 0 && CanMake(Merch.Goods[i].value)) { first = i; break; }
            }
            Order[first]++;
            if (index % 2 == 1 && Stock.Sum() > 1)
            {
                int second = kinds.Where(i => i != first && Stock[i] > 0).DefaultIfEmpty(first).First();
                Order[second]++;
            }
            Seconds = Patience;
            Waiting = true;
        }

        public int Reserve(int i) => Stock[i] - Table[i] - Bag[i];
        public int Space(int i) => (i == 1 ? 3 : 2) - Table[i];
        public bool Restock(int i)
        {
            int amount = Math.Min(Space(i), Reserve(i));
            if (!Waiting || amount == 0) return false;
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
            if (!Waiting) return;
            Seconds = Math.Max(0, Seconds - delta);
            if (Seconds > 0) return;
            for (int i = 0; i < Bag.Length; i++) while (Bag[i] > 0) Remove(i);
            Lost++;
            Waiting = false;
        }
        public bool HandOver()
        {
            if (!Waiting) return false;
            if (!Correct) { Tick(5); return false; }
            LastSale = Payout;
            Revenue += LastSale;
            for (int i = 0; i < Bag.Length; i++) { Stock[i] -= Bag[i]; Bag[i] = 0; }
            Served++;
            Waiting = false;
            return true;
        }
        public string Summary => $"{Served} served · {Lost} walked away · " + "$" + Revenue + " in sales.";
        public bool Settle(Tour tour)
        {
            if (settled || stop != tour.nodes[tour.pos] || !Merch.CanOpen(tour, stop)) return false;
            settled = true;
            stop.merchDone = true;
            Waiting = false;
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
