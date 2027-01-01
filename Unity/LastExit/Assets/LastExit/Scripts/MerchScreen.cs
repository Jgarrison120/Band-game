using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class LastExitGame
    {
        private MerchShift shift;
        private VisualElement queue;
        private int waitingCount;
        private VisualElement counter, orderCard, bagCard, bagTarget, timerFill, dragged, dragSource;
        private Image customer;
        private Texture2D happyFans, upsetFans;
        private Label timerText, till, feedback, ticket;
        private int pointer, movingItem, firstFan, currentFan;
        private float walk;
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
            firstFan = UnityEngine.Random.Range(0, 4);
            counter = Element("counter");
            counter.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("LastExit/Art/merch-venue"));
            screen.Add(counter);

            customer = MerchArt("customers", firstFan, "customer");
            happyFans = (Texture2D)customer.image;
            upsetFans = Resources.Load<Texture2D>("LastExit/Art/merch-upset");
            customer.name = "customer";
            counter.Add(customer);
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

            orderCard = Element("order-card"); Paper(orderCard);
            ticket = Text("", "ticket"); orderCard.Add(ticket);
            timerText = Text("", "patience-text"); orderCard.Add(timerText);
            var track = Element("patience");
            timerFill = Element("patience-fill"); track.Add(timerFill); orderCard.Add(track);
            counter.Add(orderCard);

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
            queue = Element("fan-queue");
            counter.Add(queue);
            BeginOrder();
            root.Focus();
        }

        private void BeginOrder()
        {
            shift.Next();
            ShowOrders();
        }

        private void ShowOrders()
        {
            waitingCount = shift.Line.Count;
            queue.Clear();
            foreach (var fan in shift.Line.Where(f => f != shift.Active))
            {
                var button = Button("", () => { if (shift != null && shift.Select(fan)) ShowOrders(); });
                button.name = "fan-" + fan.number;
                button.userData = fan;
                button.Add(MerchArt("customers", (firstFan + fan.number) % 4, "queue-face"));
                button.Add(Text(Merch.List(fan.order), "queue-order"));
                button.Add(Text("", "queue-time"));
                queue.Add(button);
            }
            int ordinal = shift.Active.number;
            currentFan = (firstFan + ordinal) % 4;
            ticket.text = Merch.List(shift.Order) + "   /   $" + Merch.Value(shift.Order);
            walk = motion && !started ? .68f : 0;
            customer.style.translate = new Translate(Length.Percent(walk > 0 ? -230 : 0), 0);
            SetFeedback(shift.HasShortage ? "Sold out! Substitute other items for the exact dollar amount." :
                started ? "Pack the order, then drag the bag to the customer." : "Click a box to stock the table and start the clock. Drag items into the bag.");
            RefreshStock();
            UpdateClock();
        }

        private void SetFeedback(string message, bool angry = false)
        {
            feedback.text = message;
            feedback.EnableInClassList("angry", angry);
            customer.image = angry ? upsetFans : happyFans;
            // Changing the texture can reset Image.uv. Both sheets share one portrait index per order.
            customer.uv = MerchUv("customers", currentFan);
        }

        private void RefreshStock()
        {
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
            if (wrong)
                SetFeedback("Wrong items! Match the total for a discounted trade, or click a line to remove one.", true);
            else if (shift.Trade)
                SetFeedback("Equal-value trade! Fan offers $" + shift.Payout + " after discount. Drag the bag to accept.");
            else if (!empty)
                SetFeedback(shift.Correct ? "Order ready! Drag the bag to the customer." :
                    shift.HasShortage ? "Sold out! Match the requested price with other items." :
                    "Check the order. Click a line in the bag list to remove one item.");
            else if (started)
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
                var order = bag ? queue.Children().FirstOrDefault(el => el.worldBound.Contains(e.position)) : null;
                bool delivered = order != null || (bag ? customer : bagTarget).worldBound.Contains(e.position);
                CancelDrag();
                if (!delivered || popup != null || shift == null || !shift.Waiting) return;
                if (order != null && shift.Select((MerchShift.Fan)order.userData)) ShowOrders();
                if (!bag)
                {
                    if (shift.Pack(item)) RefreshStock();
                }
                else if (shift.HandOver()) Depart(true);
                else if (!shift.Waiting) Depart(false);
                else
                {
                    SetFeedback("Wrong order! −5 seconds. Click an item in the bag list to take it out.", true);
                    UpdateClock();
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
            var target = movingItem < 0 ? customer : bagTarget;
            target.EnableInClassList("drop-here", target.worldBound.Contains(point));
            if (movingItem < 0)
                foreach (var row in queue.Children()) row.EnableInClassList("drop-here", row.worldBound.Contains(point));
        }
        private void CancelDrag()
        {
            if (dragSource == null) return;
            var source = dragSource;
            dragSource = null;
            if (source.HasPointerCapture(pointer)) source.ReleasePointer(pointer);
            dragged.RemoveFromHierarchy(); dragged = null;
            foreach (var row in queue.Children()) row.RemoveFromClassList("drop-here");
            customer.RemoveFromClassList("drop-here");
            bagTarget.RemoveFromClassList("drop-here");
        }

        private void UpdateClock()
        {
            timerText.text = started ? $"Patience   {Mathf.CeilToInt(shift.Seconds)}s" : "Open a box to start  /  " + shift.TipChance + "% tip chance";
            timerFill.style.width = Length.Percent(Mathf.Min(100, 100 * shift.Seconds / shift.Limit));
            timerFill.EnableInClassList("urgent", shift.Seconds <= 7);
            till.text = $"${shift.Revenue} earned   /   ${shift.Tips} tips   /   {shift.Discount}% swaps";
            int index = 0;
            foreach (var fan in shift.Line)
                if (fan != shift.Active) queue[index++].Q<Label>(className: "queue-time").text = Mathf.CeilToInt(fan.seconds) + "s";
        }

        private void UpdateMerch(float dt)
        {
            if (walk > 0)
            {
                walk = Mathf.Max(0, walk - dt);
                bool arriving = shift.Waiting;
                float t = 1 - walk / (arriving ? .68f : .95f);
                if (motion)
                {
                    float stride = Mathf.Sin(t * Mathf.PI * 4);
                    float x = arriving ? -(1 - t) * (1 - t) : t * t;
                    customer.style.translate = new Translate(Length.Percent(230 * x), 5 * Mathf.Abs(stride));
                    customer.style.rotate = new Rotate(Angle.Degrees(2 * stride));
                }
                if (walk == 0 && !arriving)
                {
                    if (shift.Finished) CloseShift();
                    else BeginOrder();
                }
                return;
            }
            if (!started || !shift.Waiting) return;
            shift.Tick(dt);
            if (!shift.Waiting) Depart(false);
            else if (waitingCount != shift.Line.Count) ShowOrders();
            else UpdateClock();
        }

        private void Depart(bool served)
        {
            CancelDrag(); queue.Clear(); RefreshStock();
            walk = .95f;
            ticket.text = served ? "Thanks!   +$" + shift.LastSale + (shift.LastTip > 0 ? "  /  $" + shift.LastTip + " tip" : "") : "Forget it. I'm leaving!";
            timerText.text = served ? "Order complete" : "Time ran out";
            timerFill.style.width = Length.Percent(0);
            till.text = $"{shift.Served} served   ·   " + "$" + shift.Revenue + " sold";
            SetFeedback(served ? "Sale complete. Keep the stacks topped up." :
                "They got tired of waiting. The items are back in stock.", !served);
        }

        private void MerchHelp()
        {
            CancelDrag();
            ShowPopup("Merch table paused", p =>
            {
                p.Add(Text("Open a box to put its items on the table. Click again to restock when the stack runs low."));
                p.Add(Text("Drag each item into the bag. Click a line above the bag to remove one item. Drag the bag to the fan to sell."));
                p.Add(Text("Click a waiting fan to switch orders. Everyone has a clock. Strong shows mean bigger tips on exact orders and smaller discounts for equal-value swaps."));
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
