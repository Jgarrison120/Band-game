using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed class RouteMap : VisualElement
    {
        private readonly MapCountry country;
        private readonly Tour run;
        private readonly TourRules rules;
        private readonly List<TourRoute> previews;
        private readonly int selected;
        private readonly Dictionary<VisualElement, Vector2> anchors = new Dictionary<VisualElement, Vector2>();
        public static readonly Color[] Ink = { new Color(.7f, .22f, .16f), new Color(.12f, .35f, .5f), new Color(.24f, .43f, .23f) };
        public RouteMap(Tour run, TourRules rules) : this(run.country)
        { this.run = run; this.rules = rules; generateVisualContent += Draw; }
        public RouteMap(string country, List<TourRoute> routes, int selected) : this(country)
        { previews = routes; this.selected = selected; generateVisualContent += Draw; }
        private RouteMap(string id)
        {
            country = MapAtlas.Load().Country(id); AddToClassList("placemat-board");
            style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("LastExit/Art/diner-placemat"));
            foreach (var region in country.regions) AddLabel(region.abbr, RegionLabel(region), "paper-state");
            AddLabel("LAST EXIT", new Vector2(110, 60), "paper-brand");
            AddLabel("TOURING CO.\nROADHOUSE MAP", new Vector2(112, 91), "paper-subtitle");
            AddLabel(id == "US" ? "UNITED STATES" : "CANADA", new Vector2(112, 140), "paper-country");
            AddLabel("♪ SHOW   $ SHOP\n? MYSTERY   ★ FINALE", new Vector2(113, 184), "paper-legend");
            AddLabel("PICK A ROAD.\nMAKE SOME NOISE.", new Vector2(112, 244), "paper-subtitle");
            RegisterCallback<GeometryChangedEvent>(_ => PlaceAnchors());
        }
        private void AddLabel(string text, Vector2 position, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("paper-print"); label.AddToClassList(className); AddAnchor(label, position);
        }
        public void AddAnchor(VisualElement element, Vector2 point)
        { anchors[element] = point; Add(element); PlaceAnchors(); }
        private Vector2 Position(Vector2 point)
        {
            float scale = Mathf.Min(contentRect.width / 1000, contentRect.height / 440);
            return point * scale + new Vector2((contentRect.width - 1000 * scale) / 2, (contentRect.height - 440 * scale) / 2);
        }
        private void PlaceAnchors()
        {
            if (float.IsNaN(contentRect.width) || float.IsNaN(contentRect.height) || contentRect.width <= 0 || contentRect.height <= 0) return;
            foreach (var pair in anchors)
            { Vector2 p = Position(pair.Value); pair.Key.style.left = p.x; pair.Key.style.top = p.y; }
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
                    p.BeginPath(); p.MoveTo(Position(polygon.points[0]));
                    foreach (var point in polygon.points.Skip(1)) p.LineTo(Position(point));
                    p.ClosePath(); p.Fill(); p.Stroke();
                }
            }
            p.strokeColor = new Color(.45f, .26f, .17f, .45f); p.lineWidth = .65f;
            foreach (var region in country.regions)
            {
                var label = RegionLabel(region); if (label == region.label) continue;
                p.BeginPath(); p.MoveTo(Position(region.label)); p.LineTo(Position(label + new Vector2(-9, 6))); p.Stroke();
            }
            DrawLandmarks(p);
            if (run != null)
            {
                int colorIndex = run.nodes.Last().abbr == "NY" || run.nodes.Last().abbr == "ON" ? 1 :
                    run.nodes.Last().abbr == "FL" || run.nodes.Last().abbr == "QC" ? 2 : 0;
                foreach (var source in run.nodes)
                    foreach (int id in source.links)
                    {
                        bool traveled = run.path.Contains(source.id) && run.path.Contains(id);
                        bool next = source.id == run.pos && rules.CanTravel(run, id);
                        Color color = Ink[colorIndex]; color.a = traveled ? .98f : next ? .9f : .46f;
                        Scribble(p, Position(MapAtlas.Position(source, run.country, run.mapLayoutVersion)),
                            Position(MapAtlas.Position(run.nodes[id], run.country, run.mapLayoutVersion)), color,
                            traveled || next ? 3.5f : 1.7f, source.id * 61 + id);
                    }
            }
            else if (previews != null)
            {
                for (int i = 0; i < previews.Count; i++)
                {
                    var stops = previews[i].nodes.GroupBy(n => n.depth).Select(g => g.First()).OrderBy(n => n.depth).ToArray();
                    var color = Ink[i]; color.a = selected < 0 || selected == i ? .85f : .17f;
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
            float scale = Mathf.Min(contentRect.width / 1000, contentRect.height / 440);
            foreach (string entry in doodles)
            {
                var parts = entry.Split(':'); var region = country.regions.First(r => r.abbr == parts[0]);
                Vector2 center = Position(region.label + new Vector2(-13, -17));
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
