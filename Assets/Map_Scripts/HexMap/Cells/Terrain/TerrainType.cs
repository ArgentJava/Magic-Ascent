using UnityEngine;

/// <summary>
/// Shared definition of a terrain (Field, Forest, Mountain, Water, ...).
/// One asset per terrain lives in Assets/Map_Scripts/HexMap/Cells/Terrain.
/// Per-tile values (resource count, owner) live on <see cref="HexCell"/>, not here.
/// </summary>
[CreateAssetMenu(fileName = "TerrainType", menuName = "TBS/TerrainType")]
public class TerrainType : ScriptableObject
{
    [Header("Basic Properties")]
    [SerializeField] private int ID;
    [field: SerializeField] public string terrainName { get; private set; }
    [field: SerializeField] public string Name { get; private set; }
    [field: SerializeField] public string Description { get; private set; }

    [Header("Visual")]
    [field: SerializeField] public Color Colour { get; private set; }
    [field: SerializeField] public Transform Prefab { get; private set; }
    [field: SerializeField] public Sprite Icon { get; private set; }

    [Header("Pathfinding")]
    [field: SerializeField]
    [Tooltip("Movement cost to enter this terrain type (1 = normal, 2 = slow, 10 = very slow/impassable)")]
    public int movementCost { get; private set; } = 1;

    [field: SerializeField]
    [Tooltip("Whether this terrain is walkable. Non-walkable tiles (Mountain, Water) can never be occupied.")]
    public bool isWalkable { get; private set; } = true;

    [Header("Resources")]
    [field: SerializeField]
    [Tooltip("Minimum resources rolled onto a tile of this terrain when the map is generated.")]
    public int MinResources { get; private set; } = 0;

    [field: SerializeField]
    [Tooltip("Maximum resources (inclusive) rolled onto a tile of this terrain when the map is generated.")]
    public int MaxResources { get; private set; } = 0;

    public int Id => ID;
    public string DisplayName => string.IsNullOrEmpty(Name) ? name : Name;

    /// <summary>Whether a player can move into / occupy a tile of this terrain.</summary>
    public bool CanBeOccupied => isWalkable;

    /// <summary>Rolls a resource amount in [MinResources, MaxResources].</summary>
    public int RollResources(System.Random rng)
    {
        if (MaxResources <= 0) return 0;
        return rng.Next(MinResources, MaxResources + 1);
    }

    private void OnValidate()
    {
        // Auto-sync terrainName with Name if not manually set
        if (string.IsNullOrEmpty(terrainName))
        {
            terrainName = Name;
        }

        // Ensure movement cost is at least 1
        if (movementCost < 1)
        {
            movementCost = 1;
        }

        MinResources = Mathf.Max(0, MinResources);
        MaxResources = Mathf.Max(MinResources, MaxResources);
    }
}
