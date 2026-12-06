using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Finds walking directions on the exterior's existing road centerlines.</summary>
internal sealed class ScrapRoadGuide
{
    internal enum StepKind { Unavailable, Join, Follow, Arrive }

    private const float SampleSpacing = 3f;
    private const float JunctionRadius = 5.6f;
    private const float RoadsideDistance = 4.5f;

    private sealed class Waypoint
    {
        public Vector3 Position;
        public int Road;
        public bool Endpoint;
        public readonly List<int> Neighbors = new();
    }

    private readonly List<Waypoint> waypoints = new();
    private readonly List<int> open = new();
    private readonly List<int> path = new();
    private readonly float[] costs;
    private readonly int[] previous;
    private int cachedDestination = -1;
    private readonly Terrain terrain;

    internal ScrapRoadGuide(Vector3[][] routes, Scene exterior)
    {
        if (exterior.IsValid() && exterior.isLoaded)
            foreach (var candidate in Terrain.activeTerrains)
                if (candidate.gameObject.scene == exterior) { terrain = candidate; break; }
        foreach (var route in routes) AddRoad(AvoidWorkshop(route));
        AddComplexRoads(exterior);
        ConnectJunctions();
        costs = new float[waypoints.Count];
        previous = new int[waypoints.Count];
    }

    private static Vector3[] AvoidWorkshop(Vector3[] points)
    {
        if (points == null || points.Length < 2 ||
            DistanceSquared(points[0], new Vector3(-110, 0, 70)) > 1f ||
            DistanceSquared(points[^1], new Vector3(47, 0, 5)) > 1f) return points;

        // The newer workshop wings cover the old curve. Go around the north loading yard.
        var revised = new List<Vector3>();
        foreach (var point in points)
        {
            if (point.x > -15f) break;
            revised.Add(point);
        }
        revised.AddRange(new[]
        {
            new Vector3(-9f, 0f, 25f), new Vector3(9f, 0f, 32f), new Vector3(31f, 0f, 32f),
            new Vector3(34f, 0f, 23f), new Vector3(38f, 0f, 12f), points[^1]
        });
        return revised.ToArray();
    }

    private void AddComplexRoads(Scene exterior)
    {
        if (!exterior.IsValid() || !exterior.isLoaded) return;
        foreach (var root in exterior.GetRootGameObjects())
        {
            var roads = root.transform.Find("02 - Red de caminos de concreto");
            if (!roads) continue;
            // The original strip transforms also define the centerlines of the combined asphalt mesh.
            foreach (Transform branch in roads)
            foreach (Transform strip in branch)
            {
                if (strip.name != "Camino de concreto" && strip.name != "Rellano de rampa") continue;
                AddRoad(new[]
                {
                    strip.TransformPoint(new Vector3(0, 0, -.5f)),
                    strip.TransformPoint(new Vector3(0, 0, .5f))
                });
            }
            break;
        }
    }

    private void AddRoad(Vector3[] points)
    {
        if (points == null || points.Length < 2) return;
        int road = waypoints.Count;
        AddWaypoint(points[0], road);
        for (int i = 1; i < points.Length; i++)
        {
            float length = Distance(points[i - 1], points[i]);
            if (length < .05f) continue;
            int steps = Mathf.CeilToInt(length / SampleSpacing);
            for (int step = 1; step <= steps; step++)
            {
                AddWaypoint(Vector3.Lerp(points[i - 1], points[i], (float)step / steps), road);
                Connect(waypoints.Count - 2, waypoints.Count - 1);
            }
        }
        waypoints[road].Endpoint = true;
        waypoints[^1].Endpoint = true;
    }

    private void AddWaypoint(Vector3 position, int road) => waypoints.Add(new Waypoint { Position = position, Road = road });

