using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class LastExitGame
    {
        private MerchShift shift;
        public MerchShift CurrentShift => shift;
        private sealed class CounterSpot
        {
            public MerchShift.Fan fan;
            public VisualElement target;
            public Button bag, trade;
            public Label packed;
            public Image portrait;
            public MerchShift.Expression? mood;
            public Label ticket, time;
            public VisualElement fill;
        }

        private readonly System.Collections.Generic.List<CounterSpot> spots = new System.Collections.Generic.List<CounterSpot>();
        private VisualElement counter, line, dragged, dragSource;
        private Label till, feedback, register, shiftClock;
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
            counter.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("LastExit/Art/merch-checkout"));
            screen.Add(counter);

            register = Text("", "register-amount");
            counter.Add(register);
            counter.RegisterCallback<GeometryChangedEvent>(e =>
                register.style.fontSize = Mathf.Min(e.newRect.width * .018f, e.newRect.height * .037f));

            var header = Element("merch-header");
            counter.Add(header);
            var board = Element("shift-board");
            board.Add(Text("MERCH TABLE", "shift-title"));
            till = Text("", "shift-till"); board.Add(till);
            header.Add(board);
            shiftClock = Text("1:00", "shift-clock");
            header.Add(shiftClock);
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
            header.Add(controls);

            feedback = Text("", "shift-feedback");
            header.Add(feedback);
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
                var stocked = Art("merch-displays", "pile-image");
                stocked.uv = DisplayUv(i, false);
                pile.Add(stocked);
                var stamp = Element("item-stamp");
                Paper(stamp);
                stamp.Add(Text("", "pile-count"));
                stamp.Add(Text("", "pile-spares"));
                pile.Add(stamp);
                var refill = Button("", () =>
                {
                    if (popup != null || shift == null || !shift.Restock(index)) return;
                    RefreshStock();
                    SetFeedback(item.name + " restocked   /   " + shift.Table[index] + " on the table");
                });
                refill.name = "restock-" + i;
                refill.AddToClassList("refill");
                var tag = Art("merch-displays", "restock-art");
                tag.uv = DisplayUv(i, true);
                refill.Add(tag);
                refill.Add(Text("", "refill-text"));
                pile.Add(refill);
                Draggable(pile, i);
            }
            counter.Add(shelf);
            SetFeedback("DRAG MERCH INTO EACH BAG");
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
                spot.portrait = Art("fans-" + fan.Genre, "customer");
                spot.portrait.name = "customer-" + fan.number;
                spot.portrait.scaleMode = ScaleMode.ScaleAndCrop;
                var frame = Element("fan-frame");
                button.Add(frame);
                frame.Add(spot.portrait);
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
                    if (popup != null || shift == null) return;
                    if (shift.AcceptTrade(fan)) ResolveOrders(fan);
                    else if (shift.LastCall) SetFeedback("Another ticket needs that stock. Click the bag to unpack.", true);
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

        // The jar is narrower than the other displays. Keep each source rectangle
        // inside its printed gutter, with the top row for stock and bottom for refills.
        private static readonly int[] DisplayCuts = { 0, 470, 812, 1296, 1774 };
        private static Rect DisplayUv(int item, bool refill) => Rect.MinMaxRect(
            DisplayCuts[item] / 1774f, refill ? 0 : .5f, DisplayCuts[item + 1] / 1774f, refill ? .5f : 1);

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
                bool canRefill = count == 0 && reserve > 0;
                string status = count > 0 ? "Drag to bag" : canRefill ? "Restock" : shift.Stock[i] > 0 ? "In bags" : "Sold out";
                var item = Merch.Goods[i];
                pile.EnableInClassList("depleted", count == 0 && !canRefill);
                pile.EnableInClassList("empty", count == 0);
                pile.EnableInClassList("refillable", canRefill);
                pile.Q<Label>(className: "pile-count").text = "$" + item.value + " × " + count;
                pile.Q<Label>(className: "pile-spares").text = reserve + " spare";
                var refill = pile.Q<Button>();
                pile.tooltip = refill.tooltip = item.name + " · " + status;
                refill.style.display = count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
                refill.SetEnabled(canRefill);
                // The illustrated tag already says RESTOCK. Only add a label for unavailable stock.
                var notice = refill.Q<Label>(className: "refill-text");
                notice.style.display = canRefill ? DisplayStyle.None : DisplayStyle.Flex;
                notice.text = status;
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
                if (!packed) SetFeedback(shift.LastCall ? "Over the order value! Check the ticket." :
                    "Over the order value! −5 seconds. Check the ticket.", true);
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

        // The five columns are identities. Only change rows as this fan's patience falls.
        private static Rect FaceUv(MerchShift.Fan fan, MerchShift.Expression mood)
        {
            int x = fan.Column;
            int y = (int)mood;
            float inset = fan.Genre == "punk" ? .002f : .004f;
            return Rect.MinMaxRect(x / 5f + .005f, 1 - (y + 1) / 3f + inset,
                (x + 1) / 5f - .005f, 1 - y / 3f - inset);
        }

        private void UpdateClock()
        {
            int seconds = Mathf.CeilToInt(shift.TimeLeft);
            shiftClock.text = $"{seconds / 60}:{seconds % 60:00}";
            shiftClock.EnableInClassList("last-call", seconds <= 10);
            register.text = "$" + shift.Revenue + ".00";
            till.text = $"${shift.Tips} tips   /   {shift.TipChance}% tip chance   /   {shift.Discount}% swaps";
            foreach (var spot in spots)
            {
                var fan = spot.fan;
                spot.time.text = shift.LastCall ? $"${Merch.Value(fan.order)}   /   Last call" :
                    $"${Merch.Value(fan.order)}   /   {Mathf.CeilToInt(fan.seconds)}s";
                spot.fill.parent.style.visibility = shift.LastCall ? Visibility.Hidden : Visibility.Visible;
                spot.fill.style.width = Length.Percent(100 * fan.seconds / shift.Limit);
                var mood = shift.Mood(fan);
                if (spot.mood == mood) continue;
                spot.mood = mood;
                spot.portrait.uv = FaceUv(fan, mood);
                spot.portrait.MarkDirtyRepaint();
                spot.fill.EnableInClassList("frustrated", mood == MerchShift.Expression.Frustrated);
                spot.fill.EnableInClassList("urgent", mood == MerchShift.Expression.Furious);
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
            if (shift.LastCall) return;
            int arrived = shift.Arrived, lost = shift.Lost;
            shift.Tick(dt);
            if (shift.LastCall)
            {
                SyncLine();
                RefreshStock();
                UpdateClock();
                if (shift.Finished)
                {
                    CancelDrag();
                    SetFeedback("Table closed   /   " + shift.Summary);
                    closeDelay = 1.2f;
                }
                else SetFeedback("LAST CALL   /   Finish the remaining orders");
            }
            else if (lost != shift.Lost) ResolveOrders(null);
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
                p.Add(Text("Fans arrive for 60 seconds. Stronger sets bring them faster. At zero, arrivals stop and patience freezes. Finish the remaining orders to close the table."));
                p.Add(Text("Drag from the crate, jar, shirts or posters straight into a fan’s bag. Matching tickets light up. Each ticket shows what’s still needed. Exact orders sell automatically."));
                p.Add(Text("Click any hanging RESTOCK tag to refill that display from your spare stock. The orange register shows your total including tips. Click a bag to return its items."));
                p.Add(Text("Fans get frustrated at half patience and furious with 10% left. Going over the ticket price costs five seconds. Unfinished bags return to stock."));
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
