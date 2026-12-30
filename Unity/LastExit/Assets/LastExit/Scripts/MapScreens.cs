using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class LastExitGame
    {
        private List<TourRoute> draftRoutes;
        private int draftRoute = -1;
        private bool countryConfirmed, draftMapOpened;
        private PlacematFrame activeMap;
        private bool ValidRoute() => draftRoutes != null && draftRoute >= 0 && draftRoute < draftRoutes.Count && draftRoutes[draftRoute].country == draftCountry;
        private void ChangeDraftCountry(string country)
        {
            if (draftCountry != country)
            {
                draftCountry = country; draftRoutes = null; draftRoute = -1;
                countryConfirmed = false; draftMapOpened = false;
            }
            Setup();
        }
        private void DraftRoutePicker()
        {
            if (!countryConfirmed || draftRoutes == null) { setupStep--; Setup(); return; }
            Display("setup", "Choose your route", Data.Country(draftCountry).name + " · Touring map");
            screen.Add(Text("Choose one itinerary. Each stop offers local branches for shows, shops and surprises.", "muted"));
            activeMap = new PlacematFrame(new RouteMap(draftCountry, draftRoutes, draftRoute), !draftMapOpened && motion);
            screen.Add(activeMap); draftMapOpened = true;
            RouteCards(draftRoutes, draftRoute, draftVehicle, index => { draftRoute = index; DraftRoutePicker(); });
            var buttons = Actions(screen);
            buttons.Add(Button("Previous", () => { setupStep--; Setup(); }));
            buttons.Add(Button("Next", () => { setupStep++; Setup(); }, true, ValidRoute()));
        }
        private void InternationalRoutePicker()
        {
            Display("routes", "Choose your international route", Data.Country(Run.country).name + " · Leg " + Run.legNumber);
            screen.Add(Text("Your band and supplies carry over. Pick the next itinerary before leaving for the first stop.", "muted"));
            activeMap = new PlacematFrame(new RouteMap(Run.country, Run.routeOptions, -1), !Run.mapOpened && motion);
            screen.Add(activeMap);
            if (!Run.mapOpened) { Run.mapOpened = true; Save(); }
            RouteCards(Run.routeOptions, -1, Run.vehicle, index => Mutate(() => Rules.ChooseRoute(Run, Run.routeOptions[index].id)));
            var actions = Actions(screen); actions.Add(Button("Main menu", Menu));
        }
        private void RouteCards(List<TourRoute> routes, int selected, string vehicle, Action<int> choose)
        {
            var row = Element("route-choices"); screen.Add(row);
            for (int i = 0; i < routes.Count; i++)
            {
                int index = i; var route = routes[i];
                var card = Button("", () => choose(index), selected == i); card.name = "route-choice-" + i;
                card.AddToClassList("route-choice"); card.EnableInClassList("selected", selected == i);
                var color = RouteMap.Ink[i]; card.style.borderLeftColor = color; card.style.borderLeftWidth = 5;
                card.Add(Text((i + 1) + " · " + route.name, "route-title"));
                card.Add(Text(route.nodes[0].city + " → " + route.finish, "route-copy"));
                var main = route.nodes.GroupBy(n => n.depth).Select(g => g.First()).OrderBy(n => n.depth).ToArray();
                int miles = 0;
                for (int j = 1; j < main.Length; j++) miles += TourPlanner.Miles(main[j - 1], main[j]);
                int fuel = Mathf.CeilToInt(miles / (float)Data.Vehicle(vehicle).mpg * 3.45f);
                card.Add(Text(route.stops + " stops · ~" + miles + " mi · ~$" + fuel + " fuel", "route-copy"));
                card.tooltip = route.name + " · " + route.nodes[0].city + " to " + route.finish;
                row.Add(card);
            }
        }
    }
}
