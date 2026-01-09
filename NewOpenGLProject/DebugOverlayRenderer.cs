using System;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace NewOpenGLProject;

/// <summary>
/// Minimal screen-space and debug-geometry rendering (crosshair + block outline).
/// Kept separate from world renderer; uses its own tiny shaders and dynamic buffers.
/// </summary>
public sealed class DebugOverlayRenderer : IDisposable
{
    private Shader? _overlayShader;
    private Shader? _lineShader;

    private int _overlayVao;
    private int _overlayVbo;

    private int _lineVao;
    private int _lineVbo;

    private bool _initialized;

    private Vector2i _viewport;

    // IMPORTANT: Do not allocate OpenGL resources in constructors.
    // DebugOverlayRenderer.Initialize() must be called after the OpenGL context exists (GameWindow.OnLoad).
    public DebugOverlayRenderer()
    {
    }

    public void Initialize()
    {
        if (_initialized)
            return;

        _overlayShader = new Shader(
            @"#version 330 core
layout(location=0) in vec2 aPosNdc;
void main(){ gl_Position = vec4(aPosNdc, 0.0, 1.0); }
",
            @"#version 330 core
uniform vec3 uColor;
out vec4 fragColor;
void main(){ fragColor = vec4(uColor, 1.0); }
");
        _overlayShader.Initialize();

        _lineShader = new Shader(
            @"#version 330 core
layout(location=0) in vec3 aPos;
uniform mat4 uView;
uniform mat4 uProj;
void main(){ gl_Position = uProj * uView * vec4(aPos, 1.0); }
",
            @"#version 330 core
uniform vec3 uColor;
out vec4 fragColor;
void main(){ fragColor = vec4(uColor, 1.0); }
");
        _lineShader.Initialize();

        // Overlay: vec2 positions in NDC
        _overlayVao = GL.GenVertexArray();
        _overlayVbo = GL.GenBuffer();
        GL.BindVertexArray(_overlayVao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _overlayVbo);
        GL.BufferData(BufferTarget.ArrayBuffer, 0, IntPtr.Zero, BufferUsageHint.StreamDraw);
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 2 * sizeof(float), 0);
        GL.BindVertexArray(0);

        // Lines: vec3 positions in world space
        _lineVao = GL.GenVertexArray();
        _lineVbo = GL.GenBuffer();
        GL.BindVertexArray(_lineVao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _lineVbo);
        GL.BufferData(BufferTarget.ArrayBuffer, 0, IntPtr.Zero, BufferUsageHint.StreamDraw);
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 3 * sizeof(float), 0);
        GL.BindVertexArray(0);

        _initialized = true;
    }

    public void Resize(int width, int height)
    {
        _viewport = new Vector2i(width, height);
    }

    public void RenderCrosshair(GameConfig config)
    {
        if (!_initialized) return;
        if (!config.ShowCrosshair) return;
        if (_viewport.X <= 0 || _viewport.Y <= 0) return;

        float halfSizePx = MathF.Max(1f, config.CrosshairSizePixels);
        float thicknessPx = MathF.Max(1f, config.CrosshairThicknessPixels);

        // Convert pixel offsets around center into NDC.
        float dx = (halfSizePx / _viewport.X) * 2f;
        float dy = (halfSizePx / _viewport.Y) * 2f;

        // Simple '+' (two line segments) in NDC.
        Span<float> verts = stackalloc float[8]
        {
            -dx, 0f,
             dx, 0f,
             0f, -dy,
             0f,  dy,
        };

        _overlayShader!.Use();
        int colorLoc = _overlayShader.GetUniformLocation("uColor");
        GL.Uniform3(colorLoc, config.CrosshairColorR, config.CrosshairColorG, config.CrosshairColorB);

        GL.Disable(EnableCap.DepthTest);
        GL.LineWidth(thicknessPx);

        GL.BindVertexArray(_overlayVao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _overlayVbo);
        GL.BufferData(BufferTarget.ArrayBuffer, verts.Length * sizeof(float), verts.ToArray(), BufferUsageHint.StreamDraw);
        GL.DrawArrays(PrimitiveType.Lines, 0, 4);
        GL.BindVertexArray(0);

        GL.Enable(EnableCap.DepthTest);
    }

