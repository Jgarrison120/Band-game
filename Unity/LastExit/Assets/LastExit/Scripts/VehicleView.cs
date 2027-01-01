using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed class VehicleView : VisualElement
    {
        public readonly Image Front, Rear;
        public readonly float Width, Height, Radius;

        // Atlas coordinates are measured from the top, including the wheel centers.
        public VehicleView(string ride, List<string> mods)
        {
            var (asset, w, h, top, bottom, frontX, rearX, hub, radius) = ride switch
            {
                "wagon" => ("tour-rides", 1536, 1024, 0, 521, 328, 1081, 428, 88),
                "bus" => ("tour-rides", 1536, 1024, 521, 1024, 268, 1140, 931, 88),
                "hybrid" => ("fleet", 1254, 1254, 0, 410, 268, 996, 314, 90),
                "pickup" => ("fleet", 1254, 1254, 410, 823, 199, 990, 733, 88),
                "rv" => ("fleet", 1254, 1254, 824, 1254, 244, 927, 1186, 66),
                _ => ("opening-van", 2172, 724, 0, 724, 480, 1623, 623, 101)
            };
            Width = w; Height = bottom - top; Radius = radius;
            var art = Resources.Load<Texture2D>("LastExit/Art/" + asset);
            pickingMode = PickingMode.Ignore;
            bool Has(string id) => mods != null && mods.Contains(id);
            var chassis = new VisualElement { pickingMode = PickingMode.Ignore };
            chassis.style.position = Position.Absolute;
            chassis.style.width = Width; chassis.style.height = Height;
            chassis.style.transformOrigin = new TransformOrigin(0, 0);
            Add(chassis);
            RegisterCallback<GeometryChangedEvent>(_ =>
            {
                float scale = Mathf.Min(contentRect.width / Width, contentRect.height / Height);
                chassis.style.scale = new Scale(new Vector3(scale, scale, 1));
                chassis.style.left = (contentRect.width - Width * scale) / 2;
                chassis.style.top = (contentRect.height - Height * scale) / 2;
            });
            Image Cut(float x, float y, float width, float height)
            {
                var image = new Image { image = art, scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore,
                    uv = new Rect(x / w, 1 - (y + height) / h, width / w, height / h) };
                image.style.position = Position.Absolute; image.style.left = x; image.style.top = y - top;
                image.style.width = width; image.style.height = height;
                chassis.Add(image);
                return image;
            }
            Cut(0, top, w, Height);
            var ink = new Color(.09f, .065f, .05f);
            var orange = new Color(1, .33f, .06f);
            var mint = new Color(.28f, .95f, .82f);
            VisualElement Part(VisualElement parent, float x, float y, float width, float height, Color color, float angle = 0)
            {
                var part = new VisualElement { pickingMode = PickingMode.Ignore };
                part.style.position = Position.Absolute;
                part.style.left = x; part.style.top = y;
                part.style.width = width; part.style.height = height;
                part.style.backgroundColor = color;
                part.style.rotate = new Rotate(Angle.Degrees(angle));
                parent.Add(part);
                return part;
            }
            Image Wheel(int x, string name)
            {
                float k = radius * .62f;
                var rim = Cut(x - k, hub - k, 2 * k, 2 * k);
                rim.name = name;
                if (Has("wheels"))
                {
                    rim.tintColor = orange;
                    for (int i = 0; i < 3; i++) Part(rim, k * .90f, .08f * k, .2f * k, k * 1.84f, mint, i * 60);
                }
                else Part(rim, .91f * k, .15f * k, .18f * k, .46f * k, orange);
                return rim;
            }
            Front = Wheel(frontX, "front-rim"); Rear = Wheel(rearX, "rear-rim");
            if (Has("rack"))
            {
                for (int i = 0; i < 4; i++) Part(chassis, w * (.44f + .085f * i), -Height * .105f, 13, Height * .18f, ink);
                Part(chassis, w * .40f, -Height * .11f, w * .33f, 20, ink);
                Part(chassis, w * .40f, -Height * .1f, w * .33f, 7, orange);
                Part(chassis, w * .40f, -5, w * .33f, 15, ink);
            }
            if (Has("spoiler"))
            {
                Part(chassis, w * .907f, Height * .16f, 23, Height * .33f, ink, 23);
                Part(chassis, w * .86f, Height * .16f, w * .133f, 32, ink, -12);
                Part(chassis, w * .86f, Height * .16f, w * .133f, 15, orange, -12);
            }
            if (Has("stereo"))
            {
                var box = Part(chassis, w * .56f, Height * .18f, w * .16f, w * .073f, ink);
                for (int i = 0; i < 2; i++)
                {
                    var ring = Part(box, w * (.008f + i * .079f), .006f * w, .06f * w, .06f * w, mint);
                    ring.style.borderTopLeftRadius = ring.style.borderTopRightRadius =
                        ring.style.borderBottomLeftRadius = ring.style.borderBottomRightRadius = w * .03f;
                    Part(ring, .016f * w, .016f * w, .028f * w, .028f * w, ink, 45);
                }
            }
            int slot = 0;
            foreach (var id in new[] { "beat", "line", "door", "tip" })
            {
                if (!Has(id)) continue;
                string glyph = id == "beat" ? "♪" : id == "line" ? "∞" : id == "door" ? "★" : "$";
                var sticker = Part(chassis, w * (.39f + slot * .071f), Height * .56f, w * .06f, w * .045f,
                    slot % 2 == 0 ? orange : mint, slot % 2 == 0 ? -8 : 6);
                var stamp = new Label(glyph) { pickingMode = PickingMode.Ignore };
                stamp.style.color = ink; stamp.style.fontSize = w * .036f;
                stamp.style.unityTextAlign = TextAnchor.MiddleCenter;
                stamp.StretchToParentSize(); sticker.Add(stamp); slot++;
            }
        }
    }
}
