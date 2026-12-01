using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generates terrain for the <see cref="HexGrid"/> from Perlin noise, then rolls each tile's
/// resources from its <see cref="TerrainType"/> range.
///
/// Noise height (0..1) is matched against <see cref="Biomes"/> in order: the first biome whose
/// Height is >= the noise value wins. Widen the Field/Forest bands to make them more common.
/// Cells marked Locked on the grid are never overwritten, so hand-balanced tiles survive a regenerate.
/// </summary>
public class MapGenerator : MonoBehaviour
{
    public HexGrid hexGrid;

    [Tooltip("Only used when there is no HexGrid; otherwise the grid's size is used.")]
    public int Width = 256;
    [Tooltip("Only used when there is no HexGrid; otherwise the grid's size is used.")]
    public int Height = 256;
    [Tooltip("The scale of the noise map. Higher = larger, smoother regions. Must be greater than 0.")]
    public float NoiseScale = 4f;
    [Tooltip("The number of layers of noise to generate. More layers means more detail in the noise map.")]
    public int Octaves = 3;
    [Range(0, 1)]
    [Tooltip("The change in amplitude between octaves. The amplitude of each octave is multiplied by this value.")]
    public float Persistance = 0.5f;
    [Tooltip("The change in frequency between octaves. The frequency of each octave is multiplied by this value.")]
    public float Lacunarity = 2f;
    [Tooltip("The seed used for terrain noise and resource rolls. Same seed = same map.")]
    public int Seed = 0;
    [Tooltip("Pick a new random seed every time the map is generated.")]
    public bool RandomizeSeed = false;
    [Tooltip("The offset of the noise map.")]
    public Vector2 Offset = Vector2.zero;
    [Tooltip("Regenerate the map when entering Play mode. Leave OFF to play the map saved in the scene " +
             "(including your hand edits).")]
    public bool GenerateMapOnStart = false;

    [Header("Map shape")]
    [Tooltip("Surround the map with a ring of this terrain (e.g. Mountain). Leave empty for no border.")]
    public TerrainType BorderTerrain;
    [Min(0)] public int BorderThickness = 1;

    [Tooltip("Ordered low → high. A tile takes the first biome whose Height is >= its noise value (0..1).")]
    public List<TerrainHeight> Biomes = new List<TerrainHeight>();

    //Latest generated maps
    public float[,] noiseMap { get; private set; }
    public TerrainType[,] terrainMap { get; private set; }
    public Color[] colorMap { get; private set; }

    //Events
    public event Action<float[,]> OnNoiseMapGenerated;
    public event Action<TerrainType[,]> OnTerrainMapGenerated;
    public event Action<Color[], int, int> OnColorMapGenerated;

    private void Awake()
    {
        if (hexGrid == null) hexGrid = GetComponent<HexGrid>();
    }

    private void Start()
    {
        // Always make sure there is a map to play on.
        if (GenerateMapOnStart || (hexGrid != null && !hexGrid.HasCells))
        {
            GenerateMap();
        }
    }

    /// <summary>Generates terrain + resources and rebuilds the grid's tiles.</summary>
    public void GenerateMap()
    {
        if (hexGrid == null) hexGrid = GetComponent<HexGrid>();
        // The map always matches the grid's size when there is a grid.
        if (hexGrid != null)
        {
            Width = hexGrid.Width;
            Height = hexGrid.Height;
        }

        ValidateSettings();
        if (RandomizeSeed) Seed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);

        noiseMap = Noise.GenerateNoiseMap(Width, Height, NoiseScale, Seed, Octaves, Persistance, Lacunarity, Offset);
        terrainMap = AssignTerrainTypes(noiseMap);
        colorMap = GenerateColorsFromTerrain(terrainMap);

        if (hexGrid != null)
        {
            hexGrid.ApplyGeneratedTerrain(terrainMap, new System.Random(Seed));
        }

        //Separate events per map so listeners can subscribe to only the one they need
        OnNoiseMapGenerated?.Invoke(noiseMap);
        OnColorMapGenerated?.Invoke(colorMap, Width, Height);
        OnTerrainMapGenerated?.Invoke(terrainMap);
    }

    /// <summary>Re-rolls resources on the existing map without changing terrain.</summary>
    public void RerollResources()
    {
        if (hexGrid == null) hexGrid = GetComponent<HexGrid>();
        if (RandomizeSeed) Seed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);
        hexGrid?.RerollResources(new System.Random(Seed));
    }

    private void ValidateSettings()
    {
        Octaves = Mathf.Max(Octaves, 1);
        Lacunarity = Mathf.Max(Lacunarity, 1);
        Persistance = Mathf.Clamp01(Persistance);
        // The scale is divided by, so it can't be 0
        NoiseScale = Mathf.Max(NoiseScale, 0.0001f);
        Width = Mathf.Max(Width, 1);
        Height = Mathf.Max(Height, 1);
        BorderThickness = Mathf.Max(BorderThickness, 0);
    }

    // Assigns a terrain type to each point on the noise map based on the biome heights
    private TerrainType[,] AssignTerrainTypes(float[,] noiseMap)
    {
        TerrainType[,] result = new TerrainType[Width, Height];
        TerrainType fallback = Biomes.Count > 0 ? Biomes[Biomes.Count - 1].TerrainType : null;

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                bool isBorder = BorderTerrain != null &&
                    (x < BorderThickness || y < BorderThickness ||
                     x >= Width - BorderThickness || y >= Height - BorderThickness);
                if (isBorder)
                {
                    result[x, y] = BorderTerrain;
                    continue;
                }

                float currentHeight = noiseMap[x, y];
                result[x, y] = fallback;
                for (int i = 0; i < Biomes.Count; i++)
                {
                    if (currentHeight <= Biomes[i].Height)
                    {
                        result[x, y] = Biomes[i].TerrainType;
                        break;
                    }
                }
            }
        }

        return result;
    }

    // Generates a color map from the terrain map by getting the color of each terrain type
    private Color[] GenerateColorsFromTerrain(TerrainType[,] terrainMap)
    {
        Color[] colors = new Color[Width * Height];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                colors[y * Width + x] = terrainMap[x, y] != null ? terrainMap[x, y].Colour : Color.magenta;
            }
        }
        return colors;
    }

    private void OnValidate()
    {
        ValidateSettings();
    }
}

[System.Serializable]
public struct TerrainHeight
{
    [Range(0, 1)] public float Height;
    public TerrainType TerrainType;
}
