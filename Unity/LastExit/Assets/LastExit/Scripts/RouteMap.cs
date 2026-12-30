using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed class RouteMap : VisualElement
    {
        private readonly Tour run;
        private readonly TourRules rules;
        private readonly Vector2[] outline;
        public RouteMap(Tour run, TourRules rules)
        {
            this.run = run; this.rules = rules;
            outline = rules.Data.Country(run.country).outline.Split(' ')
                .Where(s => s.Contains(",")).Select(s =>
                {
                    var xy = s.Split(',');
                    return new Vector2(float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture));
                }).ToArray();
            generateVisualContent += Draw;
        }
        private void Draw(MeshGenerationContext context)
        {
            if (contentRect.width <= 0 || contentRect.height <= 0) return;
            var p = context.painter2D;
            Vector2 Position(float x, float y) => new Vector2(x / 950 * contentRect.width, y / 395 * contentRect.height);
            if (outline.Length > 2)
            {
                p.BeginPath(); p.MoveTo(Position(outline[0].x, outline[0].y));
                foreach (var point in outline.Skip(1)) p.LineTo(Position(point.x, point.y));
                p.ClosePath(); p.fillColor = new Color(.16f, .19f, .19f); p.Fill();
                p.strokeColor = new Color(.38f, .41f, .35f); p.lineWidth = 1; p.Stroke();
            }
            foreach (var source in run.nodes)
                foreach (int id in source.links)
                {
                    var destination = run.nodes[id];
                    bool traveled = run.path.Contains(source.id) && run.path.Contains(id);
                    bool available = source.id == run.pos && rules.CanTravel(run, id);
                    p.strokeColor = traveled ? new Color(.86f, .62f, .24f) : available ? new Color(.91f, .84f, .66f) : new Color(.3f, .32f, .3f);
                    p.lineWidth = traveled || available ? 3 : 1;
                    p.BeginPath(); p.MoveTo(Position(source.x, source.y)); p.LineTo(Position(destination.x, destination.y)); p.Stroke();
                }
        }
    }
}
