using System;
using OpenTK.Graphics.OpenGL4;

namespace NewOpenGLProject;

public sealed class Shader : IDisposable
{
    private readonly string _vertexSrc;
    private readonly string _fragmentSrc;

    public int Handle { get; private set; }

    public Shader(string vertexSrc, string fragmentSrc)
    {
        _vertexSrc = vertexSrc;
        _fragmentSrc = fragmentSrc;
        Handle = 0;
    }

    public void Initialize()
    {
        if (Handle != 0)
            return;

        int vert = CompileShader(ShaderType.VertexShader, _vertexSrc);
        int frag = CompileShader(ShaderType.FragmentShader, _fragmentSrc);

        Handle = GL.CreateProgram();
        GL.AttachShader(Handle, vert);
        GL.AttachShader(Handle, frag);
        GL.LinkProgram(Handle);

        GL.GetProgram(Handle, GetProgramParameterName.LinkStatus, out int status);
        if (status == 0)
        {
            string info = GL.GetProgramInfoLog(Handle);
            GL.DeleteProgram(Handle);
            Handle = 0;
            throw new InvalidOperationException($"Program link error: {info}");
        }

        GL.DetachShader(Handle, vert);
        GL.DetachShader(Handle, frag);
        GL.DeleteShader(vert);
        GL.DeleteShader(frag);
    }

    private static int CompileShader(ShaderType type, string src)
    {
        int id = GL.CreateShader(type);
        GL.ShaderSource(id, src);
        GL.CompileShader(id);
        GL.GetShader(id, ShaderParameter.CompileStatus, out int status);
        if (status == 0)
        {
            string info = GL.GetShaderInfoLog(id);
            GL.DeleteShader(id);
            throw new InvalidOperationException($"Shader compile error ({type}): {info}");
        }
        return id;
    }

    public void Use()
    {
        if (Handle == 0)
            throw new InvalidOperationException("Shader.Initialize() must be called after OpenGL context creation.");

        GL.UseProgram(Handle);
    }

    public int GetUniformLocation(string name)
    {
        if (Handle == 0)
            throw new InvalidOperationException("Shader.Initialize() must be called after OpenGL context creation.");

        return GL.GetUniformLocation(Handle, name);
    }

    public void Dispose()
    {
        if (Handle != 0)
        {
            GL.DeleteProgram(Handle);
            Handle = 0;
        }
    }
}
