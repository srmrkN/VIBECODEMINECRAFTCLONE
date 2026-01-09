using OpenTK.Mathematics;

namespace NewOpenGLProject;

public interface IRenderer
{
    Mesh CreateMesh(float[] vertices, uint[] indices);

    TextureManager Textures { get; }
    BlockRegistry Blocks { get; }
}
