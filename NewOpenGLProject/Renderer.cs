using System;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace NewOpenGLProject;

public class Renderer : IDisposable, IRenderer
{
    private Shader? _shader;
    private Matrix4 _projection = Matrix4.Identity;

    public TextureManager Textures { get; }
    public TextureAtlas Atlas { get; }
    public BlockRegistry Blocks { get; }

    // IMPORTANT: Do not allocate OpenGL resources in constructors.
    // Renderer.Initialize() must be called after GameWindow creates the OpenGL context (in OnLoad).
    public Renderer()
    {
        Blocks = new BlockRegistry();

        var texturesFolder = Path.Combine(AppContext.BaseDirectory, "Assets", "Textures");
        Textures = new TextureManager(texturesFolder);
        Atlas = new TextureAtlas(texturesFolder);
    }

    public void Initialize()
    {
        if (_shader != null)
            return;

        // Build atlas (requires OpenGL context because it uploads the final texture).
        Atlas.BuildAndUpload();

        string vs = @"#version 330 core
layout(location = 0) in vec3 aPosition;
layout(location = 1) in vec3 aNormal;
layout(location = 2) in vec3 aColor;
layout(location = 3) in vec2 aUv;

uniform mat4 uModel;
uniform mat4 uView;
uniform mat4 uProj;

out vec3 vNormal;
out vec3 vColor;
out vec2 vUv;

void main() {
    vNormal = mat3(uModel) * aNormal;
    vColor = aColor;
    vUv = aUv;
    gl_Position = uProj * uView * uModel * vec4(aPosition, 1.0);
}
";
        string fs = @"#version 330 core
in vec3 vNormal;
in vec3 vColor;
in vec2 vUv;

uniform sampler2D uTexture;

out vec4 fragColor;

void main() {
    vec3 n = normalize(vNormal);
    vec3 lightDir = normalize(vec3(0.5, 1.0, 0.3));
    float diff = max(dot(n, lightDir), 0.15);

    vec4 tex = texture(uTexture, vUv);
    vec3 col = (tex.rgb * vColor) * diff;
    fragColor = vec4(col, tex.a);
}
";

        _shader = new Shader(vs, fs);
        _shader.Initialize();

        _shader.Use();
        int texLoc = _shader.GetUniformLocation("uTexture");
        GL.Uniform1(texLoc, 0);
    }

    public Mesh CreateMesh(float[] vertices, uint[] indices)
    {
        return new Mesh(vertices, indices, hasUv: true);
    }

    public void Resize(int width, int height)
    {
        float aspect = MathF.Max(0.1f, width / (float)MathF.Max(1, height));
        _projection = Matrix4.CreatePerspectiveFieldOfView(MathHelper.DegreesToRadians(70f), aspect, 0.1f, 1000f);
    }

    public void Render(World world, Camera camera)
    {
        if (_shader is null)
            throw new InvalidOperationException("Renderer.Initialize() must be called after OpenGL context creation.");

        _shader.Use();
        int locModel = _shader.GetUniformLocation("uModel");
        int locView = _shader.GetUniformLocation("uView");
        int locProj = _shader.GetUniformLocation("uProj");

        Matrix4 view = camera.ViewMatrix;
        GL.UniformMatrix4(locView, false, ref view);
        GL.UniformMatrix4(locProj, false, ref _projection);

        Atlas.Texture.Bind(TextureUnit.Texture0);

        // Atlas гарантированно не пуст (BuildAndUpload() кидает исключение, если PNG не найдено).
        using var e = Atlas.UvByName.Keys.GetEnumerator();
        if (!e.MoveNext())
            throw new InvalidOperationException("Texture atlas has no entries.");
        AtlasUvRect fallback = Atlas.GetRequiredUv(e.Current);

        AtlasUvRect GetUvForBlock(BlockType type)
        {
            if (type == BlockType.Air)
                return fallback;

            var texName = Blocks.GetTextureName(type);
            return Atlas.TryGetUv(texName, out var rect) ? rect : fallback;
        }

        foreach (var chunk in world.GetChunks())
        {
            chunk.RebuildMeshIfNeeded(world.GetBlock, GetUvForBlock);
            Matrix4 model = Matrix4.Identity;
            GL.UniformMatrix4(locModel, false, ref model);
            chunk.Render();
        }
    }

    public void Dispose()
    {
        Atlas.Dispose();
        Textures.Dispose();
        _shader?.Dispose();
        _shader = null;
    }
}
