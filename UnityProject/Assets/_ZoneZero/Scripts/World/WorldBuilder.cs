using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZoneZero
{
    /// <summary>Builds the battle-royale island at runtime: rolling terrain from
    /// layered Perlin noise, grass/dirt splatting, then scatters the modular
    /// building kit, trees, rocks, fences and cover props. Deterministic seed
    /// so every device sees the same map.</summary>
    public class WorldBuilder : MonoBehaviour
    {
        private Terrain _terrain;
        private readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();

        public GameObject Build()
        {
            var rng = new System.Random(424242);
            int size = GameConfig.MapSize;

            // ------------------------------------------------------------ terrain
            var data = new TerrainData
            {
                heightmapResolution = GameConfig.TerrainResolution,
                size = new Vector3(size, GameConfig.TerrainHeightScale, size),
            };

            float[,] heights = new float[GameConfig.TerrainResolution, GameConfig.TerrainResolution];
            for (int y = 0; y < GameConfig.TerrainResolution; y++)
            {
                for (int x = 0; x < GameConfig.TerrainResolution; x++)
                {
                    float u = x / (float)(GameConfig.TerrainResolution - 1);
                    float v = y / (float)(GameConfig.TerrainResolution - 1);
                    float h = Perlin(u * 5f, v * 5f, 0) * 0.75f
                            + Perlin(u * 13f, v * 13f, 1) * 0.2f
                            + Perlin(u * 31f, v * 31f, 2) * 0.05f;
                    // flatten the middle (main landing area) and the border ring
                    float edge = Mathf.InverseLerp(0.12f, 0.02f, Mathf.Min(u, v, 1 - u, 1 - v));
                    float center = Mathf.InverseLerp(0.25f, 0.6f, Mathf.Abs(u - 0.5f) + Mathf.Abs(v - 0.5f));
                    heights[y, x] = Mathf.Clamp01(h * 0.55f * (0.35f + center) * (1f - edge * 0.9f));
                }
            }
            data.SetHeights(0, 0, heights);

            data.terrainLayers = new[]
            {
                MakeLayer("ground_grass", 40f),
                MakeLayer("ground_dirt", 55f),
            };
            int res = GameConfig.TerrainResolution;
            splats = new float[res, res, 2];
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                {
                    float h = heights[y, x];
                    float dirt = Mathf.Clamp01((h - 0.28f) * 3f);
                    splats[y, x, 0] = 1f - dirt;
                    splats[y, x, 1] = dirt;
                }
            data.SetAlphamaps(0, 0, splats);

            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terrain_BR";
            _terrain = go.GetComponent<Terrain>();
            _terrain.heightmapPixelError = 5;
            _terrain.basemapDistance = 400f;
            var terrainMat = Resources.Load<Material>("Materials/Mat_Terrain");
            if (terrainMat != null) _terrain.materialTemplate = terrainMat;
            go.isStatic = true;

            Scatter(rng);
            return go;
        }

        private static float Perlin(float x, float y, int seedOffset)
        {
            return Mathf.PerlinNoise(x + seedOffset * 17.31f, y + seedOffset * 11.17f);
        }

        private static TerrainLayer MakeLayer(string texName, float tileSize)
        {
            var layer = ScriptableObject.CreateInstance<TerrainLayer>();
            layer.diffuseTexture = Resources.Load<Texture2D>("Textures/" + texName + "_albedo");
            layer.normalMapTexture = Resources.Load<Texture2D>("Textures/" + texName + "_normal");
            layer.maskMapTexture = Resources.Load<Texture2D>("Textures/" + texName + "_mask");
            layer.tileSize = new Vector2(tileSize, tileSize);
            layer.diffuseTexture.wrapMode = TextureWrapMode.Repeat;
            return layer;
        }

        // ------------------------------------------------------------------ scatter
        private static readonly (string prefab, int count, float scaleVar)[] ScatterTable =
        {
            ("Tree_Pine", 220, 0.35f),
            ("Tree_Oak", 140, 0.3f),
            ("Rock", 160, 0.4f),
            ("Fence", 60, 0f),
            ("Prop_Crate", 120, 0.15f),
            ("Prop_Barrel", 90, 0.1f),
            ("Grass_Patch", 260, 0.5f),
            ("Bld_Wall", 90, 0f),
            ("Bld_Roof", 25, 0f),
            ("Bld_Tower", 10, 0f),
        };

        private void Scatter(System.Random rng)
        {
            foreach (var (prefabName, count, scaleVar) in ScatterTable)
            {
                var pf = Prefab(prefabName);
                if (pf == null) continue;
                for (int i = 0; i < count; i++)
                {
                    var pos = RandomGroundPoint(rng);
                    float y = GroundHeight(pos);
                    pos.y = y - 0.05f;
                    var inst = Instantiate(pf, pos, Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f), transform);
                    if (scaleVar > 0f)
                    {
                        float s = 1f + (float)(rng.NextDouble() - 0.5) * 2f * scaleVar;
                        inst.transform.localScale = Vector3.one * s;
                    }
                    inst.isStatic = true;
                }
            }
        }

        private GameObject Prefab(string name)
        {
            if (!_prefabs.TryGetValue(name, out var pf))
            {
                pf = Resources.Load<GameObject>("Prefabs/" + name);
                _prefabs[name] = pf;
            }
            return pf;
        }

        // ------------------------------------------------------------------ helpers
        public Vector3 RandomGroundPoint(System.Random rng)
        {
            int margin = 25;
            float x = margin + (float)rng.NextDouble() * (GameConfig.MapSize - margin * 2);
            float z = margin + (float)rng.NextDouble() * (GameConfig.MapSize - margin * 2);
            return new Vector3(x, 0f, z);
        }

        public float GroundHeight(Vector3 pos)
        {
            if (_terrain == null) return 0f;
            return _terrain.SampleHeight(pos) + _terrain.transform.position.y;
        }

        public void SpawnJeeps(int count)
        {
            var pf = Prefab("Jeep");
            if (pf == null) return;
            var rng = new System.Random(777);
            for (int i = 0; i < count; i++)
            {
                var pos = RandomGroundPoint(rng);
                pos.y = GroundHeight(pos) + 0.6f;
                Instantiate(pf, pos, Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f));
            }
        }
    }
}
