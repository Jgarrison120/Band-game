using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed class Highway : VisualElement
    {
        private readonly Image sky, front, rear;
        private readonly VisualElement vehicle = new VisualElement { name = "ride" };
        private readonly VisualElement body = new VisualElement { name = "suspension" };
        private readonly Image[] shoulder, road;
        private readonly float width, height, radius;

        public Highway(string ride, Stop from, Stop to, Trip trip, System.Collections.Generic.List<string> mods = null)
        {
            AddToClassList("hero");
            var desert = Resources.Load<Texture2D>("LastExit/Art/opening-desert");
            sky = Picture(desert, new Rect(0, 0, 1, 1));
            sky.StretchToParentSize(); Add(sky);
            // Separate bands from the same panorama. Repeat the near scenery past both screen edges.
            Image[] Layer(string id, int top, int bottom, float x, float span)
            {
                var tiles = new Image[2];
                for (int i = 0; i < tiles.Length; i++)
                {
                    var tile = Picture(desert, new Rect(x, 1 - bottom / 941f, span, (bottom - top) / 941f));
                    tile.name = id + i;
                    tile.style.top = Length.Percent(100 * top / 941f);
                    tile.style.bottom = Length.Percent(100 * (941 - bottom) / 941f);
                    tile.style.width = Length.Percent(100);
                    tiles[i] = tile;
                    Add(tile);
                }
                return tiles;
            }
            shoulder = Layer("shoulder", 743, 805, .03f, .94f);
            road = Layer("asphalt", 803, 941, 0, 1);

            var view = new VehicleView(ride, mods);
            width = view.Width; height = view.Height; radius = view.Radius;
            front = view.Front; rear = view.Rear;
            vehicle.style.position = Position.Absolute;
            vehicle.style.width = width; vehicle.style.height = height;
            vehicle.style.transformOrigin = new TransformOrigin(0, 0);
            Add(vehicle);
            var shadow = new VisualElement();
            shadow.AddToClassList("van-shadow");
            vehicle.Add(shadow);
            body.StretchToParentSize(); vehicle.Add(body);
            view.StretchToParentSize(); body.Add(view);

            var sign = new VisualElement();
            sign.AddToClassList("drive-sign");
            void Line(string copy, string styleName)
            {
                var label = new Label(copy);
                label.AddToClassList(styleName);
                sign.Add(label);
            }
            Line("ON THE ROAD   /   FROM " + from.city.ToUpperInvariant(), "drive-origin");
            Line(to.city.ToUpperInvariant() + ", " + to.abbr, "drive-city");
            Line($"{trip.miles} miles    /    {trip.hours:F1} hours    /    ${trip.cost} fuel", "drive-trip");
            Add(sign);
            RegisterCallback<GeometryChangedEvent>(_ => Frame(0));
        }

        private static Image Picture(Texture2D art, Rect source)
        {
            var image = new Image { image = art, scaleMode = ScaleMode.StretchToFill, uv = source, pickingMode = PickingMode.Ignore };
            image.style.position = Position.Absolute;
            return image;
        }

        public void Frame(float progress)
        {
            float w = contentRect.width, h = contentRect.height;
            if (w <= 0 || h <= 0) return;
            float scale = Mathf.Min(.62f * w / width, .44f * h / height);
            float distance = 2.1f * w * progress;
            sky.uv = new Rect(.08f * (1 - progress), 0, .92f, 1);
            void Scroll(Image[] tiles, float offset)
            {
                float start = Mathf.Repeat(offset, w);
                tiles[0].style.translate = new Translate(start - w, 0);
                tiles[1].style.translate = new Translate(start, 0);
            }
            Scroll(shoulder, distance * .36f);
            Scroll(road, distance);
            float drift = .075f * w * progress;
            vehicle.style.scale = new Scale(new Vector3(scale, scale, 1));
            vehicle.style.translate = new Translate(.525f * w - width * scale / 2 - drift, .93f * h - height * scale);
            float bounce = progress * 11 * Mathf.PI;
            body.style.translate = new Translate(0, height * (.011f * Mathf.Sin(bounce) + .004f * Mathf.Sin(bounce * 2.3f)));
            body.style.rotate = new Rotate(Angle.Degrees(.33f * Mathf.Sin(bounce - 1)));
            // The tread travels the same distance as the road relative to the moving chassis.
            var turn = new Rotate(Angle.Degrees(-(distance + drift) / (radius * scale) * Mathf.Rad2Deg));
            front.style.rotate = turn;
            rear.style.rotate = turn;
        }
    }
}
