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
                var start = Pick(origins); starts.Add(start.city);
                var route = new TourRoute { country = country, name = end.region + " finale", finish = end.city,
                    stops = dates, seed = random.Next(), id = country + "-" + end.abbr + "-" + random.Next() };
                route.nodes = Build(atlas, start, end, dates);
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
        private List<Stop> Build(MapCountry atlas, MapPlace start, MapPlace end, int dates)
        {
            var nodes = new List<Stop>();
            var shops = Shuffle(data.shops.Where(s => s.id != "press").Select(s => s.id)); int shopIndex = 0;
            int pressDate = Pick(new[] { 2, 6 });
            // Reserve the complete primary itinerary first. Side branches must not consume a later tour date's city.
            var interior = Interior(atlas, start, end); var main = new List<MapPlace> { start };
            Vector2 previous = start.Position;
            for (int depth = 1; depth < dates; depth++)
            {
                int lo = (depth - 1) * interior.Count / (dates - 1), hi = depth * interior.Count / (dates - 1);
                Vector2 aim = Vector2.Lerp(start.Position, end.Position, (float)depth / dates);
                var place = interior.Skip(lo).Take(hi - lo).OrderBy(p =>
                    Vector2.Distance(p.Position, aim) + .3f * Vector2.Distance(p.Position, previous) + random.NextDouble() * 8).First();
                main.Add(place); previous = place.Position;
            }
            main.Add(end);
            var remaining = atlas.places.Except(main).ToList();
            for (int depth = 0; depth <= dates; depth++)
            {
                var places = new List<MapPlace> { main[depth] };
                if (depth == 1 || depth == dates / 2 || depth == dates - 2)
                {
                    float t = Progress(main[depth], start, end);
                    float low = (Progress(main[depth - 1], start, end) + t) / 2;
                    float high = (Progress(main[depth + 1], start, end) + t) / 2;
                    var alternative = remaining.Where(p => Progress(p, start, end) >= low && Progress(p, start, end) <= high &&
                        Vector2.Distance(p.Position, main[depth].Position) > 22 && Vector2.Distance(p.Position, main[depth].Position) < 175)
                        .OrderBy(p => Vector2.Distance(p.Position, main[depth].Position) + (p.abbr == main[depth].abbr ? 35 : 0)).FirstOrDefault();
                    if (alternative != null) { places.Add(alternative); remaining.Remove(alternative); }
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
                previous = places[0].Position;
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
