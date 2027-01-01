using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class LastExitGame
    {
        private void Shop(Stop stop)
        {
            Display("shop", "");
            EnterShop(stop);
            var shop = Data.shops.First(s => s.id == stop.shop);
            var page = Element("shop-page shop-" + shop.id);
            page.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("LastExit/Art/setup-wall"));
            screen.Add(page);

            page.Add(StopHeader());

            var body = Element("shop-body");
            var sign = Element("shop-sign");
            sign.Add(shop.id == "press" ? MerchArt("props", 3, "shop-sticker") : Art("shop-" + shop.id, "shop-sticker"));
            sign.Add(Text(shop.name.ToUpperInvariant(), "shop-name"));
            var location = Text(stop.city + ", " + stop.abbr, "shop-location");
            location.tooltip = stop.region;
            sign.Add(location);
            body.Add(sign);
            var stock = Element("shop-stock");
            body.Add(stock);
            page.Add(body);

            if (shop.id == "music") RecordStore(stock, shop, stop);
            else if (shop.id == "mart") Superstore(stock, shop);
            else if (shop.id == "press") PressShop(stock, shop);
            else GasStation(stock, shop);

            var bottom = Element("shop-footer");
            bottom.Add(Text(footer.text, "shop-checkpoint"));
            bottom.Add(Text("Keep at least $1 to stay on tour.", "shop-reminder"));
            bottom.Add(Button("Leave shop", () => { Run.phase = "map"; Save(); RenderTour(); }, true));
            page.Add(bottom);
        }

        private VisualElement StopHeader()
        {
            var top = Element("shop-header");
            top.Add(Art("wordmark", "shop-logo"));
            var band = Text(Run.name.ToUpperInvariant(), "shop-band");
            band.tooltip = Run.name;
            top.Add(band);
            void Tally(string label, string value)
            {
                var tally = Element("shop-tally");
                tally.Add(Text(label, "shop-key"));
                tally.Add(Text(value, "shop-value"));
                top.Add(tally);
            }
            Tally("FANS", Run.fans.ToString());
            Tally("BAND", $"{Run.crew.Count}/{Run.capacity}");
            Tally("TRUNK", $"{Run.cargo.Count}/{Rules.Cargo(Run)}");
            Tally("CASH", "$" + Run.cash);
            if (ScreenName != "inventory") top.Add(Button("Band & gear", () => Inventory("band")));
            top.Add(Button("Settings", Settings));
            return top;
        }

        private void PressShop(VisualElement stock, ShopData shop)
        {
            Paper(stock);
            stock.Add(Text("PRINT RUNS   /   SINGLES & BULK", "record-heading"));
            foreach (string id in shop.items)
            {
                int index = Merch.Index(id);
                var item = Merch.Goods[index];
                var row = ShopItem(item.name, $"Sell for ${item.value}   /   In stock {Run.merch[index]}");
                row.Insert(0, MerchArt("goods", index, "press-sample"));
                var prices = Element("shop-tag");
                foreach (int quantity in new[] { 1, 5, 10 })
                {
                    string blocked = Rules.PurchaseBlock(Run, id, quantity);
                    var button = Button($"×{quantity}  ·  ${quantity * item.cost}",
                        () => Mutate(() => Rules.Buy(Run, id, quantity)), false, blocked == null);
                    button.name = "shop-buy-" + id + (quantity == 1 ? "" : "-" + quantity);
                    button.tooltip = blocked ?? $"Buy {quantity} × {item.name}";
                    prices.Add(button);
                }
                row.Add(prices);
                stock.Add(row);
            }
            stock.Add(Text("Reorder as often as you like. Merch uses no trunk slots.", "press-note"));
        }

        private void GasStation(VisualElement stock, ShopData shop)
        {
            var board = Element("station-board");
            stock.Add(board);
            board.Add(Text("★    ROAD SUPPLIES    ★", "station-heading"));
            for (int i = 0; i < shop.items.Length; i++)
            {
                var item = ProductRow(shop.items[i]);
                item.Insert(0, Text((i + 1).ToString("00"), "station-number"));
                board.Add(item);
            }
        }

        private void RecordStore(VisualElement stock, ShopData shop, Stop stop)
        {
            Paper(stock);
            stock.Add(Text("SIDE A   /   GEAR & SHOW CARDS", "record-heading"));
            foreach (string id in shop.items) stock.Add(ProductRow(id));

            var rack = Element("record-divider");
            rack.Add(Text("SIDE B   /   SHEET MUSIC", "record-heading"));
            rack.Add(Text("Permanent setlist unlocks", "record-note"));
            stock.Add(rack);
            foreach (var id in stop.songStock)
            {
                var track = Data.Track(id);
                string blocked = Run.tracks.Contains(id) ? "Learned" :
                    Run.cash < TourRules.SongPrice ? "Short $" + (TourRules.SongPrice - Run.cash) : null;
                var song = ShopItem(track.title, $"{Data.Genre(track.genre).name}   /   {track.bpm:0} BPM");
                var vinyl = Element("record-disc");
                vinyl.Add(Element("record-label"));
                song.Insert(0, vinyl);
                song.Add(PriceTag(id, TourRules.SongPrice, "Learn", blocked, () => Rules.BuySong(Run, id)));
                stock.Add(song);
            }
        }

        private void Superstore(VisualElement stock, ShopData shop)
        {
            VisualElement shelf = null;
            for (int i = 0; i < shop.items.Length; i++)
            {
                if (i % 2 == 0) { shelf = Element("mart-shelf"); stock.Add(shelf); }
                string id = shop.items[i];
                var item = ProductRow(id);
                Paper(item);
                var strip = Element("mart-strip");
                string aisle = id == "snacks" || id == "coffee" ? "FOOD & DRINK" : "AUTOMOTIVE";
                strip.Add(Text(aisle, "mart-category"));
                var barcode = Element("mart-barcode");
                foreach (char width in "13214113123211234112")
                {
                    var bar = Element("mart-bar");
                    bar.style.width = width - '0';
                    barcode.Add(bar);
                }
                strip.Add(barcode);
                item.Insert(0, strip);
                shelf.Add(item);
            }
        }

        private VisualElement ShopItem(string title, string detail)
        {
            var row = Element("shop-item");
            var copy = Element("shop-description");
            copy.Add(Text(title, "shop-title"));
            copy.Add(Text(detail, "shop-detail"));
            row.Add(copy);
            return row;
        }

        private VisualElement ProductRow(string id)
        {
            var product = Data.Product(id);
            var row = ShopItem(product.name, product.detail);
            row.Add(PriceTag(id, product.price, "Buy", Rules.PurchaseBlock(Run, id), () => Rules.Buy(Run, id)));
            return row;
        }

        private VisualElement PriceTag(string id, int price, string action, string blocked, Func<bool> purchase)
        {
            var tag = Element("shop-tag");
            tag.Add(Text("$" + price, "shop-price"));
            var button = Button(blocked ?? action, () => Mutate(purchase), false, blocked == null);
            button.name = "shop-buy-" + id;
            button.tooltip = blocked ?? action + " for $" + price;
            tag.Add(button);
            return tag;
        }
    }
}
