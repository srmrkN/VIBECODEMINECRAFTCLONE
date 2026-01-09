using OpenTK.Mathematics;

namespace NewOpenGLProject;

public readonly struct Vector3i
{
    public int X { get; }
    public int Y { get; }
    public int Z { get; }
    public Vector3i(int x, int y, int z) { X = x; Y = y; Z = z; }
    public static Vector3i Zero => new Vector3i(0,0,0);

    public static Vector3i FromVector3(Vector3 v) => new Vector3i((int)MathF.Floor(v.X), (int)MathF.Floor(v.Y), (int)MathF.Floor(v.Z));

    public static Vector3i operator +(Vector3i a, Vector3i b) => new Vector3i(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Vector3i operator -(Vector3i a, Vector3i b) => new Vector3i(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
}

public static class MathUtil
{
    public static int PositiveMod(int x, int m)
    {
        int r = x % m;
        if (r < 0) r += m;
        return r;
    }
}
