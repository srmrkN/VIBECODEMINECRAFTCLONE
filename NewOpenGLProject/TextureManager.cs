using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace NewOpenGLProject;

/// <summary>
/// Loads 2D textures from disk and keeps them by name.
///
/// Design:
/// - Scans Assets/Textures for supported image files.
/// - Texture names are file names without extension (e.g. grass.png -> "grass").
/// - No OpenGL calls until Initialize() is called (after the GL context exists).
/// </summary>
public sealed class TextureManager : IDisposable
{
    private readonly string _texturesFolder;
    private readonly Dictionary<string, Texture2D> _textures = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, Texture2D> Textures => _textures;

    public TextureManager(string texturesFolder)
    {
        _texturesFolder = texturesFolder;
    }

    public void Initialize()
    {
        Directory.CreateDirectory(_texturesFolder);

        foreach (var file in Directory.EnumerateFiles(_texturesFolder))
        {
            string ext = Path.GetExtension(file).ToLowerInvariant();
            if (ext is not (".png" or ".jpg" or ".jpeg" or ".bmp"))
                continue;

            string name = Path.GetFileNameWithoutExtension(file);
            if (_textures.ContainsKey(name))
                continue;

            var texture = LoadTextureFromFile(file);
            _textures.Add(name, texture);
        }
    }

    public bool TryGet(string name, out Texture2D? texture) => _textures.TryGetValue(name, out texture);

    public Texture2D GetRequired(string name)
    {
        if (!_textures.TryGetValue(name, out var tex))
            throw new FileNotFoundException($"Texture not found: '{name}'. Place '{name}.png' in '{_texturesFolder}'.");
        return tex;
    }

    private static Texture2D LoadTextureFromFile(string file)
    {
        // System.Drawing is already referenced by the project.
        // We load the image and convert it to RGBA8.

        using var bmp = new Bitmap(file);
        // Ensure 32bpp ARGB and then swizzle to RGBA.
        using var converted = new Bitmap(bmp.Width, bmp.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(converted))
            g.DrawImageUnscaled(bmp, 0, 0);

        var rect = new Rectangle(0, 0, converted.Width, converted.Height);
        var data = converted.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            int byteCount = data.Stride * data.Height;
            byte[] pixels = new byte[byteCount];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, pixels, 0, byteCount);

            // Convert BGRA -> RGBA in-place
            for (int i = 0; i < pixels.Length; i += 4)
            {
                byte b = pixels[i + 0];
                byte g2 = pixels[i + 1];
                byte r = pixels[i + 2];
                byte a = pixels[i + 3];
                pixels[i + 0] = r;
                pixels[i + 1] = g2;
                pixels[i + 2] = b;
                pixels[i + 3] = a;
            }

            var tex = new Texture2D();
            tex.Initialize(converted.Width, converted.Height, pixels, generateMipmaps: true);
            return tex;
        }
        finally
        {
            converted.UnlockBits(data);
        }
    }

    public void Dispose()
    {
        foreach (var t in _textures.Values)
            t.Dispose();
        _textures.Clear();
    }
}

