using OpenTK.Mathematics;

namespace NewOpenGLProject;

public static class Material
{
    public static Vector3 ColorOf(BlockType type) => type switch
    {
        BlockType.Dirt => new Vector3(0.6f, 0.4f, 0.2f),
        BlockType.Grass => new Vector3(0.2f, 0.8f, 0.2f),
        BlockType.Stone => new Vector3(0.5f, 0.5f, 0.5f),
        _ => new Vector3(0.0f, 0.0f, 0.0f)
    };
}

