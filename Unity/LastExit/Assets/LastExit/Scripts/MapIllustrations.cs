using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class RouteMap
    {
        public const string DetailKey = "LastExit.MapArt";
        public static int SavedDetail => Mathf.Clamp(PlayerPrefs.GetInt(DetailKey, 1), 0, 2);
        private int detail = SavedDetail;
        private readonly List<Image> prints = new List<Image>();
        // Preferred centers in the usable area of each placemat. Add smaller vignettes last.
        private static readonly (int icon, int x, int y, int size)[] US = {
            (0, 13, 14, 101), (4, 66, 90, 111), (2, 79, 47, 94), (5, 16, 45, 91),
            (1, 63, 17, 95), (10, 91, 63, 101), (9, 44, 77, 84), (12, 28, 26, 89),
            (3, 30, 68, 72), (14, 92, 17, 75), (13, 48, 39, 77), (6, 21, 63, 79),
            (7, 40, 11, 72), (8, 73, 69, 71), (11, 8, 30, 75), (15, 53, 88, 89)
        };
        private static readonly (int icon, int x, int y, int size)[] CA = {
            (0, 10, 52, 103), (4, 91, 65, 114), (1, 52, 63, 100), (7, 27, 22, 96),
            (10, 70, 20, 107), (12, 18, 64, 94), (11, 75, 59, 86), (5, 47, 20, 94),
            (14, 95, 45, 81), (13, 34, 68, 85), (2, 42, 43, 82), (3, 18, 35, 74),
            (15, 27, 90, 92), (8, 60, 38, 78), (6, 8, 24, 67), (9, 84, 35, 77)
        };

        // Bounds in the 1254px source sheet. The cutouts overhang the grid by varying amounts.
        private static Rect PrintUv(int icon)
        {
            var (left, top, right, bottom) = icon switch
            {
                0 => (12, 0, 314, 313), 1 => (318, 35, 620, 306),
                2 => (629, 12, 960, 312), 3 => (968, 0, 1208, 313),
                4 => (0, 321, 319, 617), 5 => (343, 318, 623, 617),
                6 => (627, 326, 939, 612), 7 => (946, 318, 1254, 618),
                8 => (0, 627, 319, 939), 9 => (325, 624, 604, 939),
                10 => (617, 626, 937, 937), 11 => (958, 622, 1240, 939),
                12 => (0, 942, 312, 1254), 13 => (320, 956, 621, 1254),
                14 => (628, 942, 939, 1254), _ => (945, 947, 1254, 1254)
            };
            return Rect.MinMaxRect(left / 1254f, 1 - bottom / 1254f, right / 1254f, 1 - top / 1254f);
        }

        private readonly List<Rect> printBounds = new List<Rect>();

        private void CreateIllustrations()
        {
            var atlas = Resources.Load<Texture2D>("LastExit/Art/map-legends");
            foreach (var entry in country.id == "US" ? US : CA)
            {
                var stamp = new Image { image = atlas, pickingMode = PickingMode.Ignore, uv = PrintUv(entry.icon) };
                stamp.AddToClassList("map-print");
                Insert(0, stamp);
                prints.Add(stamp);
            }
        }

        public void SetDetail(int level)
        {
            detail = Mathf.Clamp(level, 0, 2);
            PlaceIllustrations();
            MarkDirtyRepaint();
        }

        private void PlaceIllustrations()
        {
            if (!(contentRect.width > 100 && contentRect.height > 260)) return;
            var area = new Rect(42, 103, contentRect.width - 84, contentRect.height - (run == null ? 218 : 163));
            float scale = Mathf.Min(area.width / 1196, area.height / 557);
            var art = country.id == "US" ? US : CA;
            printBounds.Clear();
            var used = new List<Rect>();
            foreach (var pair in anchors)
            {
                var center = LabelPosition(pair.Value, anchorRegions[pair.Key]);
                used.Add(new Rect(center.x - 13, center.y - 2, 26, 17));
            }
            var lines = new List<(Vector2 a, Vector2 b)>();
            void AvoidLinks(List<Stop> stops, bool preview)
            {
                Vector2 At(Stop s) => preview ? Position(new Vector2(s.x, s.y)) : stopPositions[s.id];
                foreach (var stop in stops)
                {
                    var center = At(stop);
                    float r = preview ? 13 : 31;
                    used.Add(new Rect(center.x - r, center.y - r, r * 2, r * 2));
                    foreach (int link in stop.links) lines.Add((center, At(stops[link])));
                }
            }
            if (run != null) AvoidLinks(run.nodes, false);
            if (previews != null) foreach (var route in previews) AvoidLinks(route.nodes, true);
            bool Clear(Vector2 center, float radius)
            {
                var box = new Rect(center.x - radius, center.y - radius, 2 * radius, 2 * radius);
                foreach (var rect in used) if (rect.Overlaps(box)) return false;
                foreach (var line in lines)
                {
                    Vector2 d = line.b - line.a;
                    float t = Mathf.Clamp01(Vector2.Dot(center - line.a, d) / Mathf.Max(1, d.sqrMagnitude));
                    if (Vector2.Distance(line.a + d * t, center) < radius + 6) return false;
                }
                return true;
            }
            for (int i = 0; i < prints.Count; i++)
            {
                var style = prints[i].style;
                style.display = DisplayStyle.None;
                if (i >= (detail == 0 ? 4 : detail == 1 ? 9 : 16)) continue;
                var entry = art[i];
                Vector2 anchor = area.position + Vector2.Scale(area.size, new Vector2(entry.x, entry.y)) * .01f;
                // Search outwards from each preferred region. Leave a drawing out if it won't fit.
                for (int step = 0; step < 100; step++)
                {
                    float size = entry.size * scale * (step < 60 ? 1 : .75f);
                    float angle = step * 2.4f;
                    Vector2 center = anchor + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (Mathf.Sqrt(step) * 18 * scale);
                    center.x = Mathf.Clamp(center.x, area.xMin + size / 2, area.xMax - size / 2);
                    center.y = Mathf.Clamp(center.y, area.yMin + size / 2, area.yMax - size / 2);
                    if (!Clear(center, size * .48f)) continue;
                    var bounds = new Rect(center.x - size / 2, center.y - size / 2, size, size);
                    printBounds.Add(bounds);
                    used.Add(bounds);
                    style.left = center.x - size / 2;
                    style.top = center.y - size / 2;
                    style.width = style.height = size;
                    style.display = DisplayStyle.Flex;
                    break;
                }
            }
        }
    }
}
