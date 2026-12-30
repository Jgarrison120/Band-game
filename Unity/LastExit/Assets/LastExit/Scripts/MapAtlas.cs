using System;
using System.Linq;
using UnityEngine;

namespace LastExit
{
    [Serializable] public sealed class MapPolygon { public Vector2[] points; }
    [Serializable] public sealed class MapRegion { public string abbr, name; public Vector2 label; public MapPolygon[] polygons; }
    [Serializable] public sealed class MapPlace
    {
        public string city, region, abbr;
        public float x, y, latitude, longitude;
        public Vector2 Position => new Vector2(x, y);
    }
    [Serializable] public sealed class MapCountry { public string id; public MapRegion[] regions; public MapPlace[] places; }
    [Serializable] public sealed class MapAtlas
    {
        public MapCountry[] countries;
        private static MapAtlas cached;
        public static MapAtlas Load() => cached ?? (cached = JsonUtility.FromJson<MapAtlas>(Resources.Load<TextAsset>("LastExit/MapAtlas").text));
        public MapCountry Country(string id) => countries.First(c => c.id == id);
        public static Vector2 Position(Stop stop, string country, int layoutVersion)
        {
            if (layoutVersion >= 1) return new Vector2(stop.x, stop.y);
            var data = Load().Country(country);
            var place = data.places.FirstOrDefault(p => p.abbr == stop.abbr && string.Equals(p.city, stop.city, StringComparison.OrdinalIgnoreCase));
            if (place != null) return place.Position;
            var region = data.regions.FirstOrDefault(r => r.abbr == stop.abbr);
            return region == null ? new Vector2(stop.x, stop.y) : region.label;
        }
    }
    [Serializable] public sealed class TourRoute
    {
        public string country, name, id, finish;
        public int stops, seed;
        public System.Collections.Generic.List<Stop> nodes;
    }
}
