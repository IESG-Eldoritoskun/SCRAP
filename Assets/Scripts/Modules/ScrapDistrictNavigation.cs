using UnityEngine;

/// <summary>Exterior approach points and the walkable side of each district entrance.</summary>
internal static class ScrapDistrictNavigation
{
    internal readonly struct Entrance
    {
        public readonly Rect Interior;
        public readonly Vector3 Outside, Inside;

        public Entrance(float west, float south, float east, float north, Vector3 outside, Vector3 inside)
        {
            Interior = Rect.MinMaxRect(west, south, east, north);
            Outside = outside;
            Inside = inside;
        }
    }

    private static readonly Entrance[] Entrances =
    {
        new(-2f, -13f, 26.45f, 24f, new(30f, 1.55f, 0f), new(24f, 2.02f, 0f)),
        new(183f, 58f, 217f, 104.35f, new(206f, 0f, 108f), new(206f, 0f, 102f)),
        new(177.65f, -171f, 214f, -121f, new(173.8f, .4f, -163.4f), new(180.5f, .6f, -163.4f)),
        new(402f, -16.59f, 438f, 19.5f, new(420f, 0f, -21f), new(420f, 0f, -14f))
    };

    internal static int Find(Vector3 point)
    {
        var horizontal = new Vector2(point.x, point.z);
        for (int i = 0; i < Entrances.Length; i++)
            if (Entrances[i].Interior.Contains(horizontal)) return i;
        return -1;
    }

    internal static Entrance Get(int district) => Entrances[district];

    internal static float HorizontalSquared(Vector3 a, Vector3 b)
    {
        float x = a.x - b.x;
        float z = a.z - b.z;
        return x * x + z * z;
    }
}

