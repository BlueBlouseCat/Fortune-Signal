using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[Serializable]
public class ItemSpawnData
{
    public TileBase tile;
    public int wegith;
}

public class MapGenerator : MonoBehaviour
{
    private enum TerrainType
    {
        Ground,
        Water,
        Forest,
        Mountain,
    }

    public enum BorderTileMode
    {
        FollowMap,
        ForceGround,
        ForceWater,
    }

    public Tilemap groundTileMap;
    public Tilemap itemTileMap;

    public int width;
    public int height;

    public int seed;
    public bool useRandomSeed;

    public float lacunarity;

    [Range(0, 1f)]
    public float waterProbability;

    [Range(0, 1f)]
    public float forestThreshold = 0.65f;

    [Range(0, 1f)]
    public float mountainThreshold = 0.82f;

    public List<ItemSpawnData> itemSpawnDatas;

    // 移除孤岛Tile的次数
    public int removeSeparateTileNumberOfTimes;

    public List<TileBase> groundTiles = new List<TileBase>();
    public List<TileBase> waterTiles = new List<TileBase>();
    public List<TileBase> forestTiles = new List<TileBase>();
    public List<TileBase> mountainTiles = new List<TileBase>();

    public BorderTileMode borderTileMode;
    public TileBase borderGroundTile;
    public TileBase borderWaterTile;

    [Min(0)]
    public int borderConvergeWidth = 3;

    [Range(0, 1f)]
    public float borderConvergeStrength = 0.8f;

    private float[,] mapData; // Ture:ground，Flase:water

    public void GenerateMap()
    {
        if (itemSpawnDatas == null)
        {
            itemSpawnDatas = new List<ItemSpawnData>();
        }

        itemSpawnDatas.Sort((data1, data2) =>
        {
            return data1.wegith.CompareTo(data2.wegith);
        });
        GenerateMapData();
        // 地图处理
        for (int i = 0; i < removeSeparateTileNumberOfTimes; i++)
        {
            if (!RemoveSeparateTile()) // 如果本次操作什么都没有处理，则不进行循环
            {
                break;
            }

        }

        GenerateTileMap();
    }

