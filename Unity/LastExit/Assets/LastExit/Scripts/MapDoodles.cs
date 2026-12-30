using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    // Small pen illustrations printed on the paper, below the player's route marks.
    public static class MapDoodles
    {
        public static void Draw(Painter2D p, Vector2 center, string kind, float scale)
        {
            p.strokeColor = new Color(.48f, .27f, .18f, .45f); p.lineWidth = .9f;
            void Line(params float[] xy)
            {
                p.BeginPath();
                for (int i = 0; i < xy.Length; i += 2)
                {
                    var point = center + new Vector2(xy[i], xy[i + 1]) * scale;
                    if (i == 0) p.MoveTo(point); else p.LineTo(point);
                }
                p.Stroke();
            }
            switch (kind)
            {
                case "bridge":
                    Line(-21, 10, 21, 10); Line(-12, 15, -12, -13, -9, -13, -9, 15); Line(9, 15, 9, -13, 12, -13, 12, 15);
                    Line(-21, 6, -12, -9, -6, -1, 0, 1, 6, -1, 12, -9, 21, 6); Line(-6, -1, -6, 10); Line(0, 1, 0, 10); Line(6, -1, 6, 10); break;
                case "arch":
                    Line(-16, 17, -14, -1, -9, -14, 0, -20, 9, -14, 14, -1, 16, 17); Line(-12, 17, -10, -1, -6, -12, 0, -15, 6, -12, 10, -1, 12, 17); Line(-20, 18, 20, 18); break;
                case "needle":
                    Line(-11, 20, -4, -9, 4, -9, 11, 20); Line(0, -17, 0, -25); Line(-15, -12, 0, -19, 15, -12, 9, -7, -9, -7, -15, -12); Line(-16, -12, 16, -12); Line(-14, 20, 14, 20); break;
                case "tower":
                    Line(-13, 20, -13, -7, -6, -7, -6, -19, 3, -19, 3, -12, 12, -12, 12, 20, -13, 20); Line(-3, -19, -3, -26); Line(0, -19, 0, -23);
                    for (int y = -6; y < 17; y += 5) Line(-9, y, 8, y); break;
                case "mountain":
                    Line(-24, 16, -8, -14, 8, 16); Line(-4, 5, 9, -22, 25, 16, -24, 16); Line(-13, -5, -8, -1, -4, -6); Line(3, -10, 9, -5, 14, -11); break;
                case "cactus":
                    Line(-4, 19, -4, -19, 2, -22, 6, -19, 6, 19); Line(-4, 6, -17, 6, -17, -8, -11, -8, -11, 0, -4, 0); Line(6, -2, 14, -2, 14, -13, 20, -13, 20, 5, 6, 5); Line(-12, 20, 15, 20); break;
                case "rocket":
                    Line(-7, 10, -7, -10, 0, -24, 7, -10, 7, 10, -7, 10); Line(-7, 0, -15, 14, -7, 10); Line(7, 0, 15, 14, 7, 10); Line(-4, 12, -2, 22, 1, 16, 4, 23, 5, 12); Line(-3, -8, 3, -8, 3, -2, -3, -2, -3, -8); break;
                case "torch":
                    Line(-13, 20, -7, -4, 3, -4, 10, 20, -13, 20); Line(1, -4, 9, -13, 10, -22); Line(6, -22, 9, -28, 13, -22, 6, -22); Line(-8, -8, -8, -15, -2, -18, 3, -13, 2, -7, -8, -8); Line(-7, -17, -10, -22); Line(-2, -19, -2, -25); Line(2, -17, 6, -21); break;
                case "guitar":
                    Line(-10, 20, -18, 16, -19, 7, -12, 0, -12, -7, -6, -10, 0, -5, 3, 2, 11, 5, 12, 13, 6, 21, -10, 20); Line(-4, -1, 12, -24, 18, -22, 1, 3); Line(10, -22, 18, -17); Line(-10, 7, -4, 7, -4, 13, -10, 13, -10, 7); break;
                case "palm":
                    Line(-8, 20, -2, -8, 3, -8, -2, 20); Line(0, -9, -18, -19, -24, -9); Line(0, -9, 17, -21, 23, -12); Line(0, -9, -1, -27, 10, -22); Line(0, -9, -22, -2); Line(0, -9, 22, 2); Line(-17, 21, 17, 21); break;
                case "lighthouse":
                    Line(-10, 20, -6, -11, 6, -11, 10, 20, -10, 20); Line(-8, -12, -8, -19, 8, -19, 8, -12, -8, -12); Line(-11, -19, 0, -25, 11, -19); Line(-6, 1, 7, 5); Line(-8, 10, 9, 14); Line(-11, -15, -24, -22); Line(11, -15, 24, -22); break;
                case "alamo": case "castle":
                    Line(-22, 20, -22, -5, -13, -5, -13, -13, -5, -13, -5, -19, 5, -19, 5, -13, 13, -13, 13, -5, 22, -5, 22, 20, -22, 20); Line(-5, 20, -5, 8, 0, 4, 5, 8, 5, 20); Line(-15, 3, -11, 3, -11, 8, -15, 8, -15, 3); break;
                case "rushmore":
                    Line(-24, 19, -17, -17, -4, -20, 2, -14, 14, -19, 24, 18, -24, 19);
                    for (int x = -13; x <= 15; x += 9) { Line(x - 3, -8, x + 3, -8, x + 4, 5, x, 10, x - 4, 5, x - 3, -8); Line(x, -3, x + 1, 2); } break;
            }
        }
    }
}
