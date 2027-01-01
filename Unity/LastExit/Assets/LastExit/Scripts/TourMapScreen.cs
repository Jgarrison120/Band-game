using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class LastExitGame
    {
        private VisualElement stopCard;
        private int hoveredStop = -1;

        private void TourMapScreen()
        {
            var current = Rules.Current(Run);
            Display("map", "");
            var board = new RouteMap(Run, Rules);
            activeMap = new PlacematFrame(board, !Run.mapOpened && motion); screen.Add(activeMap);
            if (!Run.mapOpened) { Run.mapOpened = true; Save(); }
            foreach (var stop in Run.nodes)
            {
                if (stop.id != Run.pos && stop.depth <= current.depth && !Run.path.Contains(stop.id)) continue;
                bool next = current.links.Contains(stop.id), allowed = Rules.CanTravel(Run, stop.id);
                int icon = stop.type switch { "start" => 0, "show" => 1, "shop" => 2, "event" => 3, _ => 4 };
                if (stop.id == Run.pos && stop.type != "start") icon = 5;
                var pin = Button("", () => { if (popup != null) return; if (allowed) Travel(stop.id); else if (next) Mutate(() => Rules.MissFinale(Run, stop.id)); }, false, next);
                pin.name = "tour-stop-" + stop.id; pin.tooltip = "";
                pin.AddToClassList("map-stop"); pin.EnableInClassList("next-stop", next);
                pin.EnableInClassList("current-stop", stop.id == Run.pos); pin.EnableInClassList("visited-stop", Run.path.Contains(stop.id));
                pin.EnableInClassList("locked-stop", next && !allowed);
                if (!next) pin.pickingMode = PickingMode.Ignore;
                var face = Art("map-pins", "pin-face");
                face.uv = new Rect(icon % 3 / 3f, icon < 3 ? .5f : 0, 1f / 3, .5f);
                pin.Add(face);
                var badge = Text(stop.depth.ToString("00"), "stop-number"); badge.pickingMode = PickingMode.Ignore; pin.Add(badge);
                if (next)
                {
                    pin.RegisterCallback<PointerEnterEvent>(_ => ShowStopCard(stop, pin));
                    pin.RegisterCallback<PointerLeaveEvent>(_ => { if (hoveredStop == stop.id) HideStopCard(); });
                    pin.RegisterCallback<FocusInEvent>(_ => ShowStopCard(stop, pin));
                    pin.RegisterCallback<FocusOutEvent>(_ => { if (hoveredStop == stop.id) HideStopCard(); });
                }
                board.AddStop(pin, stop);
            }
            // Keep the printed header on the paper itself, including during the unroll.
            var toolbar = Element("map-toolbar"); board.Add(toolbar);
            toolbar.Add(Art("dds-dinner-logo", "dinner-logo"));
            var location = Element("map-location"); toolbar.Add(location);
            location.Add(Text("ROADSIDE TOURING GUIDE", "map-print-caption"));
            location.Add(Text(Data.Country(Run.country).name.ToUpperInvariant(), "map-country-title"));
            location.Add(Text($"Stop {current.depth}/{Run.nodes.Last().depth} · {current.city} → {Run.nodes.Last().city}", "map-progress"));
            var funds = Element("map-funds"); toolbar.Add(funds);
            void Tally(string caption, string value)
            {
                var cell = Element("map-tally"); funds.Add(cell);
                cell.Add(Text(caption, "map-print-caption")); cell.Add(Text(value, "map-tally-value"));
            }
            Tally("CASH", "$" + Math.Max(0, Run.cash)); Tally("FANS", Run.fans.ToString()); Tally("BAND", Run.crew.Count + "/" + Run.capacity);
            var menu = Element("map-print-menu"); toolbar.Add(menu);
            menu.Add(Text("— THE TOUR DESK —", "map-print-caption"));
            var links = Element("map-print-links"); menu.Add(links);
            links.Add(Button("Band & gear", () => Inventory("band")));
            links.Add(Button("Booking contract", ContractPopup));
            if (Rules.AtDesk(Run)) links.Add(Button("Final booking desk", BookingDesk, true));
            links.Add(Button("Settings", Settings)); links.Add(Button("Main menu", Menu));
            var rule = Element("map-print-rule"); rule.pickingMode = PickingMode.Ignore; toolbar.Add(rule);
            var hint = Text("★  Hover a highlighted stop for details. Click the stop to travel.  ★", "map-instruction"); hint.pickingMode = PickingMode.Ignore; board.Add(hint);
        }
        private void ShowStopCard(Stop stop, Button pin)
        {
            if (popup != null) return;
            HideStopCard(); hoveredStop = stop.id;
            stopCard = Element("map-stop-card"); stopCard.name = "stop-hover-card"; stopCard.pickingMode = PickingMode.Ignore;
            void Line(string text, string classes)
            { var label = Text(text, classes); label.pickingMode = PickingMode.Ignore; stopCard.Add(label); }
            Line(stop.city + ", " + stop.abbr, "stop-card-title");
            string kind = stop.type == "shop" ? Data.shops.First(s => s.id == stop.shop).name : stop.type == "show" ? "Live show" : stop.type == "final" ? "Final stage" : "Detour";
            Line("STOP " + stop.depth + " · " + kind.ToUpperInvariant(), "stop-card-kind");
            var trip = Rules.TravelCost(Run, stop);
            Line("Fuel $" + trip.cost + " · ~" + trip.miles + " miles · " + trip.fatigue + " travel fatigue", "stop-card-trip");
            if (stop.type == "show" || stop.type == "final")
            {
                Line("Likes " + string.Join(" / ", stop.likes.Select(id => Data.Genre(id).name)), "stop-card-body");
                Line("Less into " + string.Join(" / ", stop.dislikes.Select(id => Data.Genre(id).name)), "stop-card-body");
            }
            else if (stop.type == "shop")
                Line(string.Join(", ", Data.shops.First(s => s.id == stop.shop).items.Select(id => Data.Product(id).name)), "stop-card-body");
            else Line("An unknown roadside encounter. It could help the band or complicate the tour.", "stop-card-body");
            bool allowed = Rules.CanTravel(Run, stop.id);
            if (!allowed && stop.type == "final")
                Line("Still needed: " + string.Join(" · ", Rules.Goals(Run, trip.cost).Where(g => !g.Met).Select(g => g.name + " " + g.value + "/" + g.target)), "stop-card-body");
            Line(allowed ? "Click this stop to travel" : "Click ends tour · missing requirements", "stop-card-hint");
            var card = stopCard; screen.Add(card);
            void PositionCard()
            {
                if (card.parent == null || pin.panel == null) return;
                Vector2 point = screen.WorldToLocal(pin.worldBound.center);
                float width = float.IsNaN(card.resolvedStyle.width) ? 310 : card.resolvedStyle.width;
                float height = float.IsNaN(card.resolvedStyle.height) ? 230 : card.resolvedStyle.height;
                float x = point.x + 33; if (x + width > screen.resolvedStyle.width - 14) x = point.x - width - 33;
                card.style.left = Mathf.Clamp(x, 12, Mathf.Max(12, screen.resolvedStyle.width - width - 12));
                card.style.top = Mathf.Clamp(point.y - height / 2, 88, Mathf.Max(88, screen.resolvedStyle.height - height - 16));
            }
            card.RegisterCallback<GeometryChangedEvent>(_ => PositionCard()); PositionCard();
        }
        private void HideStopCard()
        { stopCard?.RemoveFromHierarchy(); stopCard = null; hoveredStop = -1; }
    }
}
