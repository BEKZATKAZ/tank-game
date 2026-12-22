using NaughtyAttributes;
using System;
using System.Collections.Generic;
using Tanks.Shared.Generation.Mazes;
using Tanks.Utils;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Tilemaps;
using VContainer;

namespace Tanks.Shared.Generation
{
    public struct TilemapGenerated
    {
        public TilemapGenerationSettings Settings;
        public int2 Resolution;
        public Bounds Bounds;
        public Tilemap WallTilemap;
    }

    [RequireComponent(typeof(Tilemap), typeof(Grid), typeof(TilemapCollider2D))]
    public sealed class TilemapSpawner : MonoBehaviour
    {
        [SerializeField, Required] private TilemapThemeConfig _config;
        [SerializeField, Required] private SpriteRenderer _backgroundRenderer;

        [Inject] private readonly IMazeGenerator _mazeGenerator;
        [Inject] private readonly ITilemapGenerator _tilemapGenerator;

        private readonly Dictionary<DirectionFlags, Tile> _cachedTileAssets = new();
        private MaterialPropertyBlock _backgroundProperties;

        public Tilemap Tilemap { get; private set; }

        public TemporaryArrayResult<GeneratedTile> Spawn(
            TilemapGenerationSettings settings, int2 originalResolution,
            out Bounds bounds, out int2 finalResolution)
        {
            finalResolution = AddSizeVariation(settings.Seed, originalResolution);

            using var cells = _mazeGenerator.Generate(settings.Seed, finalResolution);
            var tiles = _tilemapGenerator.Generate(cells.Value, settings, finalResolution);

            // Should end at the very top right corner
            // Not at the very last tile origin
            int2 gridResolution = finalResolution * (settings.WallWidth * 2);
            gridResolution += settings.WallWidth;

            float3 size = new float3(gridResolution.x, gridResolution.y, 0);
            float3 center = size * 0.5f;

            FillBackground(center, size);
            FillForeground(tiles.Value.AsSpan());
            GetComponent<TilemapCollider2D>().ProcessTilemapChanges();

            bounds = new Bounds(center, size + math.forward());
            return tiles;
        }

        public void Clear(TilemapGenerationSettings settings, int2 resolution)
        {
            _backgroundRenderer.sprite = null;

            int2 gridResolution = resolution * (settings.WallWidth * 2);
            gridResolution += settings.WallWidth;

            for (int y = 0; y < gridResolution.y; y++)
            {
                for (int x = 0; x < gridResolution.x; x++)
                {
                    // Foreground
                    Tilemap.SetTile(new Vector3Int(x, y), null);

                    // Background
                    Tilemap.SetTile(new Vector3Int(x, y, -1), null);
                }
            }
        }

        private int2 AddSizeVariation(uint seed, int2 resolution)
        {
            if (resolution.x <= 2 || resolution.y <= 2) return resolution;
            var random = Unity.Mathematics.Random.CreateFromIndex(seed ^ (uint.MaxValue - 1));

            if (random.NextFloat() >= 0.65f) return resolution;
            bool stripColumns = random.NextBool();

            ref int targetSize = ref stripColumns ? ref resolution.x : ref resolution.y;
            ref int oppositeSize = ref stripColumns ? ref resolution.y : ref resolution.x;

            int toStrip = random.NextInt(1, targetSize - 1);
            targetSize -= toStrip;

            int strippedCellCount = oppositeSize * toStrip;
            int addedCellCount = 0;

            while (addedCellCount <= strippedCellCount - targetSize)
            {
                oppositeSize++;
                addedCellCount += targetSize;
            }

            return resolution;
        }

        private void FillBackground(float3 center, float3 size)
        {
            TileSprite sprite = _config.GetBackground();
            if (sprite is null || sprite.Sprite == false) return;

            _backgroundRenderer.transform.position = center;
            _backgroundRenderer.sprite = sprite.Sprite;
            _backgroundRenderer.color = sprite.Tint;
            _backgroundRenderer.drawMode = SpriteDrawMode.Tiled;
            _backgroundRenderer.tileMode = SpriteTileMode.Continuous;
            _backgroundRenderer.size = new Vector2(size.x, size.y);

            Vector2 spriteSize = sprite.Sprite.rect.size / sprite.Sprite.pixelsPerUnit;

            _backgroundProperties ??= new MaterialPropertyBlock();
            _backgroundRenderer.GetPropertyBlock(_backgroundProperties);
            _backgroundProperties.SetVector("_BackgroundDimensions",
                new Vector4(size.x, size.y, spriteSize.x, spriteSize.y));

            _backgroundRenderer.SetPropertyBlock(_backgroundProperties);
        }

        private void FillForeground(Span<GeneratedTile> tiles)
        {
            foreach (ref GeneratedTile tile in tiles)
            {
                if (_cachedTileAssets.TryGetValue(tile.Directions, out Tile unityTile) == false)
                {
                    TileSprite sprite = _config.GetTileSpriteFromDirections(tile.Directions);
                    unityTile = ScriptableObject.CreateInstance<Tile>();
                    unityTile.sprite = sprite.Sprite;
                    unityTile.color = sprite.Tint;
                }

                Vector3Int position = new Vector3Int(tile.Position.x, tile.Position.y);
                Tilemap.SetTile(position, unityTile);
            }
        }

        private void Awake()
        {
            Tilemap = GetComponent<Tilemap>();
        }

        private void Start()
        {
            if (TryGetComponent(out TilemapRenderer renderer) == false) return;
            renderer.chunkSize = new Vector3Int(64, 64, 64);
        }

        private void OnDestroy()
        {
            foreach (Tile tile in _cachedTileAssets.Values) Destroy(tile);
            _cachedTileAssets.Clear();
        }
    }
}
