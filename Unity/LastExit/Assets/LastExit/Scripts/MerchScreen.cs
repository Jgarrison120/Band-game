using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class LastExitGame
    {
        private MerchShift shift;
        private sealed class CounterSpot
        {
            public MerchShift.Fan fan;
            public VisualElement target;
            public Button bag, trade;
            public Label packed;
            public Image portrait;
            public Label ticket, time;
            public VisualElement fill;
        }

        private readonly System.Collections.Generic.List<CounterSpot> spots = new System.Collections.Generic.List<CounterSpot>();
        private VisualElement counter, line, dragged, dragSource;
        private Label till, feedback;
        private int pointer, movingItem;
        private float closeDelay;
        private readonly VisualElement[] piles = new VisualElement[4];

        // The lower row of the prop sheet starts slightly above its midpoint.
        private Image MerchArt(string sheet, int index, string classes)
        {
            var image = Art("merch-" + sheet, classes);
            image.uv = MerchUv(sheet, index);
            return image;
        }
        private static Rect MerchUv(string sheet, int index)
        {
            float seam = sheet == "customers" ? .5f : .522f;
            float split = sheet == "props" && index >= 2 ? .462f : .5f;
            var uv = Rect.MinMaxRect(index % 2 == 0 ? 0 : split, index < 2 ? seam : 0,
                index % 2 == 0 ? split : 1, index < 2 ? 1 : seam);
            uv.xMin += .003f; uv.xMax -= .003f;
            uv.yMin += .003f; uv.yMax -= .003f;
            return uv;
        }

        private void MerchInventory(VisualElement panel)
        {
            panel.Add(Text("Merch stock", "section-title"));
            panel.Add(Text("Buy singles, fives or tens at The Press. Sell after shows and on Detours.", "muted"));
            for (int i = 0; i < Merch.Goods.Length; i++)
            {
                var item = Merch.Goods[i];
                var row = Element("row merch-inventory");
                row.Add(MerchArt("goods", i, "merch-icon"));
                row.Add(Text(item.name + " ×" + Run.merch[i] + "    /    $" + item.value + " each"));
                panel.Add(row);
            }
            panel.Add(Text("Total value $" + Merch.Value(Run.merch) + " · Stored separately from gear", "card-title"));
        }

        private void OpenMerch()
        {
            if (shift != null || !Merch.CanOpen(Run, Rules.Current(Run))) return;
            Save();
            Display("merch", "");
            shift = new MerchShift(Run, UnityEngine.Random.Range(0, int.MaxValue));
            closeDelay = 0;
            counter = Element("counter");
            counter.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("LastExit/Art/merch-venue"));
            screen.Add(counter);

            var board = Element("shift-board");
            board.Add(Text("MERCH TABLE", "shift-title"));
            till = Text("", "shift-till"); board.Add(till);
            counter.Add(board);
            var controls = Element("row counter-actions");
            controls.Add(Button("Help & pause", MerchHelp));
            controls.Add(Button("End shift", () =>
            {
                ShowPopup("Pack up early?", p =>
                {
                    p.Add(Text("Keep completed sales and take all unsold items. This closes the table for this stop."));
                    p.Add(Button("Pack up", () => { ClosePopup(); CloseShift(); }, true));
                });
            }));
            counter.Add(controls);

            counter.Add(Text("DRAG MERCH INTO EACH FAN’S BAG", "counter-hint"));
            line = Element("fan-line"); counter.Add(line);
            spots.Clear();
            SyncLine();

            var shelf = Element("merch-shelf");
            for (int i = 0; i < Merch.Goods.Length; i++)
            {
                int index = i;
                var item = Merch.Goods[i];
                var pile = piles[i] = Element("merch-pile");
                pile.name = "pile-" + i;
                shelf.Add(pile);
                var art = Art("merch-stock", "pile-image");
                // The bottom row of the print has a slightly narrower left cell.
                float seam = i < 2 ? .5f : .482f;
                art.uv = Rect.MinMaxRect(i % 2 == 0 ? 0 : seam, i < 2 ? .498f : 0,
                    i % 2 == 0 ? seam : 1, i < 2 ? 1 : .498f);
                pile.Add(art);
                pile.Add(Text(item.name + "  $" + item.value, "item-stamp"));
                pile.Add(Text("", "pile-count"));
                var refill = Button("", () =>
                {
                    if (popup != null || shift == null || !shift.Restock(index)) return;
                    RefreshStock();
                    SetFeedback(item.name + " restocked   /   " + shift.Table[index] + " on the table");
                });
                refill.name = "restock-" + i;
                refill.AddToClassList("refill");
                refill.Add(Text("", "refill-text"));
                pile.Add(refill);
                Draggable(pile, i);
            }
            counter.Add(shelf);
            feedback = Text("", "shift-feedback");
            counter.Add(feedback);
            SetFeedback($"Click an empty pile to restock   /   Click a bag to unpack it   /   {shift.TipChance}% tip chance");
            RefreshStock();
            UpdateClock();
            root.Focus();
        }

        private Image Customer(int portrait)
        {
            if (portrait < 4) return MerchArt("customers", portrait, "customer");
            if (portrait == 4) return Art("merch-beanie", "customer");
            int i = portrait - 5;
            var image = Art("merch-crowd", "customer");
            // Each row has slightly different gutters between the die-cut silhouettes.
            int[] cuts = i < 5 ? new[] { 0, 425, 780, 1172, 1559, 1959 } : new[] { 0, 403, 799, 1162, 1577, 1959 };
            image.uv = Rect.MinMaxRect(cuts[i % 5] / 1959f, i < 5 ? .498f : 0, cuts[i % 5 + 1] / 1959f, i < 5 ? 1 : .491f);
            return image;
        }

        private void SyncLine()
        {
            // Move the existing ticket and portrait together when a gap opens up.
            foreach (var gone in spots.Where(s => !shift.Line.Contains(s.fan)).ToArray())
            {
                gone.target.RemoveFromHierarchy();
                spots.Remove(gone);
            }
            foreach (var fan in shift.Line)
            {
                if (spots.Any(s => s.fan == fan)) continue;
                var spot = new CounterSpot { fan = fan };
                spots.Add(spot);
                var button = spot.target = Element("fan-spot");
                button.name = "fan-" + fan.number;
                line.Add(button);
                var card = Element("order-card"); Paper(card); button.Add(card);
                spot.ticket = Text("", "ticket"); card.Add(spot.ticket);
                spot.time = Text("", "patience-text"); card.Add(spot.time);
                var track = Element("patience"); card.Add(track);
                spot.fill = Element("patience-fill"); track.Add(spot.fill);
                spot.portrait = Customer(fan.portrait);
                spot.portrait.name = "customer-" + fan.number;
                button.Add(spot.portrait);
                spot.bag = Button("", () =>
                {
                    if (popup != null || shift == null || fan.bag.Sum() == 0) return;
                    shift.Unpack(fan);
                    RefreshStock();
                    SetFeedback("Bag emptied. Items returned to stock.");
                });
                spot.bag.name = "bag-" + fan.number;
                spot.bag.AddToClassList("fan-bag");
                spot.bag.Add(MerchArt("props", 2, "bag-image"));
                spot.packed = Text("", "packed"); spot.bag.Add(spot.packed);
                button.Add(spot.bag);
                spot.trade = Button("", () =>
                {
                    if (popup == null && shift != null && shift.AcceptTrade(fan)) ResolveOrders(fan);
                });
                spot.trade.name = "trade-" + fan.number;
                spot.trade.AddToClassList("trade-offer");
                button.Add(spot.trade);
            }
            for (int i = 0; i < spots.Count; i++)
            {
                var target = spots[i].target;
                target.EnableInClassList("slide", motion);
                target.style.right = Length.Percent(20 * i);
            }
        }

        private void SetFeedback(string message, bool angry = false)
        {
            feedback.text = message;
            feedback.EnableInClassList("angry", angry);
        }

        private void RefreshStock()
        {
            foreach (var spot in spots)
            {
                var fan = spot.fan;
                var missing = fan.order.Select((qty, i) => System.Math.Max(0, qty - fan.bag[i])).ToArray();
                bool swapping = fan.bag.Where((qty, i) => qty > fan.order[i]).Any();
                spot.ticket.text = fan.Trade ? "Swap ready" : swapping ?
                    $"Swap · ${Merch.Value(fan.order) - Merch.Value(fan.bag)} more" : Merch.List(missing);
                spot.target.EnableInClassList("partial", fan.bag.Sum() > 0);
                spot.packed.text = fan.bag.Sum() == 0 ? "" : "$" + Merch.Value(fan.bag);
                spot.bag.tooltip = fan.bag.Sum() == 0 ? "Drop items here" : Merch.List(fan.bag) + " · Click to unpack";
                spot.trade.style.display = fan.Trade ? DisplayStyle.Flex : DisplayStyle.None;
                if (fan.Trade) spot.trade.text = "Swap $" + shift.Payout(fan);
            }
            for (int i = 0; i < piles.Length; i++)
            {
                var pile = piles[i];
                int count = shift.Table[i], reserve = shift.Reserve(i);
                pile.EnableInClassList("empty", count == 0);
                pile.Q<Label>(className: "pile-count").text = count + " ready   /   " + reserve + " spare";
                var refill = pile.Q<Button>();
                refill.style.display = count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
                refill.SetEnabled(reserve > 0);
                refill.Q<Label>().text = reserve > 0 ? "Restock" : shift.Stock[i] > 0 ? "In bags" : "Sold out";
            }
        }

        private void Draggable(VisualElement source, int item)
        {
            source.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || shift == null || shift.Line.Count == 0 || popup != null ||
                    dragged != null || shift.Table[item] == 0) return;
                dragSource = source; pointer = e.pointerId; movingItem = item;
                source.CapturePointer(pointer);
                dragged = MerchArt("goods", item, "merch-drag");
                counter.Add(dragged);
                MoveGhost(e.position);
                e.StopPropagation();
            });
            source.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (dragSource == source && pointer == e.pointerId) MoveGhost(e.position);
            });
            source.RegisterCallback<PointerUpEvent>(e =>
            {
                if (dragSource != source || pointer != e.pointerId) return;
                var spot = spots.FirstOrDefault(s => s.bag.worldBound.Contains(e.position));
                CancelDrag();
                e.StopPropagation();
                if (spot == null || popup != null || shift == null) return;
                var fan = spot.fan;
                if (fan.Trade) { SetFeedback("Accept the swap or click this bag to empty it."); return; }
                bool packed = shift.Drop(fan, item);
                if (!shift.Line.Contains(fan)) { ResolveOrders(packed ? fan : null); return; }
                RefreshStock();
                UpdateClock();
                if (!packed) SetFeedback("Over the order value! −5 seconds. Check the ticket.", true);
                else if (fan.Trade) SetFeedback($"Equal value! Accept the swap for ${shift.Payout(fan)} or click the bag to unpack.");
                else SetFeedback("Packed " + Merch.List(fan.bag) + "   /   Click the bag to start over.");
            });
            source.RegisterCallback<PointerCaptureOutEvent>(e =>
            {
                if (dragSource == source && e.pointerId == pointer) CancelDrag();
            });
        }

        private void MoveGhost(Vector2 point)
        {
            Vector2 local = counter.WorldToLocal(point);
            dragged.style.left = local.x - 45; dragged.style.top = local.y - 45;
            foreach (var spot in spots)
            {
                var fan = spot.fan;
                int remaining = Merch.Value(fan.order) - Merch.Value(fan.bag);
                spot.target.EnableInClassList("wanted", fan.order[movingItem] > fan.bag[movingItem] &&
                    Merch.Goods[movingItem].value <= remaining);
                spot.bag.EnableInClassList("drop-here", spot.bag.worldBound.Contains(point));
            }
        }
        private void CancelDrag()
        {
            if (dragSource == null) return;
            var source = dragSource;
            dragSource = null;
            if (source.HasPointerCapture(pointer)) source.ReleasePointer(pointer);
            dragged.RemoveFromHierarchy(); dragged = null;
            foreach (var spot in spots)
            {
                spot.target.RemoveFromClassList("wanted");
                spot.bag.RemoveFromClassList("drop-here");
            }
        }

        private void UpdateClock()
        {
            till.text = $"${shift.Revenue} earned   /   ${shift.Tips} tips   /   {shift.Discount}% swaps";
            foreach (var spot in spots)
            {
                var fan = spot.fan;
                spot.time.text = $"${Merch.Value(fan.order)}   /   {Mathf.CeilToInt(fan.seconds)}s";
                spot.fill.style.width = Length.Percent(100 * fan.seconds / shift.Limit);
                spot.fill.EnableInClassList("urgent", fan.seconds <= 7);
            }
        }

        private void UpdateMerch(float dt)
        {
            if (shift.Finished)
            {
                closeDelay -= dt;
                if (closeDelay <= 0) CloseShift();
                return;
            }
            int arrived = shift.Arrived, lost = shift.Lost;
            shift.Tick(dt);
            if (lost != shift.Lost) ResolveOrders(null);
            else if (arrived != shift.Arrived)
            {
                SyncLine();
                RefreshStock();
                UpdateClock();
            }
            else UpdateClock();
        }

        private void ResolveOrders(MerchShift.Fan served)
        {
            if (shift.Line.Count == 0) CancelDrag();
            SyncLine();
            RefreshStock();
            UpdateClock();
            if (served != null) SetFeedback($"Sale complete   /   +${shift.LastSale} including ${shift.LastTip} in tips");
            else SetFeedback("A fan left the counter. Unsold items stay in stock.", true);
            if (shift.Finished) closeDelay = .85f;
        }

        private void MerchHelp()
        {
            CancelDrag();
            ShowPopup("Merch table paused", p =>
            {
                p.Add(Text("Drag from the crate, jar, shirts or posters straight into a fan’s bag. Matching tickets light up. Each ticket shows what’s still needed. Exact orders sell automatically."));
                p.Add(Text("Click Restock on an empty pile. Spares come from your tour stock. Click a bag to return its items."));
                p.Add(Text("Fans move right with their own bags and timers. Going over the ticket price costs five seconds. If a fan leaves, their items return to stock."));
                p.Add(Text("Equal-value substitutions unlock a discounted Swap offer. Strong shows improve tips on exact orders and reduce swap discounts."));
                p.Add(Button("Resume", ClosePopup, true));
                p.Add(Button("Settings", Settings));
            });
        }

        private void CloseShift()
        {
            CancelDrag();
            var finished = shift;
            shift = null;
            if (finished.Settle(Run)) Save();
            RenderTour();
            if (Run.recap != null && popup == null)
                ShowPopup("Table packed up", p =>
                {
                    p.Add(Text(finished.Summary));
                    p.Add(Button("Back to review", ClosePopup, true));
                });
        }
    }
}
