using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed class OpeningMenu : VisualElement
    {
        // All moving pieces share the source illustration's top-left pixel coordinates.
        private const float VanWidth = 2172, VanHeight = 724;
        private static readonly Rect Panel = new Rect(850, 234, 445, 401);
        private const float DriveTime = 1.42f, SlideStart = 1.70f, SlideTime = .68f;
        private readonly VisualElement van = new VisualElement { name = "opening-van" };
        private readonly VisualElement body = new VisualElement();
        private readonly Image sky, door, front, rear;
        private readonly Button skip;
        private IVisualElementScheduledItem animation;
        public System.Action<string, float> Sound;
        private bool braked, slid;
        private float startTime = -1, distance, scale;
        public VisualElement Actions { get; } = new VisualElement { name = "opening-actions" };

        public OpeningMenu(bool animate)
        {
            AddToClassList("hero");
            sky = Picture("opening-desert");
            sky.StretchToParentSize(); Add(sky);
            var title = new VisualElement { pickingMode = PickingMode.Ignore };
            title.AddToClassList("opening-title"); Add(title);
            var logo = Picture("wordmark");
            logo.scaleMode = ScaleMode.ScaleToFit;
            logo.AddToClassList("opening-logo"); title.Add(logo);
            var subtitle = new Label("BAND TOUR ROGUELIKE");
            subtitle.AddToClassList("opening-subtitle"); title.Add(subtitle);

            van.style.position = Position.Absolute;
            van.style.width = VanWidth; van.style.height = VanHeight;
            van.style.transformOrigin = new TransformOrigin(0, 0);
            Add(van);
            var shadow = new VisualElement { pickingMode = PickingMode.Ignore };
            shadow.AddToClassList("van-shadow"); van.Add(shadow);
            body.StretchToParentSize(); van.Add(body);
            var illustration = Picture("opening-van");
            illustration.StretchToParentSize(); body.Add(illustration);

            Image Piece(Rect rect)
            {
                var piece = new Image
                {
                    image = illustration.image, scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore,
                    uv = new Rect(rect.x / VanWidth, 1 - rect.yMax / VanHeight, rect.width / VanWidth, rect.height / VanHeight)
                };
                Place(piece, rect);
                return piece;
            }
            Image Wheel(float x)
            {
                // A square around the rim stays inside the tire at every rotation.
                var wheel = Piece(new Rect(x - 69, 623 - 69, 138, 138));
                body.Add(wheel);
                return wheel;
            }
            front = Wheel(480); rear = Wheel(1623);

            // The closed panel exactly covers the opening. It runs outside the body,
            // over the rear quarter, so the controls never move with the door.
            var interior = new VisualElement();
            Place(interior, Panel); interior.AddToClassList("van-interior"); body.Add(interior);
            var grain = Picture("opening-desert");
            grain.uv = new Rect(.08f, .52f, .25f, .41f);
            grain.StretchToParentSize(); interior.Add(grain);
            Actions.AddToClassList("opening-actions"); interior.Add(Actions);
            door = Piece(Panel); door.name = "sliding-door"; body.Add(door);
            RegisterCallback<GeometryChangedEvent>(LayoutScene);
            if (animate)
            {
                van.style.visibility = Visibility.Hidden;
                Actions.SetEnabled(false);
                skip = new Button(Finish) { name = "skip-intro", text = "Click or press Space to skip" };
                skip.AddToClassList("opening-skip"); skip.StretchToParentSize(); Add(skip);
                skip.RegisterCallback<KeyDownEvent>(e =>
                {
                    if (e.keyCode != KeyCode.Space && e.keyCode != KeyCode.Return && e.keyCode != KeyCode.Escape) return;
                    e.StopImmediatePropagation(); Finish();
                }, TrickleDown.TrickleDown);
            }
        }

        private static Image Picture(string asset) => new Image
        {
            image = Resources.Load<Texture2D>("LastExit/Art/" + asset),
            scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore
        };

        private static void Place(VisualElement el, Rect rect)
        {
            el.style.position = Position.Absolute;
            el.style.left = rect.x; el.style.top = rect.y;
            el.style.width = rect.width; el.style.height = rect.height;
        }

        public void Begin()
        {
            if (skip == null) { Finish(); return; }
            skip.Focus();
            animation = schedule.Execute(Tick).Every(16);
        }

        private void LayoutScene(GeometryChangedEvent evt)
        {
            float w = contentRect.width, h = contentRect.height;
            if (w <= 0 || h <= 0) return;
            float aspect = w / h * sky.image.height / sky.image.width;
            // Keep the road at tire height when wide windows crop the desert.
            sky.uv = aspect > 1 ? new Rect(0, .07f * (1 - 1 / aspect), 1, 1 / aspect)
                : new Rect((1 - aspect) * .5f, 0, aspect, 1);
            scale = Mathf.Min(w / 1980, h / 1110);
            float x = (w - VanWidth * scale) / 2;
            van.style.left = x; van.style.top = h * .93f - VanHeight * scale;
            van.style.scale = new Scale(new Vector3(scale, scale, 1));
            distance = (w - x) / scale;
            if (animation != null && startTime < 0) Pose(0);
            van.style.visibility = Visibility.Visible;
        }

        private void Tick()
        {
            if (distance <= 0) return;
            if (startTime < 0) startTime = Time.realtimeSinceStartup;
            float elapsed = Time.realtimeSinceStartup - startTime;
            if (!braked && elapsed >= .46f) { Sound?.Invoke("brakes", .48f); braked = true; }
            if (!slid && elapsed >= SlideStart) { Sound?.Invoke("slide", .65f); slid = true; }
            if (elapsed >= SlideStart + SlideTime) Finish();
            else Pose(elapsed);
        }

        private void Pose(float elapsed)
        {
            float remaining = 1 - Mathf.Clamp01(elapsed / DriveTime);
            float offset = distance * remaining * remaining;
            // Translation is in panel units. The wheel radius and offset use source pixels.
            van.style.translate = new Translate(offset * scale, 0);
            var roll = new Rotate(new Angle(offset / 110 * Mathf.Rad2Deg));
            front.style.rotate = roll; rear.style.rotate = roll;
            float brake = Mathf.InverseLerp(DriveTime - .18f, SlideStart, elapsed);
            body.style.rotate = new Rotate(new Angle(-.36f * Mathf.Sin(2 * Mathf.PI * brake) * (1 - brake)));
            float slide = Mathf.SmoothStep(0, 1, (elapsed - SlideStart) / SlideTime);
            door.style.translate = new Translate((Panel.width + 4) * slide, -4 * Mathf.Sin(slide * Mathf.PI));
        }

        private void Finish()
        {
            animation?.Pause(); animation = null;
            Pose(SlideStart + SlideTime);
            skip?.RemoveFromHierarchy();
            Actions.SetEnabled(true);
        }
    }
}