    private void ConnectJunctions()
    {
        var cells = new Dictionary<Vector2Int, List<int>>();
        for (int i = 0; i < waypoints.Count; i++)
        {
            var point = waypoints[i];
            var position = point.Position;
            var cell = new Vector2Int(Mathf.FloorToInt(position.x / JunctionRadius), Mathf.FloorToInt(position.z / JunctionRadius));
            for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
            {
                if (!cells.TryGetValue(cell + new Vector2Int(x, z), out var nearby)) continue;
                foreach (int j in nearby)
                {
                    var other = waypoints[j];
                    float gap = Distance(position, other.Position);
                    bool join = point.Road == other.Road
                        ? point.Endpoint && other.Endpoint && gap < .15f
                        : gap <= (point.Endpoint || other.Endpoint ? JunctionRadius : SampleSpacing);
                    if (join) Connect(i, j);
                }
            }
            if (!cells.TryGetValue(cell, out var members)) cells.Add(cell, members = new List<int>());
            members.Add(i);
        }
    }

    private void Connect(int a, int b)
    {
        waypoints[a].Neighbors.Add(b);
        waypoints[b].Neighbors.Add(a);
    }

    internal StepKind GetStep(Vector3 origin, Vector3 target, out Vector3 step)
    {
        step = target;
        if (waypoints.Count < 2) return StepKind.Unavailable;
        int start = ClosestWaypoint(origin);
        int end = ClosestWaypoint(target);
        if (Distance(origin, waypoints[end].Position) <= RoadsideDistance) return StepKind.Arrive;
        int startIndex = end == cachedDestination ? path.IndexOf(start) : -1;
        if (startIndex < 0)
        {
            cachedDestination = -1;
            if (!FindPath(start, end)) return StepKind.Unavailable;
            cachedDestination = end;
            startIndex = path.Count - 1;
        }

        if (Distance(origin, waypoints[start].Position) > RoadsideDistance)
        {
            step = waypoints[start].Position;
            return StepKind.Join;
        }

        // Skip nearby samples, but point along the road instead of across its next curve.
        for (int i = startIndex - 1; i >= 0; i--)
        {
            var point = waypoints[path[i]].Position;
            if (Distance(origin, point) <= 3.5f) continue;
            step = point;
            return StepKind.Follow;
        }
        return StepKind.Arrive;
    }

    private int ClosestWaypoint(Vector3 position)
    {
        int best = 0;
        float min = float.PositiveInfinity;
        for (int i = 0; i < waypoints.Count; i++)
        {
            float gap = DistanceSquared(position, waypoints[i].Position);
            if (gap >= min) continue;
            best = i;
            min = gap;
        }
        return best;
    }

    private bool FindPath(int start, int end)
    {
        open.Clear();
        path.Clear();
        System.Array.Fill(costs, float.PositiveInfinity);
        costs[start] = 0;
        open.Add(start);

        while (open.Count > 0)
        {
            int best = 0;
            float priority = float.PositiveInfinity;
            for (int i = 0; i < open.Count; i++)
            {
                int candidate = open[i];
                float score = costs[candidate] + Distance(waypoints[candidate].Position, waypoints[end].Position);
                if (score >= priority) continue;
                best = i;
                priority = score;
            }

            int current = open[best];
            if (current == end)
            {
                for (int i = end; i != start; i = previous[i]) path.Add(i);
                path.Add(start);
                return true;
            }
            open.RemoveAt(best);
            foreach (int next in waypoints[current].Neighbors)
            {
                float distance = costs[current] + Distance(waypoints[current].Position, waypoints[next].Position);
                if (distance >= costs[next]) continue;
                costs[next] = distance;
                previous[next] = current;
                if (!open.Contains(next)) open.Add(next);
            }
        }
        return false;
    }

    internal Vector3 SurfacePoint(Vector3 point)
    {
        if (terrain) point.y = Mathf.Max(point.y, terrain.SampleHeight(point) + terrain.transform.position.y);
        return point;
    }

    private static float Distance(Vector3 a, Vector3 b) => Mathf.Sqrt(DistanceSquared(a, b));

    private static float DistanceSquared(Vector3 a, Vector3 b)
    {
        float x = a.x - b.x;
        float z = a.z - b.z;
        return x * x + z * z;
    }
}

