using System;
using System.Collections.Generic;

namespace NewOpenGLProject;

/// <summary>
/// Minimal block definition registry.
///
/// Goal: decouple block -> texture name mapping from rendering & world.
/// This enables adding textures by dropping files into Assets/Textures.
///
/// Convention: texture name defaults to BlockType name in lowercase.
/// Example: BlockType.Grass -> "grass" -> Assets/Textures/grass.png
/// </summary>
public sealed class BlockRegistry
{
    private readonly Dictionary<BlockType, string> _textureNameByBlock = new();

    public BlockRegistry()
    {
        foreach (BlockType b in Enum.GetValues<BlockType>())
        {
            if (b == BlockType.Air)
                continue;
            _textureNameByBlock[b] = b.ToString().ToLowerInvariant();
        }
    }

    public string GetTextureName(BlockType type)
    {
        if (type == BlockType.Air)
            return string.Empty;

        return _textureNameByBlock.TryGetValue(type, out var name) ? name : type.ToString().ToLowerInvariant();
    }

    public void SetTextureName(BlockType type, string textureName)
    {
        if (type == BlockType.Air)
            return;

        _textureNameByBlock[type] = textureName;
    }
}

