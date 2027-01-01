using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class RouteMap : VisualElement
    {
        private readonly MapCountry country;
        private readonly Tour run;
        private readonly TourRules rules;
        private readonly List<TourRoute> previews;
        private int selected = -1;
        private readonly Dictionary<VisualElement, Vector2> anchors = new Dictionary<VisualElement, Vector2>();
        private readonly Dictionary<VisualElement, string> anchorRegions = new Dictionary<VisualElement, string>();
        private readonly Dictionary<VisualElement, Stop> markers = new Dictionary<VisualElement, Stop>();
        private Dictionary<int, Vector2> stopPositions = new Dictionary<int, Vector2>();
        private Rect countryBounds;
        public static readonly Color[] Ink = { new Color(.7f, .22f, .16f), new Color(.12f, .35f, .5f), new Color(.24f, .43f, .23f) };
        public RouteMap(Tour run, TourRules rules) : this(run.country)
        {
            this.run = run; this.rules = rules;
            generateVisualContent += Draw;
        }
        public RouteMap(string country, List<TourRoute> routes) : this(country)
        {
            previews = routes;
            generateVisualContent += Draw;
            for (int i = 0; i < routes.Count; i++)
            {
                var finish = routes[i].nodes.Last();
                var badge = new Label((i + 1).ToString("00")) { pickingMode = PickingMode.Ignore };
                badge.AddToClassList("route-finish");
                badge.style.backgroundColor = Ink[i];
                AddAnchor(badge, new Vector2(finish.x, finish.y));
            }
        }

        public void Highlight(int index)
        {
            selected = index;
            MarkDirtyRepaint();
        }
        private RouteMap(string id)
        {
            country = MapAtlas.Load().Country(id); AddToClassList("placemat-board");
            style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("LastExit/Art/placemat-paper"));
            var points = country.regions.Where(r => id != "US" || (r.abbr != "AK" && r.abbr != "HI"))
                .SelectMany(r => r.polygons).SelectMany(p => p.points).ToArray();
            countryBounds = Rect.MinMaxRect(points.Min(p => p.x), points.Min(p => p.y), points.Max(p => p.x), points.Max(p => p.y));
            foreach (var region in country.regions) AddLabel(region.abbr, RegionLabel(region), "paper-state", region.abbr);
            CreateIllustrations();
            RegisterCallback<GeometryChangedEvent>(_ => PlaceAnchors());
        }
        private void AddLabel(string text, Vector2 position, string className, string region)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("paper-print"); label.AddToClassList(className); AddAnchor(label, position, region);
        }
        public void AddAnchor(VisualElement element, Vector2 point, string region = null)
        { anchors[element] = point; anchorRegions[element] = region; Add(element); PlaceAnchors(); }
        public void AddStop(VisualElement element, Stop stop)
        { markers[element] = stop; Add(element); PlaceAnchors(); }
        private Vector2 Position(Vector2 point, string region = null)
        {
            float bottom = run != null ? 118 : 156;
            if (country.id == "US" && (region == "AK" || region == "HI"))
            {
                Rect source = region == "AK" ? new Rect(45, 292, 155, 117) : new Rect(190, 360, 78, 48);
                float s = Mathf.Clamp(contentRect.height / 720, .5f, 1.2f);
                Rect inset = region == "AK" ? new Rect(38, contentRect.height - bottom + 68 - 132 * s, 150 * s, 90 * s) : new Rect(201 * s, contentRect.height - bottom + 68 - 95 * s, 78 * s, 47 * s);
                return inset.position + new Vector2((point.x - source.x) / source.width * inset.width, (point.y - source.y) / source.height * inset.height);
            }
            var target = new Rect(68, 154, Mathf.Max(1, contentRect.width - 136), Mathf.Max(1, contentRect.height - 154 - bottom));
            return target.position + new Vector2((point.x - countryBounds.x) / countryBounds.width * target.width,
                (point.y - countryBounds.y) / countryBounds.height * target.height);
        }
        private void PlaceAnchors()
        {
            if (float.IsNaN(contentRect.width) || float.IsNaN(contentRect.height) || contentRect.width <= 0 || contentRect.height <= 0) return;
            if (run != null)
            {
                stopPositions = TourMapLayout.SpaceStops(run.nodes, n => Position(MapAtlas.Position(n, run.country, run.mapLayoutVersion)),
                    new Rect(34, 120, Mathf.Max(100, contentRect.width - 68), Mathf.Max(100, contentRect.height - 204)));
                foreach (var pair in markers)
                {
                    if (!stopPositions.TryGetValue(pair.Value.id, out var point)) continue;
                    pair.Key.style.left = point.x; pair.Key.style.top = point.y;
                }
            }
            foreach (var pair in anchors)
            {
                Vector2 p = LabelPosition(pair.Value, anchorRegions[pair.Key]);
                pair.Key.style.left = p.x;
                pair.Key.style.top = p.y;
            }
            if (vehiclePin != null && stopPositions.TryGetValue(run.pos, out var here))
                LocateVehicle(here);
            PlaceIllustrations();
            MarkDirtyRepaint();
        }
        private Vector2 LabelPosition(Vector2 point, string region)
        {
            var p = Position(point, region);
            float inset = 33;
            p.x = Mathf.Clamp(p.x, inset, Mathf.Max(inset, contentRect.width - inset));
            p.y = Mathf.Clamp(p.y, 96, Mathf.Max(96, contentRect.height - (run == null ? 113 : 25)));
            if (region == null || run == null) return p;
            // Nudge a covered abbreviation toward open space close to its state.
            Vector2 center = p + new Vector2(0, 7);
            for (int i = 0; i < 28; i++)
            {
                float angle = i * 2.4f;
                Vector2 test = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (Mathf.Sqrt(i) * 7.5f);
                if (test.x < inset || test.x > contentRect.width - inset || test.y < 111 || test.y > contentRect.height - 80) continue;
                if (!stopPositions.Values.Any(pin => (pin - test).sqrMagnitude < 37 * 37))
                    return test - new Vector2(0, 7);
            }
            return p;
        }
        private Vector2 RegionLabel(MapRegion region)
        {
            if (country.id == "US")
            {
                switch (region.abbr)
                {
                    case "NH": return new Vector2(858, 105);
                    case "MA": return new Vector2(895, 125);
                    case "RI": return new Vector2(930, 145);
                    case "CT": return new Vector2(900, 161);
                    case "NJ": return new Vector2(895, 186);
                    case "DE": return new Vector2(920, 211);
                    case "MD": return new Vector2(878, 234);
                    case "DC": return new Vector2(908, 256);
                }
            }
            else
            {
                if (region.abbr == "PE") return region.label + new Vector2(24, -14);
                if (region.abbr == "NS") return region.label + new Vector2(30, 18);
                if (region.abbr == "NB") return region.label + new Vector2(-10, -22);
            }
            return region.label;
        }
        private void Draw(MeshGenerationContext context)
        {
            if (float.IsNaN(contentRect.width) || float.IsNaN(contentRect.height) || contentRect.width <= 0 || contentRect.height <= 0) return;
            var p = context.painter2D; int index = 0;
            foreach (var region in country.regions)
            {
                p.fillColor = index++ % 2 == 0 ? new Color(.64f, .37f, .23f, .10f) : new Color(.45f, .23f, .14f, .045f);
                p.strokeColor = new Color(.37f, .22f, .14f, .76f); p.lineWidth = 1.1f;
                foreach (var polygon in region.polygons)
                {
                    if (polygon.points.Length < 3) continue;
                    p.BeginPath(); p.MoveTo(Position(polygon.points[0], region.abbr));
                    foreach (var point in polygon.points.Skip(1)) p.LineTo(Position(point, region.abbr));
                    p.ClosePath(); p.Fill(); p.Stroke();
                }
            }
            p.strokeColor = new Color(.45f, .26f, .17f, .45f); p.lineWidth = .65f;
            foreach (var region in country.regions)
            {
                var label = RegionLabel(region); if (label == region.label) continue;
                p.BeginPath(); p.MoveTo(Position(region.label, region.abbr)); p.LineTo(LabelPosition(label, region.abbr) + new Vector2(-9, 6)); p.Stroke();
            }
            DrawChecks(p);
            if (run != null)
            {
                DrawTour(p);
            }
            else if (previews != null)
            {
                for (int i = 0; i < previews.Count; i++)
                {
                    var route = previews[i];
                    var stops = route.nodes.GroupBy(n => n.depth).Select(g => g.First()).OrderBy(n => n.depth).ToArray();
                    var color = Ink[i]; color.a = selected < 0 || selected == i ? .85f : .17f;
                    if (selected == i)
                    {
                        foreach (var stop in route.nodes)
                        foreach (int id in stop.links)
                        {
                            var next = route.nodes[id];
                            if (stop == stops[stop.depth] && next == stops[next.depth]) continue;
                            Curve(p, Position(new Vector2(stop.x, stop.y)), Position(new Vector2(next.x, next.y)), color, 1.8f, id);
                        }
                    }
                    for (int k = 1; k < stops.Length; k++)
                        Scribble(p, Position(new Vector2(stops[k - 1].x, stops[k - 1].y)), Position(new Vector2(stops[k].x, stops[k].y)),
                            color, selected == i ? 3.8f : 2.2f, previews[i].seed % 1000 + k);
                    foreach (var stop in stops)
                    {
                        p.fillColor = color; p.BeginPath(); var center = Position(new Vector2(stop.x, stop.y));
                        for (int k = 0; k <= 12; k++)
                        {
                            float a = k * Mathf.PI * 2 / 12; var point = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (stop.type == "final" ? 5 : 2.5f);
                            if (k == 0) p.MoveTo(point); else p.LineTo(point);
                        }
                        p.ClosePath(); p.Fill();
                    }
                }
            }
        }
        // Per-cell centers on the transparent pin sheet, measured from the top left.
        public static Image Pin(string type)
        {
            int icon = type switch
            {
                "show" or "final" => 0, "shop" => 1, "event" => 2, "start" => 3,
                "wagon" => 5, "hybrid" => 6, "pickup" => 7, "rv" => 8, "bus" => 9, _ => 4
            };
            float x = 186 + icon % 4 * 357, y = 194 + icon / 4 * 350;
            var image = new Image {
                image = Resources.Load<Texture2D>("LastExit/Art/placemat-pins"),
                uv = new Rect((x - 174) / 1448, 1 - (y + 174) / 1086, 348f / 1448, 348f / 1086),
                pickingMode = PickingMode.Ignore
            };
            image.AddToClassList("pin-face");
            return image;
        }

        private VisualElement vehiclePin;
        private static readonly Color Biro = new Color(.10f, .15f, .39f, .80f);
        private static readonly Color Crayon = new Color(.81f, .06f, .055f, .93f);

        public void AddVehicle()
        {
            vehiclePin = new VisualElement { name = "vehicle-pin", pickingMode = PickingMode.Ignore };
            vehiclePin.AddToClassList("vehicle-pin");
            vehiclePin.generateVisualContent += context =>
            {
                var p = context.painter2D;
                p.strokeColor = Biro;
                for (int pass = 0; pass < 3; pass++)
                {
                    p.lineWidth = pass == 0 ? 1.7f : .85f;
                    p.BeginPath();
                    for (int i = 0; i <= 52; i++)
                    {
                        float a = i * .13f + pass * 2;
                        float r = 31 + pass * 1.6f + 1.4f * Mathf.Sin(a * 2 + pass) + .6f * Mathf.Cos(5 * a);
                        Vector2 point = new Vector2(38, 38) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        if (i == 0) p.MoveTo(point); else p.LineTo(point);
                    }
                    p.Stroke();
                }
            };
            vehiclePin.Add(Pin(run.vehicle));
            Add(vehiclePin);
            if (stopPositions.TryGetValue(run.pos, out var current)) LocateVehicle(current);
        }

        private void LocateVehicle(Vector2 position)
        {
            vehiclePin.style.left = position.x - 38;
            vehiclePin.style.top = position.y - 38;
        }

        public System.Collections.IEnumerator MovePin(Stop destination)
        {
            if (vehiclePin == null || !stopPositions.ContainsKey(destination.id)) yield break;
            this.Q(className: "map-toolbar").SetEnabled(false);
            float start = Time.unscaledTime;
            while (true)
            {
                float t = Mathf.SmoothStep(0, 1, (Time.unscaledTime - start) / .48f);
                LocateVehicle(Bend(stopPositions[run.pos], stopPositions[destination.id], t));
                if (t >= 1) break;
                yield return null;
            }
        }

        private void DrawTour(Painter2D p)
        {
            if (stopPositions.Count == 0) return;
            // Draw the whole network with the same pen. Only the saved drive gets red ink.
            foreach (var stop in run.nodes)
            foreach (int id in stop.links)
            {
                Vector2 a = stopPositions[stop.id], b = stopPositions[id];
                Curve(p, a, b, Biro, 2.2f, id);
                Vector2 direction = (b - a).normalized, normal = Vector2.Perpendicular(direction);
                Vector2 center = Bend(a, b, .53f);
                p.strokeColor = Biro; p.lineWidth = 1.6f; p.BeginPath();
                p.MoveTo(center - direction * 6 + normal * 3); p.LineTo(center);
                p.LineTo(center - direction * 5 - normal * 3.5f); p.Stroke();
            }
            for (int i = 1; i < run.path.Count; i++)
            {
                Vector2 a = stopPositions[run.path[i - 1]], b = stopPositions[run.path[i]];
                Curve(p, a, b, Crayon, 5f, i);
                // Broken fine strokes along the waxy edges of the crayon.
                Vector2 normal = Vector2.Perpendicular(b - a).normalized;
                p.strokeColor = new Color(.79f, .075f, .04f, .58f); p.lineWidth = .9f;
                p.BeginPath();
                for (int k = 1; k < 26; k++)
                {
                    float side = k % 2 == 0 ? -1 : 1;
                    Vector2 offset = normal * side * (2.3f + Mathf.Sin(k * 2.4f + i));
                    p.MoveTo(Bend(a, b, k / 28f) + offset);
                    p.LineTo(Bend(a, b, (k + 1.6f) / 28f) + offset + normal * .6f);
                }
                p.Stroke();
            }
        }

        private static Vector2 Bend(Vector2 a, Vector2 b, float t)
        {
            Vector2 d = b - a;
            return Vector2.Lerp(a, b, t) + Vector2.Perpendicular(d).normalized *
                (4 * t * (1 - t) * Mathf.Min(14, d.magnitude * .095f));
        }

        private static void Curve(Painter2D p, Vector2 a, Vector2 b, Color color, float width, int seed)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                var ink = color; ink.a *= pass == 0 ? .86f : .24f; p.strokeColor = ink; p.lineWidth = width * (pass == 0 ? .78f : 1.05f);
                p.BeginPath(); p.MoveTo(a);
                for (int k = 1; k <= 16; k++)
                {
                    float t = k / 16f; Vector2 q = Bend(a, b, t);
                    q += new Vector2(Mathf.Sin(k * .9f + seed), Mathf.Cos(k * .7f + seed)) * (pass == 0 ? .22f : .55f) * Mathf.Sin(t * Mathf.PI);
                    p.LineTo(q);
                }
                p.Stroke();
            }
        }
        private static void Scribble(Painter2D p, Vector2 a, Vector2 b, Color color, float width, int seed)
        {
            Vector2 normal = new Vector2(-(b - a).y, (b - a).x).normalized;
            for (int pass = 0; pass < 3; pass++)
            {
                var ink = color; ink.a *= pass == 0 ? .65f : .28f;
                p.strokeColor = ink; p.lineWidth = width * (pass == 0 ? .65f : 1);
                p.BeginPath(); p.MoveTo(a);
                for (int k = 1; k <= 12; k++)
                {
                    float t = k / 12f;
                    float wobble = Mathf.Sin(t * 19 + seed + pass * 3) * Mathf.Sin(t * Mathf.PI) * (1 + pass * .6f);
                    p.LineTo(Vector2.Lerp(a, b, t) + normal * wobble);
                }
                p.Stroke();
            }
        }
        private void DrawChecks(Painter2D p)
        {
            p.fillColor = new Color(.60f, .12f, .075f, .58f);
            p.BeginPath();
            for (int x = 28; x < contentRect.width - 31; x += 5)
            {
                int y = 83 + (x % 2) * 5;
                p.MoveTo(new Vector2(x, y)); p.LineTo(new Vector2(x + 5, y));
                p.LineTo(new Vector2(x + 5, y + 5)); p.LineTo(new Vector2(x, y + 5)); p.ClosePath();
            }
            p.Fill();
        }
    }

    public sealed class PlacematFrame : VisualElement
    {
        public bool IsUnrolling { get; private set; }
        private readonly VisualElement viewport, shadow;
        private readonly Image roll;
        private readonly RouteMap board;
        private float started = -1, progress;
        private readonly IVisualElementScheduledItem animation;
        public PlacematFrame(RouteMap board, bool unroll)
        {
            this.board = board; AddToClassList("map-frame");
            viewport = new VisualElement(); viewport.AddToClassList("paper-viewport"); Add(viewport); viewport.Add(board);
            IsUnrolling = unroll;
            progress = unroll ? 0 : 1;
            RegisterCallback<GeometryChangedEvent>(_ => LayoutPaper());
            if (!unroll) return;
            shadow = new VisualElement { pickingMode = PickingMode.Ignore };
            shadow.style.position = Position.Absolute;
            shadow.generateVisualContent += DrawShadow;
            Add(shadow);
            roll = new Image {
                image = Resources.Load<Texture2D>("LastExit/Art/placemat-roll"),
                pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.StretchToFill,
                // The cylinder occupies the center band of the transparent artwork.
                uv = Rect.MinMaxRect(0, .27f, 1, .75f)
            };
            roll.AddToClassList("paper-roll");
            Add(roll);
            animation = schedule.Execute(Tick).Every(16);
        }

        private void DrawShadow(MeshGenerationContext context)
        {
            var p = context.painter2D;
            var size = shadow.contentRect.size;
            for (int i = 0; i < 16; i++)
            {
                float inset = size.x * i / 48;
                p.strokeColor = new Color(.16f, .065f, .015f, (i + 1) * .0045f);
                p.lineWidth = size.x - 2 * inset;
                p.BeginPath(); p.MoveTo(new Vector2(size.x / 2, 0));
                p.LineTo(new Vector2(size.x / 2, size.y)); p.Stroke();
            }
        }

        private void LayoutPaper()
        {
            float w = contentRect.width, h = contentRect.height;
            if (w <= 0 || h <= 0) return;
            board.style.width = w; board.style.height = h;
            if (!IsUnrolling) { viewport.style.width = w; return; }

            // Remaining paper occupies a circular cross-section. Radius falls with
            // the square root of the wound length, then the final curl falls flat.
            float radius = .087f * h * Mathf.Sqrt(1 - progress);
            float turn = (w / (.087f * h)) * 2 * (1 - Mathf.Sqrt(1 - progress));
            float seam = radius + (w - radius) * progress;
            float diameter = 2 * radius * (1 + .025f * Mathf.Sin(turn));
            viewport.style.width = seam;
            roll.style.width = h;
            roll.style.height = diameter;
            roll.style.left = seam - h / 2;
            roll.style.top = (h - diameter) / 2;
            shadow.style.left = seam - diameter * .86f;
            shadow.style.width = diameter * 1.52f;
            shadow.style.top = h * .018f;
            shadow.style.height = h * .965f;
        }

        private void Tick()
        {
            if (!(contentRect.width > 0)) return;
            if (started < 0) started = Time.realtimeSinceStartup;
            float t = Mathf.Clamp01((Time.realtimeSinceStartup - started) / 1.55f);
            progress = Mathf.SmoothStep(0, 1, t);
            IsUnrolling = t < 1;
            LayoutPaper();
            if (IsUnrolling) return;
            animation.Pause();
            roll.RemoveFromHierarchy();
            shadow.RemoveFromHierarchy();
        }
    }
}
