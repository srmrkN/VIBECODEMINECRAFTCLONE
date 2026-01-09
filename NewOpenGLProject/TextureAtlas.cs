using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using OpenTK.Mathematics;

namespace NewOpenGLProject;

public readonly record struct AtlasUvRect(Vector2 Min, Vector2 Max)
{
    public Vector2 Size => Max - Min;

    public Vector2 Lerp(float u01, float v01)
        => new Vector2(MathHelper.Lerp(Min.X, Max.X, u01), MathHelper.Lerp(Min.Y, Max.Y, v01));
}

/// <summary>
/// Texture atlas built from square PNG files.
///
/// Bleeding prevention:
/// - Adds per-tile padding ("extrude") in pixels around each tile.
/// - Duplicates border pixels into the padding area.
/// - Returns UV rect for the *inner* tile area and applies a half-texel inset.
/// </summary>
public sealed class TextureAtlas : IDisposable
{
    private readonly string _texturesFolder;
    private readonly Dictionary<string, AtlasUvRect> _uvByName = new(StringComparer.OrdinalIgnoreCase);

    public Texture2D Texture { get; } = new();
    public IReadOnlyDictionary<string, AtlasUvRect> UvByName => _uvByName;

    public int TileSize { get; private set; }
    public int AtlasWidth { get; private set; }
    public int AtlasHeight { get; private set; }

    /// <summary>
    /// How many pixels of padding to add on each side of a tile.
    /// 2 is a good default for mipmaps.
    /// </summary>
    public int PaddingPixels { get; init; } = 2;

    public TextureAtlas(string texturesFolder)
    {
        _texturesFolder = texturesFolder;
    }

    public bool TryGetUv(string name, out AtlasUvRect rect) => _uvByName.TryGetValue(name, out rect);

    public AtlasUvRect GetRequiredUv(string name)
    {
        if (!_uvByName.TryGetValue(name, out var rect))
            throw new FileNotFoundException($"Atlas UV not found for '{name}'. Place '{name}.png' in '{_texturesFolder}'.");
        return rect;
    }

    public void BuildAndUpload()
    {
        Directory.CreateDirectory(_texturesFolder);

        var pngFiles = new List<string>();
        foreach (var file in Directory.EnumerateFiles(_texturesFolder, "*.png", SearchOption.TopDirectoryOnly))
            pngFiles.Add(file);

        if (pngFiles.Count == 0)
            throw new InvalidOperationException($"No .png files found in '{_texturesFolder}'. Add textures like 'grass.png'.");

        var tiles = new List<(string name, int size, byte[] rgba)>();
        int? commonSize = null;

        foreach (var file in pngFiles)
        {
            string name = Path.GetFileNameWithoutExtension(file);
            var (w, h, rgba) = LoadRgba(file);

            if (w != h)
                throw new InvalidOperationException($"Texture '{file}' must be square, got {w}x{h}.");

            commonSize ??= w;
            if (w != commonSize.Value)
                throw new InvalidOperationException($"All atlas textures must have the same size. '{file}' is {w}x{h}, expected {commonSize}x{commonSize}.");

            tiles.Add((name, w, rgba));
        }

        TileSize = commonSize!.Value;

        int pad = Math.Clamp(PaddingPixels, 0, 64);
        int cellSize = TileSize + pad * 2;

        int count = tiles.Count;
        int cols = (int)Math.Ceiling(Math.Sqrt(count));
        int rows = (int)Math.Ceiling(count / (double)cols);

        AtlasWidth = cols * cellSize;
        AtlasHeight = rows * cellSize;

        var atlasPixels = new byte[AtlasWidth * AtlasHeight * 4];
        Array.Fill(atlasPixels, (byte)0);

        _uvByName.Clear();

        for (int i = 0; i < tiles.Count; i++)
        {
            int col = i % cols;
            int row = i / cols;

            int cellX = col * cellSize;
            int cellY = row * cellSize;

            // Inner tile destination (offset by pad)
            int dstX = cellX + pad;
            int dstY = cellY + pad;

            Blit(atlasPixels, AtlasWidth, tiles[i].rgba, TileSize, TileSize, dstX, dstY);

            if (pad > 0)
                ExtrudePadding(atlasPixels, AtlasWidth, dstX, dstY, TileSize, TileSize, pad);

            // UV rect for the inner tile area. Add half-texel inset to stay within the tile.
            // This helps even with magnification/minification and reduces precision edge hits.
            float halfU = 0.5f / AtlasWidth;
            float halfV = 0.5f / AtlasHeight;

            float u0 = (dstX / (float)AtlasWidth) + halfU;
            float v0 = (dstY / (float)AtlasHeight) + halfV;
            float u1 = ((dstX + TileSize) / (float)AtlasWidth) - halfU;
            float v1 = ((dstY + TileSize) / (float)AtlasHeight) - halfV;

            _uvByName[tiles[i].name] = new AtlasUvRect(new Vector2(u0, v0), new Vector2(u1, v1));
        }

        Texture.Initialize(AtlasWidth, AtlasHeight, atlasPixels, generateMipmaps: true);
    }

