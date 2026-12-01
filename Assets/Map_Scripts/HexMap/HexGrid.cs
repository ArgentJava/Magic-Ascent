using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Owns the map: one <see cref="HexCell"/> (data) and one <see cref="HexTile"/> (scene object) per hex.
///
/// Cell data is serialized here, so a map built or edited in the Editor is saved with the scene.
/// Other code should read and change the map through this component:
///   GetCell / TryGetCell / GetNeighbours / AreAdjacent / GetCellAtWorldPosition  (queries)
///   cell.SetTerrainType / SetResources / TakeResources / SetOwner               (changes)
/// Every change fires <see cref="OnCellChanged"/> and refreshes that tile's visuals.
/// </summary>
public class HexGrid : MonoBehaviour, ISerializationCallbackReceiver
{
    // -- Fields, Variables, and Events --------------------------------------------------------------------- //

    [field: SerializeField] public HexOrientation Orientation { get; private set; }
    [field: SerializeField, Min(1)] public int Width { get; private set; }
    [field: SerializeField, Min(1)] public int Height { get; private set; }
    [field: SerializeField, Min(0.01f)] public float HexSize { get; private set; }

    [field: SerializeField] public int BatchSize { get; private set; }

    [Tooltip("Terrain used for new cells before the map is generated.")]
    [SerializeField] private TerrainType defaultTerrain;

    [SerializeField] private HexTileVisualSettings visuals = new HexTileVisualSettings();

    [SerializeField] private List<HexCell> cells = new List<HexCell>();
    [SerializeField, HideInInspector] private Transform tilesRoot;

    [NonSerialized] private bool cellsBound;

    public HexTileVisualSettings Visuals => visuals;
    public IReadOnlyList<HexCell> Cells { get { EnsureBound(); return cells; } }
    public bool HasCells => cells.Count == Width * Height && cells.Count > 0;
    public TerrainType DefaultTerrain => defaultTerrain;

    /// <summary>A cell's terrain, resources or owner changed.</summary>
    public event Action<HexCell, HexCellChange> OnCellChanged;
    /// <summary>The whole map was rebuilt (generated, resized or reloaded).</summary>
    public event Action OnMapBuilt;

    // Kept for existing listeners.
    public event Action OnMapInfoGenerated;
    public event Action OnCellInstancesGenerated;

    // -- End of Fields, Variables, and Events -------------------------------------------------------------- //
    //
    // -- Auto functions: Awake, Start, Update, ETC ----------------------------------------------------------------- //

    private void Awake()
    {
        EnsureBound();
    }

    private void OnValidate()
    {
        Width = Mathf.Max(1, Width);
        Height = Mathf.Max(1, Height);
        HexSize = Mathf.Max(0.01f, HexSize);
        cellsBound = false;
    }

    // Cells may be recreated on load / undo, so runtime links must be rebuilt.
    public void OnBeforeSerialize() { }
    public void OnAfterDeserialize() { cellsBound = false; }

    // -- End of Auto functions ------------------------------------------------------------------------------------- //
    //
    // -- Queries --------------------------------------------------------------------------------------------------- //

    public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    public HexCell GetCell(int x, int y)
    {
        EnsureBound();
        if (!InBounds(x, y) || !HasCells) return null;
        return cells[y * Width + x];
    }

    public HexCell GetCell(Vector2Int coords) => GetCell(coords.x, coords.y);

    public bool TryGetCell(int x, int y, out HexCell cell)
    {
        cell = GetCell(x, y);
        return cell != null;
    }

    public IReadOnlyList<HexCell> GetNeighbours(HexCell cell)
    {
        EnsureBound();
        return cell != null ? cell.Neighbours : (IReadOnlyList<HexCell>)Array.Empty<HexCell>();
    }

    public bool AreAdjacent(HexCell a, HexCell b)
    {
        EnsureBound();
        return a != null && b != null && a.Neighbours.Contains(b);
    }

    /// <summary>All cells owned by a player.</summary>
    public List<HexCell> GetCellsOwnedBy(int playerId)
    {
        EnsureBound();
        return cells.FindAll(c => c.OwnerId == playerId);
    }

    /// <summary>True if <paramref name="cell"/> touches any cell owned by <paramref name="playerId"/>.</summary>
    public bool IsAdjacentToOwned(HexCell cell, int playerId)
    {
        foreach (HexCell n in GetNeighbours(cell))
        {
            if (n.OwnerId == playerId) return true;
        }
        return false;
    }

