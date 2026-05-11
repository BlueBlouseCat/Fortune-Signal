using UnityEngine;
using UnityEngine.Tilemaps;


public enum TerrainType
{
    Mountain,
    Grass,
    River,
    Forest,
}

[CreateAssetMenu(menuName = "Tiles/TerrainTile")]
public class TerrainTile : Tile
{
    [SerializeField] private TerrainType m_terrainType;

    public TerrainType terrainType => m_terrainType;
}