using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class RouteMap
    {
        public const string DetailKey = "LastExit.MapArt";
        public static int SavedDetail => Mathf.Clamp(PlayerPrefs.GetInt(DetailKey, 2), 0, 2);
        private int detail = SavedDetail;
        private readonly List<Image> prints = new List<Image>();
        // Percentage anchors on each country. The sepia plate stays put at every density.
        private static readonly (int icon, int x, int y, int size)[] US = {
            (0, 24, 28, 120), (5, 43, 26, 85), (1, 90, 36, 74), (3, 65, 35, 82),
            (4, 7, 53, 92), (2, 21, 70, 91), (6, 45, 43, 72), (7, 42, 76, 70),
            (8, 91, 76, 99), (9, 57, 88, 108), (10, 94, 91, 83), (11, 93, 58, 95)
        };
        private static readonly (int icon, int x, int y, int size)[] CA = {
            (0, 14, 52, 114), (12, 23, 41, 95), (13, 63, 84, 94), (15, 77, 64, 98),
            (14, 92, 63, 80), (6, 35, 69, 88), (0, 12, 74, 85), (8, 73, 29, 88),
            (9, 91, 85, 108), (10, 88, 26, 105), (11, 57, 52, 101)
        };
        private static readonly (int icon, int x, int y, int size)[] Doodles = {
            (0, 6, 6, 106), (2, 29, 95, 110), (3, 80, 95, 105), (8, 86, 5, 73),
            (1, 27, 4, 94), (4, 9, 83, 109), (5, 68, 95, 93), (6, 60, 4, 78),
            (12, 97, 3, 75), (7, 39, 91, 83), (10, 49, 4, 77), (13, 2, 45, 64),
            (14, 17, 8, 66), (9, 92, 39, 90), (11, 74, 2, 79), (15, 17, 84, 78)
        };

        private (int icon, int x, int y, int size)[] Landmarks => country.id == "US" ? US : CA;

        private void CreateIllustrations()
        {
            void Stamp(Texture2D sheet, int icon, string kind)
            {
                var stamp = new Image {
                    image = sheet, pickingMode = PickingMode.Ignore,
                    uv = new Rect(icon % 4 * .25f + .003f, .75f - icon / 4 * .25f + .003f, .244f, .244f)
                };
                stamp.AddToClassList(kind);
                if (kind == "map-print")
                {
                    // The pen layer is overprinted to keep it darker than the aged plate.
                    var ink = new Image { image = sheet, uv = stamp.uv, pickingMode = PickingMode.Ignore };
                    ink.StretchToParentSize();
                    ink.style.opacity = .75f;
                    stamp.Add(ink);
                }
                Insert(prints.Count, stamp);
                prints.Add(stamp);
            }
            var sepia = Resources.Load<Texture2D>("LastExit/Art/placemat-engravings");
            foreach (var item in Landmarks) Stamp(sepia, item.icon, "map-engraving");
            var pen = Resources.Load<Texture2D>("LastExit/Art/placemat-ballpoint");
            // Preserve the thin hatching when the sheet is reduced to a small drawing.
            sepia.mipMapBias = -.65f;
            pen.mipMapBias = -.65f;
            foreach (var item in Doodles) Stamp(pen, item.icon, "map-print");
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
            var area = new Rect(25, 97, contentRect.width - 50, contentRect.height - (run == null ? 210 : 146));
            float scale = Mathf.Min(area.width / 1196, area.height / 557);

            var used = new List<Rect>();
            if (run != null)
                used.Add(new Rect(contentRect.center.x - 260, contentRect.height * .937f - 29, 520, 32));
            if (country.id == "US")
            {
                float insetScale = Mathf.Clamp(contentRect.height / 720, .5f, 1.2f);
                used.Add(new Rect(35, area.yMax - 78 * insetScale, 245 * insetScale, 78 * insetScale));
            }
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
                int sketch = i - Landmarks.Length;
                if (sketch >= (detail == 0 ? 4 : detail == 1 ? 9 : Doodles.Length)) continue;
                var entry = sketch < 0 ? Landmarks[i] : Doodles[sketch];
                Vector2 anchor = area.position + Vector2.Scale(area.size, new Vector2(entry.x, entry.y)) * .01f;
                // Search outwards from each preferred region. Leave a drawing out if it won't fit.
                for (int step = 0; step < 100; step++)
                {
                    float size = entry.size * scale * (step < 29 ? 1 : step < 65 ? .80f : .64f);
                    float angle = step * 2.4f;
                    Vector2 center = anchor + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (Mathf.Sqrt(step % 30) * 18 * scale);
                    center.x = Mathf.Clamp(center.x, area.xMin + size / 2, area.xMax - size / 2);
                    center.y = Mathf.Clamp(center.y, area.yMin + size / 2, area.yMax - size / 2);
                    if (!Clear(center, size * .48f)) continue;
                    used.Add(new Rect(center.x - size / 2, center.y - size / 2, size, size));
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
