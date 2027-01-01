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
            public Button target;
            public Image portrait;
            public Label ticket, time;
            public VisualElement fill;
        }

        private readonly System.Collections.Generic.List<CounterSpot> spots = new System.Collections.Generic.List<CounterSpot>();
        private VisualElement counter, line, bagCard, bagTarget, dragged, dragSource;
        private Label till, feedback;
        private int pointer, movingItem;
        private float closeDelay;
        private bool started;
        private readonly VisualElement[] piles = new VisualElement[4];
        private readonly Button[] boxes = new Button[4];
        private readonly bool[] opened = new bool[4];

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
            started = false;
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

            line = Element("fan-line"); counter.Add(line);
            spots.Clear();
            SyncLine();

            var shelf = Element("merch-shelf");
            for (int i = 0; i < Merch.Goods.Length; i++)
            {
                int index = i;
                opened[i] = false;
                var column = Element("merch-column");
                var item = Merch.Goods[i];
                column.Add(Text(item.name + "  $" + item.value, "item-stamp"));
                piles[i] = Element("merch-pile");
                piles[i].name = "pile-" + i;
                Draggable(piles[i], i);
                column.Add(piles[i]);
                void OpenBox()
                {
                    if (!shift.Restock(index)) return;
                    opened[index] = started = true;
                    RefreshStock();
                }
                piles[i].RegisterCallback<ClickEvent>(e =>
                {
                    if (shift != null && shift.Table[index] == 0 && piles[index].worldBound.Contains(e.position)) OpenBox();
                });
                boxes[i] = Button("", OpenBox);
                boxes[i].name = "box-" + i;
                boxes[i].AddToClassList("merch-box");
                column.Add(boxes[i]);
                shelf.Add(column);
            }
            counter.Add(shelf);
            bagCard = Element("bag-card");
            bagCard.name = "bag-contents";
            counter.Add(bagCard);
            bagTarget = Element("bag-target");
            bagTarget.name = "bag";
            bagTarget.Add(MerchArt("props", 2, "bag-image"));
            Draggable(bagTarget, -1);
            counter.Add(bagTarget);
            feedback = Text("", "shift-feedback");
            counter.Add(feedback);
            shift.Next();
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
                var button = Button("", () =>
                {
                    if (popup == null && shift != null && shift.Select(fan)) RefreshStock();
                });
                button.name = "fan-" + fan.number;
                button.AddToClassList("fan-spot"); line.Add(button);
                spot.target = button;
                var card = Element("order-card"); Paper(card); button.Add(card);
                spot.ticket = Text("", "ticket"); card.Add(spot.ticket);
                spot.time = Text("", "patience-text"); card.Add(spot.time);
                var track = Element("patience"); card.Add(track);
                spot.fill = Element("patience-fill"); track.Add(spot.fill);
                spot.portrait = Customer(fan.portrait);
                spot.portrait.name = "customer-" + fan.number;
                button.Add(spot.portrait);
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
                spot.ticket.text = Merch.List(fan.order);
                spot.target.EnableInClassList("serving", fan == shift.Active);
                spot.target.EnableInClassList("matched", MerchShift.Matches(shift.Stock, fan.order, shift.Bag));
            }
            bagCard.Clear();
            bagCard.Add(Text(shift.Trade ? $"BAG ${Merch.Value(shift.Bag)}   /   OFFER ${shift.Payout}" :
                "IN THE BAG    /    $" + Merch.Value(shift.Bag), "bag-heading"));
            bool empty = shift.Bag.Sum() == 0;
            if (empty) bagCard.Add(Text("Drag items into the bag", "bag-hint"));
            for (int i = 0; i < Merch.Goods.Length; i++)
            {
                var item = Merch.Goods[i];
                int count = shift.Table[i], reserve = shift.Reserve(i);
                var pile = piles[i];
                pile.Clear();
                if (count > 0)
                {
                    pile.Add(MerchArt("goods", i, "pile-image"));
                    pile.Add(Text("×" + count, "pile-count"));
                }
                else pile.Add(Text(reserve > 0 ? (opened[i] ? "Restock" : "Open box") :
                    shift.Stock[i] > 0 ? "In bag" : "Sold out", "pile-empty"));
                var box = boxes[i];
                box.Clear();
                box.Add(MerchArt("props", opened[i] ? 1 : 0, "box-image"));
                box.Add(Text("Box ×" + reserve, "box-count"));
                box.SetEnabled(reserve > 0 && shift.Space(i) > 0);
                box.tooltip = item.name + " · " + reserve + " left in box";
                if (shift.Bag[i] == 0) continue;
                int index = i;
                var remove = Button("−   " + item.name + " ×" + shift.Bag[i], () =>
                {
                    shift.Remove(index); RefreshStock();
                });
                remove.name = "remove-" + i;
                remove.tooltip = "Remove one " + item.name.ToLowerInvariant();
                bagCard.Add(remove);
            }
            bagTarget.EnableInClassList("bag-ready", shift.Correct);
            bool wrong = shift.Waiting && shift.WrongItem;
            bagCard.EnableInClassList("wrong-item", wrong);
            if (!shift.Waiting) return;
            if (!started) SetFeedback($"Open a box to restock. Drag items into the bag, then drop it on any fan.   /   {shift.TipChance}% tip chance");
            else if (wrong)
                SetFeedback("Check the order. Drop the bag on a matching fan or click a packed item to take it out.", true);
            else if (shift.Trade)
                SetFeedback("Equal-value trade! Fan offers $" + shift.Payout + " after discount. Drag the bag to accept.");
            else if (!empty)
                SetFeedback(shift.Correct ? "Order ready! Drag the bag to the customer." :
                    shift.HasShortage ? "Sold out! Match the requested price with other items." :
                    "Check the order. Click a line in the bag list to remove one item.");
            else
                SetFeedback(shift.HasShortage ? "Sold out! Substitute other items for the exact dollar amount." :
                    "Drag stock into the bag. Click a fan to switch orders or drop the bag on them.");
        }

        private void Draggable(VisualElement source, int item)
        {
            bool bag = item < 0;
            source.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || shift == null || !shift.Waiting || popup != null || dragged != null ||
                    (bag ? shift.Bag.Sum() == 0 : shift.Table[item] == 0)) return;
                dragSource = source; pointer = e.pointerId; movingItem = item;
                source.CapturePointer(pointer);
                dragged = MerchArt(bag ? "props" : "goods", bag ? 2 : item, "merch-drag");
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
                var order = bag ? spots.FirstOrDefault(s => s.target.worldBound.Contains(e.position)) : null;
                bool delivered = bag ? order != null : bagTarget.worldBound.Contains(e.position);
                CancelDrag();
                if (!delivered || popup != null || shift == null || !shift.Waiting) return;
                if (!bag)
                {
                    if (shift.Pack(item)) RefreshStock();
                }
                else if (shift.Select(order.fan))
                {
                    bool sold = shift.HandOver();
                    if (sold || !shift.Waiting) ResolveOrders(sold ? order.fan : null);
                    else
                    {
                        RefreshStock();
                        SetFeedback("Wrong order! −5 seconds. Click an item in the bag list to take it out.", true);
                        UpdateClock();
                    }
                }
                e.StopPropagation();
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
            if (movingItem >= 0) bagTarget.EnableInClassList("drop-here", bagTarget.worldBound.Contains(point));
            else foreach (var spot in spots)
                spot.target.EnableInClassList("drop-here", spot.target.worldBound.Contains(point));
        }
        private void CancelDrag()
        {
            if (dragSource == null) return;
            var source = dragSource;
            dragSource = null;
            if (source.HasPointerCapture(pointer)) source.ReleasePointer(pointer);
            dragged.RemoveFromHierarchy(); dragged = null;
            foreach (var spot in spots) spot.target.RemoveFromClassList("drop-here");
            bagTarget.RemoveFromClassList("drop-here");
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
                shift.Next();
                RefreshStock();
                UpdateClock();
            }
            else UpdateClock();
        }

        private void ResolveOrders(MerchShift.Fan served)
        {
            if (!shift.Waiting) CancelDrag();
            SyncLine();
            shift.Next();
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
                p.Add(Text("Open a box to put its items on the table. Click again to restock when the stack runs low."));
                p.Add(Text("Drag each item into the bag. Click an item at the top to put it back. Drag the bag to the fan to sell."));
                p.Add(Text("Fans join from the left and move right as spots open. Each clock starts on arrival. Serve anyone in line. Green tickets accept the bag. Strong shows mean bigger tips on exact orders and smaller discounts for equal-value swaps."));
                p.Add(Text("A wrong handoff costs 5 seconds. At zero the fan leaves and the goods go back into stock."));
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
