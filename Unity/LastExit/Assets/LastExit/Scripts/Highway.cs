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

        public Highway(string ride, Stop from, Stop to, Trip trip)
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

            bool van = ride == "van", bus = ride == "bus";
            var art = Resources.Load<Texture2D>("LastExit/Art/" + (van ? "opening-van" : "tour-rides"));
            // Pixel coordinates on the separate van illustration and the two-row wagon / bus sheet.
            float top = bus ? 521 : 0;
            width = van ? 2172 : 1536;
            height = van ? 724 : bus ? 503 : 521;
            float atlasHeight = van ? 724 : 1024;
            radius = van ? 101 : 88;
            vehicle.style.position = Position.Absolute;
            vehicle.style.width = width; vehicle.style.height = height;
            vehicle.style.transformOrigin = new TransformOrigin(0, 0);
            Add(vehicle);
            var shadow = new VisualElement();
            shadow.AddToClassList("van-shadow");
            vehicle.Add(shadow);
            body.StretchToParentSize(); vehicle.Add(body);
            var paint = Picture(art, new Rect(0, 1 - (top + height) / atlasHeight, 1, height / atlasHeight));
            paint.StretchToParentSize(); body.Add(paint);

            Image Rim(float x, float y)
            {
                float half = van ? 69 : 57;
                var rim = Picture(art, new Rect((x - half) / width, 1 - (y + half) / atlasHeight,
                    2 * half / width, 2 * half / atlasHeight));
                rim.style.left = x - half; rim.style.top = y - top - half;
                rim.style.width = rim.style.height = 2 * half;
                // A dab of paint on each hub makes rotation visible on the nearly symmetric whitewalls.
                var mark = new VisualElement { pickingMode = PickingMode.Ignore };
                mark.style.position = Position.Absolute;
                mark.style.top = half * .15f; mark.style.left = half * .91f;
                mark.style.height = half * .46f; mark.style.width = half * .18f;
                mark.style.backgroundColor = new Color(.98f, .4f, .13f, .92f);
                rim.Add(mark);
                body.Add(rim);
                return rim;
            }
            front = van ? Rim(480, 623) : bus ? Rim(268, 931) : Rim(328, 428);
            rear = van ? Rim(1623, 623) : bus ? Rim(1140, 931) : Rim(1081, 428);
            front.name = "front-rim"; rear.name = "rear-rim";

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
