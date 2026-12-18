using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Minimap
{
    // One-time ear clipping of simple polygons (clockwise or counter-clockwise).
    public static class MinimapPolygon
    {
        private const float Epsilon = 0.00001f;
        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        public static Vector2[] Clean(Vector2[] input)
        {
            if (input == null || input.Length < 3)
            {
                throw new ArgumentException("A footprint needs at least 3 vertices.");
            }
            var points = new List<Vector2>(input.Length);
            foreach (var p in input)
            {
                if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsInfinity(p.x) || float.IsInfinity(p.y))
                {
                    throw new ArgumentException("Non-finite footprint coordinate.");
                }
                if (points.Count == 0 || (points[points.Count - 1] - p).sqrMagnitude > Epsilon * Epsilon)
                {
                    points.Add(p);
                }
            }
            if (points.Count > 1 && (points[0] - points[points.Count - 1]).sqrMagnitude <= Epsilon * Epsilon)
            {
                points.RemoveAt(points.Count - 1);
            }
            bool changed = true;
            while (changed && points.Count > 3)
            {
                changed = false;
                for (int i = 0; i < points.Count; i++)
                {
                    Vector2 a = points[(i + points.Count - 1) % points.Count], b = points[i], c = points[(i + 1) % points.Count];
                    if (Mathf.Abs(Cross(b - a, c - b)) <= Epsilon && Vector2.Dot(b - a, c - b) >= 0)
                    {
                        points.RemoveAt(i);
                        changed = true;
                        break;
                    }
                }
            }
            if (points.Count < 3)
            {
                throw new ArgumentException("Degenerate footprint.");
            }
            return points.ToArray();
        }

        public static int[] Triangulate(Vector2[] polygon)
        {
            int n = polygon.Length;
            if (n < 3)
            {
                throw new ArgumentException("A footprint needs at least 3 vertices.");
            }
            double area = 0;
            Vector2 origin = polygon[0];
            for (int i = 0; i < n; i++)
            {
                area += Cross(polygon[i] - origin, polygon[(i + 1) % n] - origin);
            }
            if (Math.Abs(area) <= Epsilon)
            {
                throw new ArgumentException("Footprint has zero area.");
            }
            var remaining = new List<int>(n);
            for (int i = 0; i < n; i++)
            {
                remaining.Add(area > 0 ? i : n - 1 - i);
            }
            // Reject crossing non-adjacent edges, including self-touching polygons.
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    if (j == i + 1 || (i == 0 && j == n - 1))
                    {
                        continue;
                    }
                    if (SegmentsIntersect(polygon[i], polygon[(i + 1) % n], polygon[j], polygon[(j + 1) % n]))
                    {
                        throw new ArgumentException("Footprint is self-intersecting.");
                    }
                }
            }
            var triangles = new List<int>((n - 2) * 3);
            while (remaining.Count > 3)
            {
                bool found = false;
                for (int i = 0; i < remaining.Count; i++)
                {
                    int a = remaining[(i + remaining.Count - 1) % remaining.Count], b = remaining[i], c = remaining[(i + 1) % remaining.Count];
                    if (Cross(polygon[b] - polygon[a], polygon[c] - polygon[b]) <= Epsilon)
                    {
                        continue;
                    }
                    bool occupied = false;
                    for (int j = 0; j < remaining.Count; j++)
                    {
                        int p = remaining[j];
                        if (p == a || p == b || p == c)
                        {
                            continue;
                        }
                        if (InTriangle(polygon[p], polygon[a], polygon[b], polygon[c]))
                        {
                            occupied = true;
                            break;
                        }
                    }
                    if (occupied)
                    {
                        continue;
                    }
                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(c);
                    remaining.RemoveAt(i);
                    found = true;
                    break;
                }
                if (!found)
                {
                    throw new ArgumentException("Footprint could not be triangulated.");
                }
            }
            triangles.AddRange(remaining);
            return triangles.ToArray();
        }

        private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
            => Cross(b - a, p - a) >= -Epsilon && Cross(c - b, p - b) >= -Epsilon && Cross(a - c, p - c) >= -Epsilon;

        private static bool OnSegment(Vector2 p, Vector2 a, Vector2 b)
            => Mathf.Abs(Cross(b - a, p - a)) <= Epsilon &&
            Vector2.Dot(p - a, p - b) <= Epsilon;

        private static bool SegmentsIntersect(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float x = Cross(b - a, c - a), y = Cross(b - a, d - a), z = Cross(d - c, a - c), w = Cross(d - c, b - c);
            return ((x > Epsilon && y < -Epsilon || x < -Epsilon && y > Epsilon) && (z > Epsilon && w < -Epsilon || z < -Epsilon
                && w > Epsilon)) ||
                OnSegment(c, a, b) || OnSegment(d, a, b) || OnSegment(a, c, d) || OnSegment(b, c, d);
        }

        public static Rect Bounds(Vector2[] points)
        {
            Vector2 min = points[0], max = min;
            for (int i = 1; i < points.Length; i++)
            {
                min = Vector2.Min(min, points[i]);
                max = Vector2.Max(max, points[i]);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        public static bool Contains(Vector2[] polygon, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[j], b = polygon[i];
                if (OnSegment(p, a, b))
                {
                    return true;
                }
                if ((a.y > p.y) != (b.y > p.y) &&
                    p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }
            return inside;
        }
    }
}
