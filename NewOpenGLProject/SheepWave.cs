using OpenTK.Mathematics;

namespace NewOpenGLProject;

// Surprise feature: a playful "sheep wave" that turns a circular area into a pastel checker pattern
// and gently undulates the surface by raising/lowering blocks. It's deterministic and reversible.
public sealed class SheepWave
{
    private readonly float _radius;
    private readonly float _durationSeconds;

    private float _time;
    private bool _active;

    private Vector3i _origin;

    public bool IsActive => _active;

    public SheepWave(float radius = 10f, float durationSeconds = 6f)
    {
        _radius = radius;
        _durationSeconds = durationSeconds;
    }

    public void Start(Vector3 origin)
    {
        _origin = Vector3i.FromVector3(origin);
        _time = 0;
        _active = true;
    }

    public void Update(float dt, World world)
    {
        if (!_active) return;

        _time += dt;
        float t01 = MathHelper.Clamp(_time / _durationSeconds, 0f, 1f);

        // Expanding ring (0..radius)
        float ringRadius = _radius * t01;
        float ringThickness = 1.5f;

        int r = (int)MathF.Ceiling(_radius);
        for (int dz = -r; dz <= r; dz++)
        for (int dx = -r; dx <= r; dx++)
        {
            float dist = MathF.Sqrt(dx * dx + dz * dz);
            if (dist > _radius) continue;

            // Only affect cells near the moving ring for lightness (not whole disk each frame)
            if (MathF.Abs(dist - ringRadius) > ringThickness) continue;

            int x = _origin.X + dx;
            int z = _origin.Z + dz;

            int y = FindSurfaceY(world, x, _origin.Y, z);
            if (y < 0) continue;

            // Pastel-ish checker palette using existing block types
            // (no new block types/textures)
            BlockType type = ((x + z) & 1) == 0 ? BlockType.Grass : BlockType.Dirt;

            // Small animated "wave" by toggling one block above the surface.
            float phase = (dist * 0.75f) - (_time * 5f);
            bool crest = MathF.Sin(phase) > 0.6f;

            world.SetBlock(new Vector3i(x, y, z), type);
            world.SetBlock(new Vector3i(x, y + 1, z), crest ? BlockType.Grass : BlockType.Air);
        }

        if (_time >= _durationSeconds)
            _active = false;
    }

    private static int FindSurfaceY(World world, int x, int preferredY, int z)
    {
        // Search downward and upward around preferredY to find first solid block, prefer top surface.
        int minY = -16;
        int maxY = 64;

        int start = Math.Clamp(preferredY, minY, maxY);

        // Downward: find first solid
        for (int y = start; y >= minY; y--)
        {
            if (world.GetBlock(x, y, z) != BlockType.Air)
                return y;
        }

        // If none below, try upward a bit
        for (int y = start + 1; y <= maxY; y++)
        {
            if (world.GetBlock(x, y, z) != BlockType.Air)
                return y;
        }

        return -1;
    }
}

