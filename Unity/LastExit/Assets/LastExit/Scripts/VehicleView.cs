using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed class VehicleView : VisualElement
    {
        public readonly Image Front, Rear;
        public readonly float Width, Height, Radius;

        // Pixel rectangles on the parts sheet, measured from its top left.
        private static readonly Rect[] Parts = {
            new(19, 21, 284, 289), new(328, 21, 280, 290), new(635, 17, 289, 295),
            new(949, 20, 286, 291), new(10, 324, 302, 306), new(317, 327, 293, 303),
            new(613, 377, 322, 209), new(936, 330, 318, 284),
            new(20, 674, 292, 210), new(320, 727, 301, 124),
            new(630, 686, 301, 182), new(937, 680, 311, 190),
            new(56, 926, 226, 318), new(319, 916, 295, 323),
            new(625, 937, 302, 294), new(961, 923, 263, 326)
        };
        private static readonly Rect[] Loads = {
            new(65, 21, 969, 247), new(1150, 5, 960, 265), new(30, 290, 1035, 232),
            new(1199, 321, 860, 195), new(37, 539, 1000, 185), new(1117, 534, 1030, 190)
        };
        private static readonly string[] Decals = { "beat", "line", "door", "tip" };

        // Each mounting point is in local pixels on the stock body. Negative Y extends the roof.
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
            var (model, roof, wing, spoiler, speakers, stickers) = ride switch
            {
                "wagon" => (1, new Rect(609,-36,615,207), 9, new Rect(1211,100,153,75), new Rect(1050,189,150,94), new Rect(1195,310,176,64)),
                "bus" => (2, new Rect(425,-147,750,164), 10, new Rect(1165,-68,219,92), new Rect(686,111,115,89), new Rect(550,272,301,58)),
                "hybrid" => (3, new Rect(528,-66,385,105), 11, new Rect(1003,47,181,103), new Rect(741,59,127,75), new Rect(1020,160,152,50)),
                "pickup" => (4, new Rect(326,-77,426,103), 8, new Rect(1058,-55,183,108), new Rect(577,49,125,77), new Rect(776,146,225,55)),
                "rv" => (5, new Rect(333,-89,639,126), 10, new Rect(988,-51,184,86), new Rect(952,98,165,99), new Rect(938,216,218,53)),
                _ => (0, new Rect(647,-36,1123,272), 8, new Rect(1766,77,249,167), new Rect(1314,256,210,132), new Rect(1543,264,328,108))
            };
            bool Has(string id) => mods != null && mods.Contains(id);
            float headroom = Mathf.Max(0, Has("rack") ? -roof.y : 0, Has("spoiler") ? -spoiler.y : 0);
            Width = w; Height = bottom - top + headroom; Radius = radius;
            pickingMode = PickingMode.Ignore;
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

            var art = Resources.Load<Texture2D>("LastExit/Art/" + asset);
            var parts = Resources.Load<Texture2D>("LastExit/Art/tour-parts");
            Image Layer(string id, Texture2D sheet, float width, float height, Rect src, Rect dest)
            {
                var image = new Image { name = id, image = sheet, scaleMode = ScaleMode.StretchToFill,
                    pickingMode = PickingMode.Ignore, uv = new Rect(src.x / width, 1 - src.yMax / height, src.width / width, src.height / height) };
                image.style.position = Position.Absolute;
                image.style.left = dest.x; image.style.top = dest.y + headroom;
                image.style.width = dest.width; image.style.height = dest.height;
                chassis.Add(image);
                return image;
            }
            Image Part(string id, int index, Rect dest) => Layer(id, parts, 1254, 1254, Parts[index], dest);

            // Replace the factory roof load when a new rack is fitted.
            int cut = Has("rack") ? ride == "van" ? 218 : ride == "wagon" ? 151 : 0 : 0;
            int bodyHeight = bottom - top - cut;
            // The motorhome vent extends into the gap between the pickup tires on the shared sheet.
            if (ride == "pickup")
            {
                Layer("body", art, w, h, new Rect(0, top, w, 387), new Rect(0, 0, w, 387));
                foreach (int x in new[] { frontX, rearX })
                    Layer("tread", art, w, h, new Rect(x - radius, top + 387, radius * 2, bodyHeight - 387),
                        new Rect(x - radius, 387, radius * 2, bodyHeight - 387));
            }
            else Layer("body", art, w, h, new Rect(0, top + cut, w, bodyHeight), new Rect(0, cut, w, bodyHeight));
            Image Wheel(int x, string id)
            {
                float r = Has("wheels") ? radius * 1.06f : radius * .60f;
                var dest = new Rect(x - r, hub - top - r, 2 * r, 2 * r);
                return Has("wheels") ? Part(id, model, dest) :
                    Layer(id, art, w, h, new Rect(x - r, hub - r, 2 * r, 2 * r), dest);
            }
            Front = Wheel(frontX, "front-rim"); Rear = Wheel(rearX, "rear-rim");
            if (ride == "bus") Part("mobile-press", 7, new Rect(954, 71, 404, 235));
            if (Has("rack")) Layer("rack", Resources.Load<Texture2D>("LastExit/Art/tour-racks"), 2172, 724, Loads[model], roof);
            if (Has("spoiler")) Part("spoiler", wing, spoiler);
            if (Has("stereo")) Part("stereo", 6, speakers);
            for (int i = 0; i < Decals.Length; i++)
            {
                if (!Has(Decals[i])) continue;
                float step = stickers.width / 4;
                float size = Mathf.Min(step * 1.04f, stickers.height);
                var decal = Part(Decals[i], 12 + i, new Rect(stickers.x + step * i,
                    stickers.y + (i % 2) * (stickers.height - size), size, size));
                decal.style.rotate = new Rotate(Angle.Degrees(i % 2 == 0 ? -9 : 7));
            }
        }
    }
}
