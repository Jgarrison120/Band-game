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
        private void DraftRoutePicker(VisualElement body)
        {
            activeMap = new PlacematFrame(new RouteMap(draftCountry, draftRoutes, draftRoute), !draftMapOpened && motion);
            body.Add(activeMap); draftMapOpened = true;
            RouteCards(body, draftRoutes, draftRoute, draftVehicle, index => { draftRoute = index; Setup(); });
        }
        private void InternationalRoutePicker()
        {
            var sheet = SetupSheet(null, "Choose a route", Data.Country(Run.country).name + "   /   Your band and supplies carry over.");
            var body = Element("booking-body"); sheet.Add(body);
            activeMap = new PlacematFrame(new RouteMap(Run.country, Run.routeOptions, -1), !Run.mapOpened && motion);
            body.Add(activeMap);
            if (!Run.mapOpened) { Run.mapOpened = true; Save(); }
            RouteCards(body, Run.routeOptions, -1, Run.vehicle, index => Mutate(() => Rules.ChooseRoute(Run, Run.routeOptions[index].id)));
            var nav = Element("booking-nav"); sheet.Add(nav);
            nav.Add(Button("Main menu", Menu)); nav.Add(Text("Select a route to start the next leg.", "booking-summary"));
        }
        private void RouteCards(VisualElement body, List<TourRoute> routes, int selected, string vehicle, Action<int> choose)
        {
            body.AddToClassList("route-layout");
            var row = Element("route-choices"); body.Add(row);
            for (int i = 0; i < routes.Count; i++)
            {
                int index = i; var route = routes[i];
                var card = Choice(row, "route-choice-" + i, route.name + " · " + route.nodes[0].city + " to " + route.finish,
                    selected == i, () => choose(index), "route-choice");
                Paper(card);
                var title = Element("route-caption"); card.Add(title);
                var code = Text((i + 1).ToString("00"), "route-code");
                code.style.backgroundColor = RouteMap.Ink[i]; title.Add(code);
                title.Add(Text(route.name, "route-title"));
                if (selected == i) title.Add(Text("★", "route-star"));
                card.Add(Text(route.nodes[0].city + " → " + route.finish, "route-stops"));
                var main = route.nodes.GroupBy(n => n.depth).Select(g => g.First()).OrderBy(n => n.depth).ToArray();
                int miles = 0;
                for (int j = 1; j < main.Length; j++) miles += TourPlanner.Miles(main[j - 1], main[j]);
                int fuel = Mathf.CeilToInt(miles / (float)Data.Vehicle(vehicle).mpg * 3.45f);
                card.Add(Text(route.stops + " stops · ~" + miles + " mi · ~$" + fuel + " fuel", "route-copy"));
            }
        }
    }
}