    private static void Blit(byte[] dstRgba, int dstW, byte[] srcRgba, int srcW, int srcH, int dstX, int dstY)
    {
        for (int y = 0; y < srcH; y++)
        {
            int dstRow = dstY + y;
            int srcRow = y;

            int dstOffset = (dstRow * dstW + dstX) * 4;
            int srcOffset = (srcRow * srcW) * 4;

            Buffer.BlockCopy(srcRgba, srcOffset, dstRgba, dstOffset, srcW * 4);
        }
    }

    private static void ExtrudePadding(byte[] dstRgba, int dstW, int tileX, int tileY, int tileW, int tileH, int pad)
    {
        // Duplicate edge pixels into the padding area.
        // Corners: replicate nearest corner pixel.

        // Left/right columns
        for (int y = 0; y < tileH; y++)
        {
            int srcRow = tileY + y;

            int leftSrc = (srcRow * dstW + tileX) * 4;
            int rightSrc = (srcRow * dstW + (tileX + tileW - 1)) * 4;

            for (int p = 1; p <= pad; p++)
            {
                int leftDst = (srcRow * dstW + (tileX - p)) * 4;
                int rightDst = (srcRow * dstW + (tileX + tileW - 1 + p)) * 4;

                Buffer.BlockCopy(dstRgba, leftSrc, dstRgba, leftDst, 4);
                Buffer.BlockCopy(dstRgba, rightSrc, dstRgba, rightDst, 4);
            }
        }

        // Top/bottom rows (including already-padded left/right so we fill full width)
        int fullW = tileW + pad * 2;
        for (int x = 0; x < fullW; x++)
        {
            int srcX = (tileX - pad) + x;

            int topSrc = ((tileY) * dstW + srcX) * 4;
            int bottomSrc = ((tileY + tileH - 1) * dstW + srcX) * 4;

            for (int p = 1; p <= pad; p++)
            {
                int topDst = ((tileY - p) * dstW + srcX) * 4;
                int bottomDst = ((tileY + tileH - 1 + p) * dstW + srcX) * 4;

                Buffer.BlockCopy(dstRgba, topSrc, dstRgba, topDst, 4);
                Buffer.BlockCopy(dstRgba, bottomSrc, dstRgba, bottomDst, 4);
            }
        }
    }

    private static (int width, int height, byte[] rgba) LoadRgba(string file)
    {
        using var bmp = new Bitmap(file);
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

            // BGRA -> RGBA
            for (int i = 0; i < pixels.Length; i += 4)
                (pixels[i + 0], pixels[i + 2]) = (pixels[i + 2], pixels[i + 0]);

            if (data.Stride == converted.Width * 4)
                return (converted.Width, converted.Height, pixels);

            var tight = new byte[converted.Width * converted.Height * 4];
            for (int y = 0; y < converted.Height; y++)
                Buffer.BlockCopy(pixels, y * data.Stride, tight, y * converted.Width * 4, converted.Width * 4);

            return (converted.Width, converted.Height, tight);
        }
        finally
        {
            converted.UnlockBits(data);
        }
    }

    public void Dispose()
    {
        Texture.Dispose();
        _uvByName.Clear();
    }
}
