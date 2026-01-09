using System;
using System.Collections.Generic;
using OpenTK.Mathematics;

namespace NewOpenGLProject;

public class Chunk : IDisposable
{
    public const int Size = 16;
    public readonly Vector3i ChunkPosition; // chunk coords

    private readonly BlockType[,,] _blocks = new BlockType[Size, Size, Size];
    private Mesh? _mesh;
    private readonly IRenderer _renderer;
    public bool IsDirty { get; private set; } = true;

    public Chunk(Vector3i chunkPosition, IRenderer renderer)
    {
        ChunkPosition = chunkPosition;
        _renderer = renderer;
    }

    public BlockType GetBlock(int x, int y, int z)
    {
        if (x < 0 || x >= Size || y < 0 || y >= Size || z < 0 || z >= Size)
            return BlockType.Air;
        return _blocks[x, y, z];
    }

    public void SetBlock(int x, int y, int z, BlockType type)
    {
        if (x < 0 || x >= Size || y < 0 || y >= Size || z < 0 || z >= Size)
            return;
        _blocks[x, y, z] = type;
        IsDirty = true;
    }

    // Allow external systems to mark this chunk dirty so its mesh is rebuilt on next render pass.
    public void MarkDirty() => IsDirty = true;

    public Vector3 WorldOrigin => new Vector3(ChunkPosition.X * Size, ChunkPosition.Y * Size, ChunkPosition.Z * Size);

    public void RebuildMeshIfNeeded(
        Func<int, int, int, BlockType> worldGetBlock,
        Func<BlockType, AtlasUvRect> getUvForBlock)
    {
        if (!IsDirty) return;
        IsDirty = false;

        var verts = new List<float>(); // pos(3), normal(3), color(3), uv(2)
        var indices = new List<uint>();

        uint idx = 0;

        for (int x = 0; x < Size; x++)
        for (int y = 0; y < Size; y++)
        for (int z = 0; z < Size; z++)
        {
            var type = _blocks[x, y, z];
            if (type == BlockType.Air) continue;

            var uvRect = getUvForBlock(type);

            int wx = ChunkPosition.X * Size + x;
            int wy = ChunkPosition.Y * Size + y;
            int wz = ChunkPosition.Z * Size + z;

            // Check six faces
            foreach (var face in Faces.FACE_DEFS)
            {
                int nx = wx + face.Normal.X;
                int ny = wy + face.Normal.Y;
                int nz = wz + face.Normal.Z;
                var neighbor = worldGetBlock(nx, ny, nz);
                if (neighbor != BlockType.Air) continue; // not visible

                Vector3 color = Material.ColorOf(type);

                // Add four verts (with face-local UVs)
                for (int i = 0; i < 4; i++)
                {
                    var corner = face.Corners[i];
                    var p = new Vector3(wx + corner.X, wy + corner.Y, wz + corner.Z);

                    // Quad UVs in 0..1 (per-face)
                    float u01 = (i == 0 || i == 3) ? 0f : 1f;
                    float v01 = (i == 0 || i == 1) ? 0f : 1f;

                    // Map to atlas rect.
                    float u = MathHelper.Lerp(uvRect.Min.X, uvRect.Max.X, u01);
                    float v = MathHelper.Lerp(uvRect.Min.Y, uvRect.Max.Y, v01);

                    verts.Add(p.X);
                    verts.Add(p.Y);
                    verts.Add(p.Z);
                    verts.Add(face.Normal.X);
                    verts.Add(face.Normal.Y);
                    verts.Add(face.Normal.Z);
                    verts.Add(color.X);
                    verts.Add(color.Y);
                    verts.Add(color.Z);
                    verts.Add(u);
                    verts.Add(v);
                }

                // two triangles
                indices.Add(idx);
                indices.Add(idx + 1);
                indices.Add(idx + 2);
                indices.Add(idx + 2);
                indices.Add(idx + 3);
                indices.Add(idx);
                idx += 4;
            }
        }

        // Dispose old mesh
        _mesh?.Dispose();
        if (indices.Count == 0)
        {
            _mesh = null;
            return;
        }

        _mesh = _renderer.CreateMesh(verts.ToArray(), indices.ToArray());
    }

    public void Render() => _mesh?.Draw();

    public void Dispose() => _mesh?.Dispose();
}

static class Faces
{
    public struct FaceDef
    {
        public Vector3i Normal;
        public Vector3[] Corners; // 4 corners in CCW order
        public FaceDef(Vector3i n, Vector3[] c) { Normal = n; Corners = c; }
    }

    public static readonly FaceDef[] FACE_DEFS = new FaceDef[]
    {
        // +X
        new FaceDef(new Vector3i(1,0,0), new []{ new Vector3(1,0,0), new Vector3(1,1,0), new Vector3(1,1,1), new Vector3(1,0,1) }),
        // -X
        new FaceDef(new Vector3i(-1,0,0), new []{ new Vector3(0,0,1), new Vector3(0,1,1), new Vector3(0,1,0), new Vector3(0,0,0) }),
        // +Y
        new FaceDef(new Vector3i(0,1,0), new []{ new Vector3(0,1,1), new Vector3(1,1,1), new Vector3(1,1,0), new Vector3(0,1,0) }),
        // -Y
        new FaceDef(new Vector3i(0,-1,0), new []{ new Vector3(0,0,0), new Vector3(1,0,0), new Vector3(1,0,1), new Vector3(0,0,1) }),
        // +Z
        new FaceDef(new Vector3i(0,0,1), new []{ new Vector3(1,0,1), new Vector3(1,1,1), new Vector3(0,1,1), new Vector3(0,0,1) }),
        // -Z
        new FaceDef(new Vector3i(0,0,-1), new []{ new Vector3(0,0,0), new Vector3(0,1,0), new Vector3(1,1,0), new Vector3(1,0,0) }),
    };
}
