using OpenTK.Graphics.OpenGL4;

namespace NewOpenGLProject;

public sealed class Texture2D : IDisposable
{
    public int Handle { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }

    // IMPORTANT: No OpenGL calls in constructor. Call Initialize(...) after context creation.
    public Texture2D()
    {
    }

    public void Initialize(int width, int height, byte[] rgbaPixels, bool generateMipmaps = true)
    {
        if (Handle != 0)
            return;

        Width = width;
        Height = height;

        Handle = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, Handle);

        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba8, width, height, 0,
            PixelFormat.Rgba, PixelType.UnsignedByte, rgbaPixels);

        // Default sampling/wrap. Easy to adjust later.
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter,
            (int)(generateMipmaps ? TextureMinFilter.LinearMipmapLinear : TextureMinFilter.Linear));
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.Repeat);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.Repeat);

        if (generateMipmaps)
            GL.GenerateMipmap(GenerateMipmapTarget.Texture2D);

        GL.BindTexture(TextureTarget.Texture2D, 0);
    }

    public void Bind(TextureUnit unit)
    {
        if (Handle == 0)
            throw new InvalidOperationException("Texture2D.Initialize() must be called after OpenGL context creation.");

        GL.ActiveTexture(unit);
        GL.BindTexture(TextureTarget.Texture2D, Handle);
    }

    public void Dispose()
    {
        if (Handle != 0)
        {
            GL.DeleteTexture(Handle);
            Handle = 0;
        }
    }
}