    public void RenderBlockOutline(GameConfig config, World world, Camera camera, RaycastHit? hit)
    {
        if (!_initialized) return;
        if (!config.ShowBlockOutline) return;
        if (hit is null) return;

        var pos = hit.Value.Position;
        var color = new Vector3(config.OutlineColorR, config.OutlineColorG, config.OutlineColorB);

        Span<Vector3i> normals = stackalloc Vector3i[6]
        {
            new Vector3i( 1, 0, 0),
            new Vector3i(-1, 0, 0),
            new Vector3i( 0, 1, 0),
            new Vector3i( 0,-1, 0),
            new Vector3i( 0, 0, 1),
            new Vector3i( 0, 0,-1),
        };

        // Worst case: 6 faces * 4 edges * 2 verts = 48 verts.
        Span<float> lineVerts = stackalloc float[48 * 3];
        int vCount = 0;

        foreach (var n in normals)
        {
            if (world.GetBlock(pos.X + n.X, pos.Y + n.Y, pos.Z + n.Z) != BlockType.Air)
                continue;

            AddFaceEdges(pos, n, ref lineVerts, ref vCount);
        }

        if (vCount == 0)
            return;

        _lineShader!.Use();
        int locView = _lineShader.GetUniformLocation("uView");
        int locColor = _lineShader.GetUniformLocation("uColor");

        Matrix4 view = camera.ViewMatrix;
        GL.UniformMatrix4(locView, false, ref view);
        GL.Uniform3(locColor, ref color);

        GL.LineWidth(MathF.Max(1f, config.OutlineLineWidth));

        GL.BindVertexArray(_lineVao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _lineVbo);
        GL.BufferData(BufferTarget.ArrayBuffer, vCount * sizeof(float), lineVerts.Slice(0, vCount).ToArray(), BufferUsageHint.StreamDraw);
        GL.DrawArrays(PrimitiveType.Lines, 0, vCount / 3);
        GL.BindVertexArray(0);
    }

    public void SetProjection(Matrix4 projection)
    {
        if (!_initialized) return;
        _lineShader!.Use();
        int locProj = _lineShader.GetUniformLocation("uProj");
        GL.UniformMatrix4(locProj, false, ref projection);
    }

    private static void AddFaceEdges(Vector3i block, Vector3i normal, ref Span<float> outVerts, ref int floatCount)
    {
        // Face corners for the given normal (axis-aligned cube).
        Vector3 a, b, c, d;
        int x = block.X, y = block.Y, z = block.Z;

        if (normal.X == 1)
        {
            a = new Vector3(x + 1, y, z);
            b = new Vector3(x + 1, y + 1, z);
            c = new Vector3(x + 1, y + 1, z + 1);
            d = new Vector3(x + 1, y, z + 1);
        }
        else if (normal.X == -1)
        {
            a = new Vector3(x, y, z + 1);
            b = new Vector3(x, y + 1, z + 1);
            c = new Vector3(x, y + 1, z);
            d = new Vector3(x, y, z);
        }
        else if (normal.Y == 1)
        {
            a = new Vector3(x, y + 1, z + 1);
            b = new Vector3(x + 1, y + 1, z + 1);
            c = new Vector3(x + 1, y + 1, z);
            d = new Vector3(x, y + 1, z);
        }
        else if (normal.Y == -1)
        {
            a = new Vector3(x, y, z);
            b = new Vector3(x + 1, y, z);
            c = new Vector3(x + 1, y, z + 1);
            d = new Vector3(x, y, z + 1);
        }
        else if (normal.Z == 1)
        {
            a = new Vector3(x + 1, y, z + 1);
            b = new Vector3(x + 1, y + 1, z + 1);
            c = new Vector3(x, y + 1, z + 1);
            d = new Vector3(x, y, z + 1);
        }
        else // normal.Z == -1
        {
            a = new Vector3(x, y, z);
            b = new Vector3(x, y + 1, z);
            c = new Vector3(x + 1, y + 1, z);
            d = new Vector3(x + 1, y, z);
        }

        AddEdge(a, b, ref outVerts, ref floatCount);
        AddEdge(b, c, ref outVerts, ref floatCount);
        AddEdge(c, d, ref outVerts, ref floatCount);
        AddEdge(d, a, ref outVerts, ref floatCount);
    }

    private static void AddEdge(Vector3 a, Vector3 b, ref Span<float> outVerts, ref int floatCount)
    {
        outVerts[floatCount++] = a.X;
        outVerts[floatCount++] = a.Y;
        outVerts[floatCount++] = a.Z;

        outVerts[floatCount++] = b.X;
        outVerts[floatCount++] = b.Y;
        outVerts[floatCount++] = b.Z;
    }

    public void Dispose()
    {
        if (_overlayVbo != 0) GL.DeleteBuffer(_overlayVbo);
        if (_overlayVao != 0) GL.DeleteVertexArray(_overlayVao);
        if (_lineVbo != 0) GL.DeleteBuffer(_lineVbo);
        if (_lineVao != 0) GL.DeleteVertexArray(_lineVao);

        _overlayShader?.Dispose();
        _lineShader?.Dispose();

        _overlayShader = null;
        _lineShader = null;
        _initialized = false;
    }
}
