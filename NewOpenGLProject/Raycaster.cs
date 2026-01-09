using OpenTK.Mathematics;

namespace NewOpenGLProject;

public readonly struct RaycastHit
{
    public Vector3i Position { get; }
    public Vector3i Normal { get; }
    public RaycastHit(Vector3i position, Vector3i normal) { Position = position; Normal = normal; }
}

public static class Raycaster
{
    // Simple voxel raycast using small fixed step and tracking voxel transitions.
    public static RaycastHit? RaycastWorld(Vector3 origin, Vector3 direction, World world, float maxDistance)
    {
        if (direction.LengthSquared < 1e-6f) return null;
        Vector3 dir = direction.Normalized();

        float step = 0.05f;
        float traveled = 0f;

        Vector3 prevPos = origin;
        Vector3i prevVoxel = Vector3i.FromVector3(prevPos);

        // If starting inside a solid voxel, return it immediately
        if (world.GetBlock(prevVoxel.X, prevVoxel.Y, prevVoxel.Z) != BlockType.Air)
        {
            // approximate normal from inverse ray direction
            var nx = (int)MathF.Sign(-dir.X);
            var ny = (int)MathF.Sign(-dir.Y);
            var nz = (int)MathF.Sign(-dir.Z);
            var normal = new Vector3i(nx, ny, nz);
            return new RaycastHit(prevVoxel, normal);
        }

        while (traveled <= maxDistance)
        {
            traveled += step;
            Vector3 pos = origin + dir * traveled;
            Vector3i voxel = Vector3i.FromVector3(pos);
            if (voxel.X != prevVoxel.X || voxel.Y != prevVoxel.Y || voxel.Z != prevVoxel.Z)
            {
                // entered a new voxel; check if solid
                var type = world.GetBlock(voxel.X, voxel.Y, voxel.Z);
                if (type != BlockType.Air)
                {
                    // normal is direction from previous voxel to current voxel
                    int nx = Math.Clamp(voxel.X - prevVoxel.X, -1, 1);
                    int ny = Math.Clamp(voxel.Y - prevVoxel.Y, -1, 1);
                    int nz = Math.Clamp(voxel.Z - prevVoxel.Z, -1, 1);
                    var normal = new Vector3i(nx, ny, nz);
                    return new RaycastHit(voxel, normal);
                }
                prevVoxel = voxel;
            }
        }

        return null;
    }
}

