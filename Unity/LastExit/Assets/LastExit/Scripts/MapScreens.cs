using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class LastExitGame
    {
        private bool countryConfirmed;
        private PlacematFrame activeMap;

        private void ChangeDraftCountry(string country)
        {
            if (draftCountry != country) countryConfirmed = false;
            draftCountry = country;
            Setup();
        }

        private void RoutePicker()
        {
            Display("routes", "");
            var routes = Run.routeOptions;
            var board = new RouteMap(Run.country, routes);
            activeMap = new PlacematFrame(board, !Run.mapOpened && motion);
            screen.Add(activeMap);
            if (!Run.mapOpened) { Run.mapOpened = true; Save(); }

            var header = Element("map-toolbar"); board.Add(header);
            header.Add(Art("dds-dinner-logo", "dinner-logo"));
            var location = Element("map-location"); header.Add(location);
            location.Add(Text($"LEG {Run.legNumber:00}    /    {Data.Country(Run.country).name.ToUpperInvariant()}    /    {Rules.Terms(Run).name.ToUpperInvariant()}", "map-print-caption"));
            location.Add(Text("CHOOSE YOUR ROUTE", "map-country-title"));
            location.Add(Text("Hover to trace each route. Choose a ticket to start the drive.", "map-progress"));
            var links = Element("map-print-links"); header.Add(links);
            links.Add(Button("Band & gear", () => Inventory("band")));
            links.Add(Button("Settings", Settings));
            links.Add(Button("Main menu", Menu));
            header.Add(Element("map-print-rule"));

            var row = Element("route-choices"); board.Add(row);
            for (int i = 0; i < routes.Count; i++)
            {
                int index = i; var route = routes[i];
                var card = Choice(row, "route-choice-" + i, route.name, false,
                    () => Mutate(() => Rules.ChooseRoute(Run, route.id)), "route-choice");
                card.style.borderTopColor = RouteMap.Ink[i];
                var code = Text((i + 1).ToString("00"), "route-code");
                code.style.backgroundColor = RouteMap.Ink[i]; card.Add(code);
                var info = Element("route-info"); card.Add(info);
                info.Add(Text(route.nodes[0].city + " → " + route.finish, "route-title"));
                var main = route.nodes.GroupBy(n => n.depth).Select(g => g.First()).ToArray();
                int miles = 0;
                for (int j = 1; j < main.Length; j++) miles += TourPlanner.Miles(main[j - 1], main[j]);
                int fuel = Mathf.CeilToInt(miles / (float)Rules.Mpg(Run) * 3.45f);
                info.Add(Text($"{route.stops} stops  ·  ~{miles} mi  ·  ~${fuel} fuel", "route-copy"));
                card.RegisterCallback<PointerEnterEvent>(_ => board.Highlight(index));
                card.RegisterCallback<PointerLeaveEvent>(_ => board.Highlight(-1));
                card.RegisterCallback<FocusInEvent>(_ => board.Highlight(index));
                card.RegisterCallback<FocusOutEvent>(_ => board.Highlight(-1));
            }
        }
    }
}
