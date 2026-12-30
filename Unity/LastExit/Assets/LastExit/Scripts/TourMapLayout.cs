using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastExit
{
    public static class TourMapLayout
    {
        // Positions are illustrative. Keep the saved geography and travel costs separate from marker spacing.
        public static Dictionary<int, Vector2> SpaceStops(IList<Stop> stops, Func<Stop, Vector2> project, Rect area, int current, ISet<int> next)
        {
            int count = stops.Count;
            var desired = new Vector2[count]; var positions = new Vector2[count]; var radii = new float[count];
            for (int i = 0; i < count; i++)
            {
                desired[i] = positions[i] = project(stops[i]);
                radii[i] = next.Contains(stops[i].id) ? 25 : stops[i].id == current ? 23 : 18;
            }
            for (int iteration = 0; iteration < 140; iteration++)
            {
                for (int i = 0; i < count; i++)
                    for (int j = i + 1; j < count; j++)
                    {
                        Vector2 delta = positions[j] - positions[i]; float distance = delta.magnitude;
                        float spacing = radii[i] + radii[j] + 15;
                        if (distance >= spacing) continue;
                        if (distance < .01f) { float angle = (i * 37 + j * 71) * .31f; delta = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)); distance = 0; }
                        Vector2 push = delta.normalized * (spacing - distance) * .52f;
                        positions[i] -= push; positions[j] += push;
                    }
                for (int i = 0; i < count; i++)
                {
                    positions[i] = Vector2.Lerp(positions[i], desired[i], .003f);
                    positions[i].x = Mathf.Clamp(positions[i].x, area.xMin + radii[i], area.xMax - radii[i]);
                    positions[i].y = Mathf.Clamp(positions[i].y, area.yMin + radii[i], area.yMax - radii[i]);
                }
            }
            var result = new Dictionary<int, Vector2>();
            for (int i = 0; i < count; i++) result[stops[i].id] = positions[i];
            return result;
        }
    }
}
