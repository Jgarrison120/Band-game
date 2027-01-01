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
            style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("LastExit/Art/diner-placemat-fullscreen"));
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
            float bottom = run != null ? 68 : 120;
            if (country.id == "US" && (region == "AK" || region == "HI"))
            {
                Rect source = region == "AK" ? new Rect(45, 292, 155, 117) : new Rect(190, 360, 78, 48);
                float s = Mathf.Clamp(contentRect.height / 720, .5f, 1.2f);
                Rect inset = region == "AK" ? new Rect(38, contentRect.height - bottom + 68 - 132 * s, 150 * s, 90 * s) : new Rect(201 * s, contentRect.height - bottom + 68 - 95 * s, 78 * s, 47 * s);
                return inset.position + new Vector2((point.x - source.x) / source.width * inset.width, (point.y - source.y) / source.height * inset.height);
            }
            var target = new Rect(46, 108, Mathf.Max(1, contentRect.width - 92), Mathf.Max(1, contentRect.height - 108 - bottom));
            return target.position + new Vector2((point.x - countryBounds.x) / countryBounds.width * target.width,
                (point.y - countryBounds.y) / countryBounds.height * target.height);
        }
        private void PlaceAnchors()
        {
            if (float.IsNaN(contentRect.width) || float.IsNaN(contentRect.height) || contentRect.width <= 0 || contentRect.height <= 0) return;
            foreach (var pair in anchors)
            { Vector2 p = LabelPosition(pair.Value, anchorRegions[pair.Key]); pair.Key.style.left = p.x; pair.Key.style.top = p.y; }
            if (run != null)
            {
                stopPositions = TourMapLayout.SpaceStops(run.nodes, n => Position(MapAtlas.Position(n, run.country, run.mapLayoutVersion)),
                    new Rect(35, 103, Mathf.Max(100, contentRect.width - 70), Mathf.Max(100, contentRect.height - 162)), run.pos,
                    new HashSet<int>(run.nodes[run.pos].links));
                foreach (var pair in markers)
                {
                    if (!stopPositions.TryGetValue(pair.Value.id, out var point)) continue;
                    pair.Key.style.left = point.x; pair.Key.style.top = point.y;
                }
            }
            PlaceIllustrations();
            MarkDirtyRepaint();
        }
        private Vector2 LabelPosition(Vector2 point, string region)
        {
            var p = Position(point, region);
            float inset = run == null ? 30 : 18;
            p.x = Mathf.Clamp(p.x, inset, Mathf.Max(inset, contentRect.width - inset));
            p.y = Mathf.Clamp(p.y, 96, Mathf.Max(96, contentRect.height - (run == null ? 113 : 25)));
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
                p.strokeColor = new Color(.45f, .26f, .17f, .65f); p.lineWidth = .8f;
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
            DrawLandmarks(p);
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
        private void DrawTour(Painter2D p)
        {
            if (stopPositions.Count == 0) return;
            Vector2 At(Stop stop) => stopPositions.TryGetValue(stop.id, out var point) ? point : Position(MapAtlas.Position(stop, run.country, run.mapLayoutVersion));
            int currentDepth = run.nodes[run.pos].depth;
            Color pencil = new Color(.29f, .27f, .24f, .72f), nextInk = new Color(.12f, .35f, .49f, .98f);
            // Draw the actual forks and reunions rather than a line through each date's midpoint.
            foreach (var stop in run.nodes.Where(n => n.depth > currentDepth))
            foreach (int id in stop.links)
            {
                Vector2 a = At(stop), b = At(run.nodes[id]);
                Curve(p, a, b, pencil, 2.2f, id);
                Vector2 direction = (b - a).normalized, normal = new Vector2(-direction.y, direction.x);
                Vector2 center = (a + b) / 2 + normal * Mathf.Min(9, (b - a).magnitude * .06f);
                p.strokeColor = pencil; p.lineWidth = 1.7f; p.BeginPath();
                p.MoveTo(center - direction * 5 + normal * 4); p.LineTo(center);
                p.LineTo(center - direction * 5 - normal * 4); p.Stroke();
            }
            for (int i = 1; i < run.path.Count; i++)
                Curve(p, At(run.nodes[run.path[i - 1]]), At(run.nodes[run.path[i]]), Ink[0], 3.8f, i);
            foreach (int id in run.nodes[run.pos].links) Curve(p, At(run.nodes[run.pos]), At(run.nodes[id]), nextInk, 3.8f, id);
        }
        private static void Curve(Painter2D p, Vector2 a, Vector2 b, Color color, float width, int seed)
        {
            Vector2 delta = b - a;
            Vector2 control = (a + b) / 2 + new Vector2(-delta.y, delta.x).normalized * Mathf.Min(18, delta.magnitude * .12f);
            for (int pass = 0; pass < 2; pass++)
            {
                var ink = color; ink.a *= pass == 0 ? .86f : .24f; p.strokeColor = ink; p.lineWidth = width * (pass == 0 ? .78f : 1.05f);
                p.BeginPath(); p.MoveTo(a);
                for (int k = 1; k <= 16; k++)
                {
                    float t = k / 16f; Vector2 q = Vector2.Lerp(Vector2.Lerp(a, control, t), Vector2.Lerp(control, b, t), t);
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
        private void DrawLandmarks(Painter2D painter)
        {
            string[] doodles = country.id == "US" ? new[] { "WA:needle", "CA:bridge", "AZ:cactus", "CO:mountain", "TX:alamo", "SD:rushmore", "MO:arch", "IL:tower", "TN:guitar", "NY:torch", "FL:rocket", "AK:mountain", "HI:palm" } :
                new[] { "BC:mountain", "AB:mountain", "ON:needle", "QC:castle", "NS:lighthouse", "NL:lighthouse", "YT:mountain" };
            float scale = Mathf.Min(contentRect.width / 900, contentRect.height / 440);
            foreach (string entry in doodles)
            {
                var parts = entry.Split(':'); var region = country.regions.First(r => r.abbr == parts[0]);
                Vector2 center = Position(region.label + new Vector2(-13, -17), region.abbr);
                if (printBounds.Any(rect => rect.Overlaps(new Rect(center.x - 22, center.y - 22, 44, 44)))) continue;
                MapDoodles.Draw(painter, center, parts[1], Mathf.Clamp(scale, .55f, 1.2f));
            }
        }
    }

    public sealed class PlacematFrame : VisualElement
    {
        public bool IsUnrolling { get; private set; }
        private readonly VisualElement viewport, roll;
        private readonly RouteMap board;
        private float started = -1, progress;
        private readonly IVisualElementScheduledItem animation;
        public PlacematFrame(RouteMap board, bool unroll)
        {
            this.board = board; AddToClassList("map-frame");
            viewport = new VisualElement(); viewport.AddToClassList("paper-viewport"); Add(viewport); viewport.Add(board);
            roll = new VisualElement { pickingMode = PickingMode.Ignore }; roll.AddToClassList("paper-roll"); Add(roll);
            for (int i = 0; i < 7; i++)
            {
                var strip = new VisualElement(); strip.style.flexGrow = 1;
                strip.style.backgroundColor = new Color(.42f + i * .07f, .32f + i * .07f, .2f + i * .07f); roll.Add(strip);
            }
            IsUnrolling = unroll; progress = unroll ? 0 : 1;
            RegisterCallback<GeometryChangedEvent>(_ => LayoutPaper());
            animation = schedule.Execute(Tick).Every(16); if (!unroll) animation.Pause();
        }
        private void LayoutPaper()
        {
            board.style.width = contentRect.width; board.style.height = contentRect.height;
            viewport.style.width = Mathf.Max(1, contentRect.width * progress);
            roll.style.left = Mathf.Max(0, contentRect.width * progress - 14);
            roll.style.display = IsUnrolling ? DisplayStyle.Flex : DisplayStyle.None;
        }
        private void Tick()
        {
            if (contentRect.width <= 0) return;
            if (started < 0) started = Time.realtimeSinceStartup;
            float t = Mathf.Clamp01((Time.realtimeSinceStartup - started) / 1.1f);
            progress = 1 - Mathf.Pow(1 - t, 3); IsUnrolling = t < 1;
            LayoutPaper(); if (!IsUnrolling) animation.Pause();
        }
    }
}
