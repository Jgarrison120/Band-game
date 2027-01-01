using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LastExit
{
    public sealed class TourPlanner
    {
        private readonly Catalog data;
        private readonly System.Random random;
        public TourPlanner(Catalog data, System.Random random) { this.data = data; this.random = random; }
        private T Pick<T>(IList<T> values) => values[random.Next(values.Count)];
        private List<T> Shuffle<T>(IEnumerable<T> values) => values.OrderBy(_ => random.Next()).ToList();

        public List<TourRoute> Options(string country, int leg)
        {
            string[] finales = country == "US" ? new[] { "Los Angeles", "New York", "Miami" } : new[] { "Vancouver", "Toronto", "Montreal" };
            var atlas = MapAtlas.Load().Country(country);
            var starts = new HashSet<string>(); var options = new List<TourRoute>();
            float span = atlas.places.Max(a => atlas.places.Max(b => Vector2.Distance(a.Position, b.Position)));
            foreach (string city in finales)
            {
                var end = atlas.places.First(p => p.city == city);
                int dates = random.Next(leg == 1 ? 10 : 13, leg == 1 ? 13 : 16);
                var origins = atlas.places.Where(p => p.abbr != end.abbr && !starts.Contains(p.city) &&
                    Vector2.Distance(p.Position, end.Position) > span * .4f && Interior(atlas, p, end).Count >= dates - 1).ToList();
                if (origins.Count == 0) origins = atlas.places.Where(p => p.city != city && !starts.Contains(p.city) && Interior(atlas, p, end).Count >= dates - 1).ToList();
                // Compare a few random departures so sparse regions don't force a zigzag across the map.
                var main = Shuffle(origins).Take(4).Select(p => Itinerary(atlas, p, end, dates))
                    .OrderBy(path => path.cost).First().places;
                starts.Add(main[0].city);
                var route = new TourRoute { country = country, name = end.region + " finale", finish = end.city,
                    stops = dates, seed = random.Next(), id = country + "-" + end.abbr + "-" + random.Next() };
                route.nodes = Build(atlas, main);
                options.Add(route);
            }
            return options;
        }
        private static float Progress(MapPlace p, MapPlace start, MapPlace end)
        {
            Vector2 direction = end.Position - start.Position;
            return direction.sqrMagnitude < .01f ? -1 : Vector2.Dot(p.Position - start.Position, direction) / direction.sqrMagnitude;
        }
        private static List<MapPlace> Interior(MapCountry atlas, MapPlace start, MapPlace end) => atlas.places
            .Where(p => p != start && p != end && Progress(p, start, end) > .001f && Progress(p, start, end) < .999f)
            .OrderBy(p => Progress(p, start, end)).ToList();
        // Minimize the whole drive, including the last hop. A small spacing penalty keeps
        // stops near evenly spaced points along the line from departure to finale.
        private static (MapPlace[] places, float cost) Itinerary(MapCountry atlas, MapPlace start, MapPlace end, int dates)
        {
            var towns = Interior(atlas, start, end);
            towns.Insert(0, start);
            towns.Add(end);
            int last = towns.Count - 1;
            var cost = new float[dates + 1, towns.Count];
            var previous = new int[dates + 1, towns.Count];
            for (int depth = 1; depth <= dates; depth++)
            {
                Vector2 aim = Vector2.Lerp(start.Position, end.Position, (float)depth / dates);
                for (int i = depth == dates ? last : depth; i <= last - (dates - depth); i++)
                {
                    float best = float.PositiveInfinity;
                    for (int j = depth - 1; j < i && (depth > 1 || j == 0); j++)
                    {
                        float drive = cost[depth - 1, j] + Vector2.Distance(towns[j].Position, towns[i].Position);
                        if (drive >= best) continue;
                        best = drive;
                        previous[depth, i] = j;
                    }
                    cost[depth, i] = best + .5f * Vector2.Distance(towns[i].Position, aim);
                }
            }
            var path = new MapPlace[dates + 1];
            int cursor = last;
            for (int depth = dates; depth >= 0; depth--)
            {
                path[depth] = towns[cursor];
                cursor = previous[depth, cursor];
            }
            return (path, cost[dates, last] / Vector2.Distance(start.Position, end.Position));
        }

        private List<Stop> Build(MapCountry atlas, MapPlace[] main)
        {
            int dates = main.Length - 1;
            var start = main[0];
            var end = main[dates];
            var nodes = new List<Stop>();
            var shops = Shuffle(data.shops.Where(s => s.id != "press").Select(s => s.id)); int shopIndex = 0;
            int pressDate = Pick(new[] { 2, 6 });
            var remaining = Interior(atlas, start, end).Except(main).ToList();
            for (int depth = 0; depth <= dates; depth++)
            {
                var places = new List<MapPlace> { main[depth] };
                // Two branching dates, then a reunion. Keep the first and last drives simple.
                if (depth >= 2 && depth <= dates - 2 && depth % 3 != 1)
                {
                    float t = Progress(main[depth], start, end);
                    float low = (Progress(main[depth - 1], start, end) + t) / 2;
                    float high = (Progress(main[depth + 1], start, end) + t) / 2;
                    var alternative = remaining.Where(p => Progress(p, start, end) >= low && Progress(p, start, end) <= high &&
                        Vector2.Distance(p.Position, main[depth].Position) < 90)
                        .OrderBy(p => Vector2.Distance(p.Position, main[depth].Position)).FirstOrDefault();
                    // Sparse stretches offer two different venues in town instead of a long drive off course.
                    places.Add(alternative ?? main[depth]);
                    if (alternative != null) remaining.Remove(alternative);
                }
                string primary = depth % 4 == 2 ? "shop" : depth % 4 == 3 ? "event" : "show";
                var types = new[] { primary, primary == "shop" ? "show" : primary == "event" ? "shop" : Pick(new[] { "shop", "event" }) };
                for (int i = 0; i < places.Count; i++)
                {
                    var place = places[i]; var tastes = Shuffle(data.genres.Select(g => g.id));
                    string type = depth == 0 ? "start" : depth == dates ? "final" : types[i];
                    nodes.Add(new Stop { id = nodes.Count, depth = depth, city = place.city, region = place.region, abbr = place.abbr,
                        x = place.x, y = place.y, latitude = place.latitude, longitude = place.longitude, type = type,
                        shop = type != "shop" ? "" : depth == pressDate ? "press" : shops[shopIndex++ % shops.Count],
                        encounter = type == "event" ? Pick(new[] { "flat", "hitch", "merch", "seat", "lost", "session", "scene", "demo" }) : "",
                        effect = Pick(new[] { "Heckler", "Sprained knee", "House crowd" }), story = random.Next(3),
                        recruit = random.Next(data.members.Length), sceneGenre = Pick(data.genres).id, recruitGenre = Pick(data.genres).id,
                        likes = tastes.Take(2).ToList(), dislikes = tastes.Skip(2).Take(1).ToList(),
                        songStock = Shuffle(data.tracks).Take(3).Select(t => t.id).ToList(), songReward = Pick(data.tracks).id });
                }
            }
            foreach (var node in nodes) node.links = nodes.Where(n => n.depth == node.depth + 1).Select(n => n.id).ToList();
            return nodes;
        }
        public static int Miles(Stop a, Stop b)
        {
            double lat1 = a.latitude * Math.PI / 180, lat2 = b.latitude * Math.PI / 180;
            double dlat = lat2 - lat1, dlon = (b.longitude - a.longitude) * Math.PI / 180;
            double h = Math.Pow(Math.Sin(dlat / 2), 2) + Math.Cos(lat1) * Math.Cos(lat2) * Math.Pow(Math.Sin(dlon / 2), 2);
            double miles = 3958.8 * 2 * Math.Asin(Math.Sqrt(Math.Min(1, h))) * 1.18;
            return Math.Max(5, (int)Math.Round(miles / 5) * 5);
        }
    }
}