    private void GenerateMapData()
    {
        // 对于种子的应用
        if (useRandomSeed) seed = Time.time.GetHashCode();
        UnityEngine.Random.InitState(seed);

        mapData = new float[width, height];

        float randomOffset = UnityEngine.Random.Range(-10000, 10000);

        float minValue = float.MaxValue;
        float maxValue = float.MinValue;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                float noiseValue = Mathf.PerlinNoise(x * lacunarity + randomOffset, y * lacunarity + randomOffset);
                mapData[x, y] = noiseValue;
                if (noiseValue < minValue) minValue = noiseValue;
                if (noiseValue > maxValue) maxValue = noiseValue;
            }
        }

        // 平滑到0~1
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                mapData[x, y] = Mathf.InverseLerp(minValue, maxValue, mapData[x, y]);
            }
        }
    }

    private bool RemoveSeparateTile()
    {
        bool res = false; // 是否是有效的操作
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                // 是地面且只有一个邻居也是地面
                if (IsGround(x, y) && GetFourNeighborsGroundCount(x, y) <= 1)
                {
                    mapData[x, y] = 0; // 设置为水
                    res = true;
                }
            }
        }
        return res;
    }

    private int GetFourNeighborsGroundCount(int x, int y)
    {
        int count = 0;
        // top
        if (IsInMapRange(x, y + 1) && IsGround(x, y + 1)) count += 1;
        // bottom
        if (IsInMapRange(x, y - 1) && IsGround(x, y - 1)) count += 1;
        // left
        if (IsInMapRange(x - 1, y) && IsGround(x - 1, y)) count += 1;
        // right
        if (IsInMapRange(x + 1, y) && IsGround(x + 1, y)) count += 1;
        return count;
    }

    private int GetEigthNeighborsGroundCount(int x, int y)
    {
        int count = 0;
        // top
        if (IsInMapRange(x, y + 1) && IsGround(x, y + 1)) count += 1;
        // bottom
        if (IsInMapRange(x, y - 1) && IsGround(x, y - 1)) count += 1;
        // left
        if (IsInMapRange(x - 1, y) && IsGround(x - 1, y)) count += 1;
        // right
        if (IsInMapRange(x + 1, y) && IsGround(x + 1, y)) count += 1;

        // left top
        if (IsInMapRange(x - 1, y + 1) && IsGround(x - 1, y + 1)) count += 1;
        // right top
        if (IsInMapRange(x + 1, y + 1) && IsGround(x + 1, y + 1)) count += 1;
        // left bottom
        if (IsInMapRange(x - 1, y - 1) && IsGround(x - 1, y - 1)) count += 1;
        // right bottom
        if (IsInMapRange(x + 1, y - 1) && IsGround(x + 1, y - 1)) count += 1;
        return count;
    }


    private void GenerateTileMap()
    {
        CleanTileMap();

        // 地面
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                TileBase tile = ResolveTerrainTile(x, y);

                // 最外围一圈支持强制覆盖；若相关Tile未配置则回退到原算法结果。
                if (TryGetBorderOverrideTile(x, y, out TileBase borderOverrideTile))
                {
                    tile = borderOverrideTile;
                }

                groundTileMap.SetTile(new Vector3Int(x, y), tile);
            }
        }

        // 物品
        int weightTotal = 0;
        for (int i = 0; i < itemSpawnDatas.Count; i++)
        {
            weightTotal += itemSpawnDatas[i].wegith;
        }

        if (itemTileMap && itemSpawnDatas.Count > 0 && weightTotal > 0)
        {
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (IsGround(x, y) && GetEigthNeighborsGroundCount(x, y) == 8) // 只有地面可以生成物品
                    {
                        float randValue = UnityEngine.Random.Range(1, weightTotal + 1);
                        float temp = 0;

                        for (int i = 0; i < itemSpawnDatas.Count; i++)
                        {
                            temp += itemSpawnDatas[i].wegith;
                            if (randValue < temp)
                            {
                                // 命中
                                if (itemSpawnDatas[i].tile)
                                {
                                    itemTileMap.SetTile(new Vector3Int(x, y), itemSpawnDatas[i].tile);
                                }
                                break;
                            }
                        }
                    }
                }
            }
        }
    }


    public bool IsInMapRange(int x, int y)
    {
        return x >= 0 && x < width && y >= 0 && y < height;
    }

    public bool IsGround(int x, int y)
    {
        return GetEffectiveNoise(x, y) > waterProbability;
    }

    private TileBase ResolveTerrainTile(int x, int y)
    {
        TerrainType terrainType = ResolveTerrainType(x, y);
        return GetRandomTerrainTile(terrainType);
    }

    private TerrainType ResolveTerrainType(int x, int y)
    {
        float noise = GetEffectiveNoise(x, y);

        if (noise <= waterProbability)
        {
            return TerrainType.Water;
        }

        // 阈值越大占比越高：将阈值映射为地面区间内的动态分界值。
        float mountainCutoff = Mathf.Lerp(1f, waterProbability, Mathf.Clamp01(mountainThreshold));
        float forestCutoff = Mathf.Lerp(1f, waterProbability, Mathf.Clamp01(forestThreshold));

        if (noise >= mountainCutoff)
        {
            return TerrainType.Mountain;
        }

        if (noise >= forestCutoff)
        {
            return TerrainType.Forest;
        }

        return TerrainType.Ground;
    }

    private TileBase GetRandomTerrainTile(TerrainType terrainType)
    {
        List<TileBase> tilePool = GetTerrainTilePool(terrainType);
        return GetRandomValidTileFromPool(tilePool);
    }

    private List<TileBase> GetTerrainTilePool(TerrainType terrainType)
    {
        if (terrainType == TerrainType.Ground) return groundTiles;
        if (terrainType == TerrainType.Water) return waterTiles;
        if (terrainType == TerrainType.Forest) return forestTiles;
        if (terrainType == TerrainType.Mountain) return mountainTiles;
        return null;
    }

    private TileBase GetRandomValidTileFromPool(List<TileBase> tilePool)
    {
        if (tilePool == null || tilePool.Count == 0)
        {
            return null;
        }

        int startIndex = UnityEngine.Random.Range(0, tilePool.Count);
        for (int i = 0; i < tilePool.Count; i++)
        {
            TileBase tile = tilePool[(startIndex + i) % tilePool.Count];
            if (tile)
            {
                return tile;
            }
        }

        return null;
    }

    private float GetEffectiveNoise(int x, int y)
    {
        float noise = mapData[x, y];

        if (borderTileMode == BorderTileMode.FollowMap)
        {
            return noise;
        }

        if (borderConvergeWidth <= 0 || borderConvergeStrength <= 0f)
        {
            return noise;
        }

        int distanceToEdge = Mathf.Min(Mathf.Min(x, width - 1 - x), Mathf.Min(y, height - 1 - y));
        float edgeFactor = 1f - Mathf.Clamp01((float)distanceToEdge / borderConvergeWidth);
        float convergeFactor = edgeFactor * Mathf.Clamp01(borderConvergeStrength);

        if (borderTileMode == BorderTileMode.ForceGround)
        {
            return Mathf.Lerp(noise, 1f, convergeFactor);
        }

        if (borderTileMode == BorderTileMode.ForceWater)
        {
            return Mathf.Lerp(noise, 0f, convergeFactor);
        }

        return noise;
    }

    private bool IsBorderCell(int x, int y)
    {
        return x == 0 || y == 0 || x == width - 1 || y == height - 1;
    }

    private bool TryGetBorderOverrideTile(int x, int y, out TileBase tile)
    {
        tile = null;
        if (!IsBorderCell(x, y)) return false;

        if (borderTileMode == BorderTileMode.ForceGround)
        {
            tile = borderGroundTile ? borderGroundTile : GetRandomTerrainTile(TerrainType.Ground);
            return tile != null;
        }

        if (borderTileMode == BorderTileMode.ForceWater)
        {
            tile = borderWaterTile ? borderWaterTile : GetRandomTerrainTile(TerrainType.Water);
            return tile != null;
        }

        return false;
    }


    public void CleanTileMap()
    {
        if (groundTileMap)
        {
            groundTileMap.ClearAllTiles();
        }

        if (itemTileMap)
        {
            itemTileMap.ClearAllTiles();
        }
    }

}
