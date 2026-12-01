using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The gameplay data for one hex on the map. Stored (serialized) in <see cref="HexGrid"/>,
/// so edits made in the Editor are saved with the scene.
///
/// Change a cell through its setters (SetTerrainType, SetResources, SetOwner, ...):
/// they notify the grid, which fires <see cref="HexGrid.OnCellChanged"/> and refreshes the tile's visuals.
/// </summary>
[Serializable]
public class HexCell
{
    /// <summary>Owner value for a tile nobody controls.</summary>
    public const int NoOwner = -1;

    [Header("Cell Properties")]
    [SerializeField] private HexOrientation orientation;
    [field: NonSerialized] public HexGrid Grid { get; set; }
    [field: SerializeField] public float HexSize { get; set; }
    [field: SerializeField] public TerrainType TerrainType { get; private set; }
    [field: SerializeField] public Vector2 OffsetCoordinates { get; set; }
    [field: SerializeField] public Vector3 CubeCoordinates { get; private set; }
    [field: SerializeField] public Vector2 AxialCoordinates { get; private set; }

    [Header("Gameplay")]
    [SerializeField, Min(0)] private int resources;
    [SerializeField] private int ownerId = NoOwner;
    [Tooltip("If true, map generation will not overwrite this tile (use for hand-balanced tiles).")]
    [SerializeField] private bool locked;

    [Header("Scene")]
    [SerializeField] private HexTile tile;

    /// <summary>Neighbouring cells that exist on the grid. Filled by <see cref="HexGrid"/>.</summary>
    public List<HexCell> Neighbours => neighbours ??= new List<HexCell>();
    [NonSerialized] private List<HexCell> neighbours;

    public int X => (int)OffsetCoordinates.x;
    public int Y => (int)OffsetCoordinates.y;
    public HexOrientation Orientation => orientation;

    public int Resources => resources;
    public int OwnerId => ownerId;
    public bool HasOwner => ownerId != NoOwner;
    public bool Locked { get => locked; set => locked = value; }
    public bool CanBeOccupied => TerrainType != null && TerrainType.CanBeOccupied;
    public HexTile Tile { get => tile; set => tile = value; }

    /// <summary>World-space centre of this cell.</summary>
    public Vector3 WorldCenter =>
        HexMetrics.Center(HexSize, X, Y, orientation) + (Grid != null ? Grid.transform.position : Vector3.zero);

    public void SetCoordinates(Vector2 offsetCoordinates, HexOrientation orientation)
    {
        this.orientation = orientation;
        OffsetCoordinates = offsetCoordinates;
        CubeCoordinates = HexMetrics.OffsetToCube(offsetCoordinates, orientation);
        AxialCoordinates = HexMetrics.CubeToAxial(CubeCoordinates);
    }

    /// <summary>
    /// Changes the terrain. If <paramref name="rerollResources"/> is true the resource count is
    /// re-rolled from the new terrain's range; otherwise it is clamped to 0 on terrain that
    /// holds no resources (Mountain, Water).
    /// </summary>
    public void SetTerrainType(TerrainType terrainType, bool rerollResources = false, System.Random rng = null)
    {
        TerrainType = terrainType;

        if (terrainType == null || terrainType.MaxResources <= 0)
        {
            resources = 0;
        }
        else if (rerollResources)
        {
            resources = terrainType.RollResources(rng ?? new System.Random());
        }

        // Nobody can stand on impassable terrain.
        if (!CanBeOccupied)
        {
            ownerId = NoOwner;
        }

        NotifyChanged(HexCellChange.Terrain);
    }

    public void SetResources(int amount)
    {
        resources = Mathf.Max(0, amount);
        NotifyChanged(HexCellChange.Resources);
    }

    /// <summary>Removes up to <paramref name="amount"/> resources and returns how many were removed.</summary>
    public int TakeResources(int amount)
    {
        int taken = Mathf.Clamp(amount, 0, resources);
        if (taken > 0)
        {
            resources -= taken;
            NotifyChanged(HexCellChange.Resources);
        }
        return taken;
    }

    public void SetOwner(int playerId)
    {
        ownerId = playerId;
        NotifyChanged(HexCellChange.Owner);
    }

    public void ClearOwner() => SetOwner(NoOwner);

    /// <summary>Sets all values at once without firing events (used by generation / loading).</summary>
    public void SetDataSilently(TerrainType terrainType, int resourceCount, int owner)
    {
        TerrainType = terrainType;
        resources = Mathf.Max(0, resourceCount);
        ownerId = owner;
    }

    private void NotifyChanged(HexCellChange change)
    {
        if (Grid != null)
        {
            Grid.NotifyCellChanged(this, change);
        }
    }

    public override string ToString()
    {
        string terrain = TerrainType != null ? TerrainType.DisplayName : "None";
        return $"[{X},{Y}] {terrain} res={resources} owner={(HasOwner ? ownerId.ToString() : "-")}";
    }
}

[Flags]
public enum HexCellChange
{
    None = 0,
    Terrain = 1,
    Resources = 2,
    Owner = 4,
    All = Terrain | Resources | Owner
}
