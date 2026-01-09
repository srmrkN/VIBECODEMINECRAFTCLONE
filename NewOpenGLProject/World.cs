using System;
using System.Collections.Generic;
using OpenTK.Mathematics;

namespace NewOpenGLProject;

public class World : IDisposable
{
    private readonly Dictionary<(int, int, int), Chunk> _chunks = new();
    private readonly IRenderer _renderer;

    public World(IRenderer renderer)
    {
        _renderer = renderer;
        GenerateSimpleTerrain();
    }

    private void GenerateSimpleTerrain()
    {
        // Create a few chunks and fill with simple flat terrain
        for (int cx = 0; cx < 2; cx++)
        for (int cz = 0; cz < 2; cz++)
        for (int cy = 0; cy < 1; cy++)
        {
            var cp = new Vector3i(cx, cy, cz);
            var chunk = new Chunk(cp, _renderer);
            _chunks[(cp.X, cp.Y, cp.Z)] = chunk;

            // Fill ground: y = 0..5 as stone/dirt
            for (int x = 0; x < Chunk.Size; x++)
            for (int z = 0; z < Chunk.Size; z++)
            {
                for (int y = 0; y < 6; y++)
                {
                    var bx = cx * Chunk.Size + x;
                    var by = cy * Chunk.Size + y;
                    var bz = cz * Chunk.Size + z;
                    BlockType type = (y == 5) ? BlockType.Grass : BlockType.Dirt;
                    SetBlock(new Vector3i(bx, by, bz), type);
                }
            }
        }
    }

    public IEnumerable<Chunk> GetChunks() => _chunks.Values;

    public BlockType GetBlock(int x, int y, int z)
    {
        var cp = WorldToChunk(new Vector3i(x, y, z));
        if (!_chunks.TryGetValue((cp.X, cp.Y, cp.Z), out var chunk))
            return BlockType.Air;
        int lx = MathUtil.PositiveMod(x, Chunk.Size);
        int ly = MathUtil.PositiveMod(y, Chunk.Size);
        int lz = MathUtil.PositiveMod(z, Chunk.Size);
        return chunk.GetBlock(lx, ly, lz);
    }

    public void SetBlock(Vector3i pos, BlockType type)
    {
        var cp = WorldToChunk(pos);
        if (!_chunks.TryGetValue((cp.X, cp.Y, cp.Z), out var chunk))
        {
            chunk = new Chunk(cp, _renderer);
            _chunks[(cp.X, cp.Y, cp.Z)] = chunk;
        }

        int lx = MathUtil.PositiveMod(pos.X, Chunk.Size);
        int ly = MathUtil.PositiveMod(pos.Y, Chunk.Size);
        int lz = MathUtil.PositiveMod(pos.Z, Chunk.Size);
        chunk.SetBlock(lx, ly, lz, type);

        // Mark neighboring chunks dirty if modification is on the border so their meshes update
        // This keeps face visibility correct across chunk boundaries.
        void MarkNeighborIfPresent(int nx, int ny, int nz)
        {
            if (_chunks.TryGetValue((nx, ny, nz), out var neighbor)) neighbor.MarkDirty();
        }

        // X neighbors
        if (lx == 0) MarkNeighborIfPresent(cp.X - 1, cp.Y, cp.Z);
        else if (lx == Chunk.Size - 1) MarkNeighborIfPresent(cp.X + 1, cp.Y, cp.Z);

        // Y neighbors
        if (ly == 0) MarkNeighborIfPresent(cp.X, cp.Y - 1, cp.Z);
        else if (ly == Chunk.Size - 1) MarkNeighborIfPresent(cp.X, cp.Y + 1, cp.Z);

        // Z neighbors
        if (lz == 0) MarkNeighborIfPresent(cp.X, cp.Y, cp.Z - 1);
        else if (lz == Chunk.Size - 1) MarkNeighborIfPresent(cp.X, cp.Y, cp.Z + 1);
    }

    private static Vector3i WorldToChunk(Vector3i pos)
    {
        int cx = FloorDiv(pos.X, Chunk.Size);
        int cy = FloorDiv(pos.Y, Chunk.Size);
        int cz = FloorDiv(pos.Z, Chunk.Size);
        return new Vector3i(cx, cy, cz);
    }

    private static int FloorDiv(int a, int b)
    {
        int div = a / b;
        if ((a ^ b) < 0 && a % b != 0) div--;
        return div;
    }

    public void Dispose()
    {
        foreach (var c in _chunks.Values) c.Dispose();
        _chunks.Clear();
    }
}