    /// <summary>Nearest cell to a world position (e.g. a mouse raycast hit), or null if outside the map.</summary>
    public HexCell GetCellAtWorldPosition(Vector3 worldPosition)
    {
        EnsureBound();
        if (!HasCells) return null;

        Vector3 local = worldPosition - transform.position;
        int estX, estY;
        if (Orientation == HexOrientation.PointyTop)
        {
            estY = Mathf.RoundToInt(local.z / (HexSize * 1.5f));
            estX = Mathf.RoundToInt(local.x / (HexMetrics.InnerRadius(HexSize) * 2f));
        }
        else
        {
            estX = Mathf.RoundToInt(local.x / (HexSize * 1.5f));
            estY = Mathf.RoundToInt(local.z / (HexMetrics.InnerRadius(HexSize) * 2f));
        }

        HexCell best = null;
        float bestDist = float.MaxValue;
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                HexCell c = GetCell(estX + dx, estY + dy);
                if (c == null) continue;
                Vector3 centre = HexMetrics.Center(HexSize, c.X, c.Y, Orientation);
                float d = (new Vector2(centre.x, centre.z) - new Vector2(local.x, local.z)).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = c; }
            }
        }

        // Reject points clearly outside the hex.
        return bestDist <= HexSize * HexSize ? best : null;
    }

    // -- Building -------------------------------------------------------------------------------------------------- //

    /// <summary>Changes the grid size and rebuilds. Existing cells inside the new size keep their data.</summary>
    public void Resize(int width, int height)
    {
        EnsureBound();
        var old = new Dictionary<Vector2Int, HexCell>();
        foreach (HexCell c in cells) old[new Vector2Int(c.X, c.Y)] = c;

        Width = Mathf.Max(1, width);
        Height = Mathf.Max(1, height);
        CreateCells(old);
        RebuildTiles();
    }

    /// <summary>Creates blank cells (default terrain) for the current size, if they don't exist yet.</summary>
    public void EnsureCells()
    {
        if (!HasCells) CreateCells(null);
        EnsureBound();
    }

    /// <summary>
    /// Applies a generated terrain map ([x, y]) to every cell and rolls resources.
    /// Cells marked Locked keep their hand-edited data. Rebuilds all tiles.
    /// </summary>
    public void ApplyGeneratedTerrain(TerrainType[,] terrainMap, System.Random rng)
    {
        EnsureCells();
        foreach (HexCell cell in cells)
        {
            if (cell.Locked) continue;
            TerrainType terrain = terrainMap[cell.X, cell.Y];
            int res = terrain != null ? terrain.RollResources(rng) : 0;
            cell.SetDataSilently(terrain, res, HexCell.NoOwner);
        }
        OnMapInfoGenerated?.Invoke();
        RebuildTiles();
    }

    /// <summary>Re-rolls resources on every unlocked cell from its terrain's range.</summary>
    public void RerollResources(System.Random rng)
    {
        EnsureBound();
        foreach (HexCell cell in cells)
        {
            if (cell.Locked || cell.TerrainType == null) continue;
            cell.SetDataSilently(cell.TerrainType, cell.TerrainType.RollResources(rng), cell.OwnerId);
        }
        RefreshAllTiles(HexCellChange.Resources);
    }

    /// <summary>Removes every owner from the map (e.g. at the start of a match).</summary>
    public void ClearAllOwners()
    {
        EnsureBound();
        foreach (HexCell cell in cells) cell.SetDataSilently(cell.TerrainType, cell.Resources, HexCell.NoOwner);
        RefreshAllTiles(HexCellChange.Owner);
    }

    /// <summary>Destroys and respawns every tile object from the cell data.</summary>
    public void RebuildTiles()
    {
        EnsureCells();
        ClearTiles();

        tilesRoot = new GameObject("Tiles").transform;
        tilesRoot.SetParent(transform, false);
        int gridLayer = LayerMask.NameToLayer("Grid");
        if (gridLayer >= 0) tilesRoot.gameObject.layer = gridLayer;

        foreach (HexCell cell in cells)
        {
            var go = new GameObject($"Hex {cell.X},{cell.Y}");
            go.layer = tilesRoot.gameObject.layer;
            go.transform.SetParent(tilesRoot, false);
            HexTile tile = go.AddComponent<HexTile>();
            tile.Initialise(this, new Vector2Int(cell.X, cell.Y));
            cell.Tile = tile;
            tile.Refresh(HexCellChange.All);
        }

        HexGridMeshGenerator meshGenerator = GetComponent<HexGridMeshGenerator>();
        if (meshGenerator != null) meshGenerator.CreateHexMesh(this, meshGenerator.gridLayer);

        OnCellInstancesGenerated?.Invoke();
        OnMapBuilt?.Invoke();
    }

    public void RefreshAllTiles(HexCellChange change = HexCellChange.All)
    {
        EnsureBound();
        foreach (HexCell cell in cells)
        {
            if (cell.Tile != null) cell.Tile.Refresh(change);
        }
    }

    /// <summary>Destroys all tile objects (cell data is kept).</summary>
    public void ClearTiles()
    {
        foreach (HexCell cell in cells) cell.Tile = null;
        if (tilesRoot != null) HexTile.DestroySafe(tilesRoot.gameObject);
        tilesRoot = null;

        // Also clean up tiles left behind by an older build.
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.name == "Tiles" && child.GetComponentInChildren<HexTile>() != null)
                HexTile.DestroySafe(child.gameObject);
        }
    }

    /// <summary>Called by <see cref="HexCell"/> setters. Refreshes the tile and raises <see cref="OnCellChanged"/>.</summary>
    public void NotifyCellChanged(HexCell cell, HexCellChange change)
    {
        if (cell.Tile != null) cell.Tile.Refresh(change);
        OnCellChanged?.Invoke(cell, change);
    }

    // -- Internals ------------------------------------------------------------------------------------------------- //

    private void CreateCells(Dictionary<Vector2Int, HexCell> keep)
    {
        var newCells = new List<HexCell>(Width * Height);
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                HexCell cell = null;
                if (keep != null && keep.TryGetValue(new Vector2Int(x, y), out HexCell existing)) cell = existing;
                if (cell == null)
                {
                    cell = new HexCell();
                    cell.SetDataSilently(defaultTerrain, 0, HexCell.NoOwner);
                }
                cell.SetCoordinates(new Vector2(x, y), Orientation);
                cell.HexSize = HexSize;
                newCells.Add(cell);
            }
        }
        cells = newCells;
        cellsBound = false;
        EnsureBound();
    }

    /// <summary>Restores runtime-only links (grid reference, neighbours) after loading or a domain reload.</summary>
    private void EnsureBound()
    {
        if (cellsBound) return;
        cellsBound = true;
        if (!HasCells) return;

        for (int i = 0; i < cells.Count; i++)
        {
            HexCell cell = cells[i] ??= new HexCell();
            cell.Grid = this;
            cell.HexSize = HexSize;
            // Coordinates always come from the list index (row-major), so stale data can't drift.
            cell.SetCoordinates(new Vector2(i % Width, i / Width), Orientation);
        }
        foreach (HexCell cell in cells)
        {
            cell.Neighbours.Clear();
            foreach (Vector2Int n in NeighbourOffsets(cell.X, cell.Y))
            {
                int nx = cell.X + n.x, ny = cell.Y + n.y;
                if (InBounds(nx, ny)) cell.Neighbours.Add(cells[ny * Width + nx]);
            }
        }
    }

    // Offset-coordinate neighbours matching HexMetrics.Center's layout:
    // PointyTop = odd rows shifted right, FlatTop = odd columns shifted up.
    private static readonly Vector2Int[] PointyEven = { new(1, 0), new(-1, 0), new(-1, -1), new(0, -1), new(-1, 1), new(0, 1) };
    private static readonly Vector2Int[] PointyOdd = { new(1, 0), new(-1, 0), new(0, -1), new(1, -1), new(0, 1), new(1, 1) };
    private static readonly Vector2Int[] FlatEven = { new(0, 1), new(0, -1), new(-1, 0), new(-1, -1), new(1, 0), new(1, -1) };
    private static readonly Vector2Int[] FlatOdd = { new(0, 1), new(0, -1), new(-1, 0), new(-1, 1), new(1, 0), new(1, 1) };

    private Vector2Int[] NeighbourOffsets(int x, int y)
    {
        if (Orientation == HexOrientation.PointyTop) return (y & 1) == 0 ? PointyEven : PointyOdd;
        return (x & 1) == 0 ? FlatEven : FlatOdd;
    }

    // -- Gizmos ---------------------------------------------------------------------------------------------------- //

    private void OnDrawGizmos()
    {
        Vector3[] corners = HexMetrics.Corners(HexSize, Orientation);
        for (int z = 0; z < Height; z++)
        {
            for (int x = 0; x < Width; x++)
            {
                Vector3 centerPosition = HexMetrics.Center(HexSize, x, z, Orientation) + transform.position;
                for (int s = 0; s < 6; s++)
                {
                    Gizmos.DrawLine(centerPosition + corners[s], centerPosition + corners[(s + 1) % 6]);
                }
            }
        }
    }
}

public enum HexOrientation
{
    FlatTop,
    PointyTop
}
