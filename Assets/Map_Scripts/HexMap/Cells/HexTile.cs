using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The scene object for one hex cell. Spawned and owned by <see cref="HexGrid"/>.
/// It only displays the cell's data: the terrain prefab, resource markers, and an owner marker.
/// Don't change gameplay values here: change the <see cref="HexCell"/> and the tile refreshes itself.
/// </summary>
[DisallowMultipleComponent]
public class HexTile : MonoBehaviour
{
    [SerializeField] private HexGrid grid;
    [SerializeField] private Vector2Int coordinates;

    // Visual state, rebuilt by Refresh().
    [SerializeField, HideInInspector] private Transform visualRoot;
    [SerializeField, HideInInspector] private Transform resourceRoot;
    [SerializeField, HideInInspector] private Transform ownerMarker;
    [SerializeField, HideInInspector] private TerrainType builtTerrain;
    [SerializeField, HideInInspector] private float topHeight;

    public HexGrid Grid => grid;
    public Vector2Int Coordinates => coordinates;
    public HexCell Cell => grid != null ? grid.GetCell(coordinates.x, coordinates.y) : null;

    public void Initialise(HexGrid owner, Vector2Int coords)
    {
        grid = owner;
        coordinates = coords;
    }

    /// <summary>Rebuilds whatever is out of date for the given change.</summary>
    public void Refresh(HexCellChange change = HexCellChange.All)
    {
        HexCell cell = Cell;
        if (cell == null) return;

        transform.position = cell.WorldCenter;

        if ((change & HexCellChange.Terrain) != 0 || builtTerrain != cell.TerrainType || visualRoot == null)
        {
            BuildTerrainVisual(cell);
            change |= HexCellChange.Resources | HexCellChange.Owner;
        }
        if ((change & HexCellChange.Resources) != 0) BuildResourceMarkers(cell);
        if ((change & HexCellChange.Owner) != 0) BuildOwnerMarker(cell);
    }

    // -- Terrain ------------------------------------------------------------------------------- //

    private void BuildTerrainVisual(HexCell cell)
    {
        DestroyChild(ref visualRoot);
        builtTerrain = cell.TerrainType;
        topHeight = 0f;

        if (cell.TerrainType == null || cell.TerrainType.Prefab == null) return;

        HexTileVisualSettings settings = grid.Visuals;

        // visualRoot: sits at the cell centre and carries rotation.
        // pivot: carries the scale/offset that centres the prefab's mesh on the cell.
        visualRoot = new GameObject("Terrain").transform;
        visualRoot.SetParent(transform, false);
        Transform pivot = new GameObject("Pivot").transform;
        pivot.SetParent(visualRoot, false);

        Transform instance = SpawnPrefab(cell.TerrainType.Prefab, pivot);
        instance.localPosition = Vector3.zero;
        instance.localRotation = Quaternion.identity;

        if (!settings.KeepPrefabColliders)
        {
            foreach (Collider c in instance.GetComponentsInChildren<Collider>()) DestroySafe(c);
        }

        // Fit: measure the mesh with no rotation, then centre it and scale it to the hex width.
        if (TryGetRendererBounds(instance, out Bounds bounds))
        {
            // Terrain models are pointy-top hexes, so X is the flat-to-flat width.
            float targetWidth = HexMetrics.InnerRadius(cell.HexSize) * 2f * settings.TileFill;
            float scale = bounds.size.x > 0.0001f ? targetWidth / bounds.size.x : 1f;

            Vector3 localCentre = transform.InverseTransformPoint(bounds.center);
            Vector3 localBottom = new Vector3(localCentre.x, localCentre.y - bounds.extents.y, localCentre.z);
            pivot.localScale = Vector3.one * scale;
            pivot.localPosition = -localBottom * scale;
            topHeight = bounds.size.y * scale;
        }

        float yRotation = cell.Orientation == HexOrientation.FlatTop ? 30f : 0f;
        if (settings.RandomTileRotation)
        {
            // Deterministic per cell so a refresh doesn't spin the tile.
            int step = Mathf.Abs((coordinates.x * 73856093) ^ (coordinates.y * 19349663)) % 6;
            yRotation += step * 60f;
        }
        visualRoot.localRotation = Quaternion.Euler(0f, yRotation, 0f);

        SetLayerRecursively(visualRoot.gameObject, gameObject.layer);
    }

    // -- Resources ----------------------------------------------------------------------------- //

    private void BuildResourceMarkers(HexCell cell)
    {
        DestroyChild(ref resourceRoot);
        HexTileVisualSettings settings = grid.Visuals;
        if (!settings.ShowResourceMarkers || cell.Resources <= 0) return;

        resourceRoot = new GameObject("Resources").transform;
        resourceRoot.SetParent(transform, false);

        float radius = HexMetrics.InnerRadius(cell.HexSize) * settings.ResourceMarkerRingRadius;
        float size = cell.HexSize * settings.ResourceMarkerScale;
        int count = cell.Resources;

        for (int i = 0; i < count; i++)
        {
            Transform marker = settings.ResourceMarkerPrefab != null
                ? SpawnPrefab(settings.ResourceMarkerPrefab, resourceRoot)
                : CreatePrimitiveMarker(PrimitiveType.Sphere, resourceRoot, settings.ResourceMarkerColor);

            float angle = (count == 1 ? 0f : i * Mathf.PI * 2f / count) + Mathf.PI / 6f;
            float r = count == 1 ? 0f : radius;
            marker.name = $"Resource {i + 1}";
            marker.localPosition = new Vector3(Mathf.Cos(angle) * r, topHeight + size * 0.5f, Mathf.Sin(angle) * r);
            marker.localScale = Vector3.one * size;
        }

        SetLayerRecursively(resourceRoot.gameObject, gameObject.layer);
    }

    // -- Owner --------------------------------------------------------------------------------- //

    private void BuildOwnerMarker(HexCell cell)
    {
        DestroyChild(ref ownerMarker);
        HexTileVisualSettings settings = grid.Visuals;
        if (!cell.HasOwner) return;

        Color colour = settings.GetPlayerColour(cell.OwnerId);
        if (settings.OwnerMarkerPrefab != null)
        {
            ownerMarker = SpawnPrefab(settings.OwnerMarkerPrefab, transform);
            ApplyColour(ownerMarker, colour);
        }
        else
        {
            // A thin disc on top of the tile, tinted with the owner's colour.
            ownerMarker = CreatePrimitiveMarker(PrimitiveType.Cylinder, transform, colour);
            float diameter = HexMetrics.InnerRadius(cell.HexSize) * 2f * settings.TileFill * 0.9f;
            ownerMarker.localScale = new Vector3(diameter, 0.01f, diameter);
        }
        ownerMarker.name = $"Owner (Player {cell.OwnerId})";
        ownerMarker.localPosition = new Vector3(0f, topHeight + 0.01f, 0f);
        SetLayerRecursively(ownerMarker.gameObject, gameObject.layer);
    }

    // -- Helpers ------------------------------------------------------------------------------- //

    private static Transform SpawnPrefab(Transform prefab, Transform parent)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            // Keeps the prefab link in edit mode so prefab edits still flow through.
            var editorInstance = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab.gameObject, parent);
            return editorInstance.transform;
        }
#endif
        return Instantiate(prefab, parent);
    }

    private static Transform CreatePrimitiveMarker(PrimitiveType type, Transform parent, Color colour)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        DestroySafe(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        ApplyColour(go.transform, colour);
        return go.transform;
    }

    private static void ApplyColour(Transform root, Color colour)
    {
        var block = new MaterialPropertyBlock();
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
        {
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", colour); // URP
            block.SetColor("_Color", colour);     // Built-in
            r.SetPropertyBlock(block);
        }
    }

    private static bool TryGetRendererBounds(Transform root, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
        {
            // Skip empty renderers (e.g. a MeshRenderer with no mesh on the prefab root).
            if (r.bounds.size.sqrMagnitude < 0.000001f) continue;
            if (!found) { bounds = r.bounds; found = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return found;
    }

    private static void SetLayerRecursively(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayerRecursively(child.gameObject, layer);
    }

    private static void DestroyChild(ref Transform child)
    {
        if (child != null) DestroySafe(child.gameObject);
        child = null;
    }

    internal static void DestroySafe(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }
}

/// <summary>Visual options for spawned tiles. Lives on <see cref="HexGrid"/>.</summary>
[System.Serializable]
public class HexTileVisualSettings
{
    [Tooltip("How much of the hex width the terrain model fills (1 = touching neighbours).")]
    [Range(0.5f, 1.05f)] public float TileFill = 1f;
    [Tooltip("Rotate each tile by a random multiple of 60° (stable per cell) for variety.")]
    public bool RandomTileRotation = true;
    [Tooltip("Keep colliders that come with terrain prefabs. Off = clicks hit the grid mesh collider instead.")]
    public bool KeepPrefabColliders = false;

    [Header("Resource markers")]
    public bool ShowResourceMarkers = true;
    [Tooltip("Optional prefab for one resource. Leave empty to use small spheres.")]
    public Transform ResourceMarkerPrefab;
    public Color ResourceMarkerColor = new Color(1f, 0.82f, 0.2f);
    [Range(0.05f, 0.5f)] public float ResourceMarkerScale = 0.18f;
    [Range(0f, 1f)] public float ResourceMarkerRingRadius = 0.45f;

    [Header("Owner marker")]
    [Tooltip("Optional prefab shown on owned tiles. Leave empty to use a tinted disc.")]
    public Transform OwnerMarkerPrefab;
    [Tooltip("Colour per player id (0, 1, 2, 3...).")]
    public List<Color> PlayerColours = new List<Color>
    {
        new Color(0.85f, 0.2f, 0.2f),
        new Color(0.2f, 0.45f, 0.9f),
        new Color(0.95f, 0.8f, 0.2f),
        new Color(0.6f, 0.3f, 0.85f),
    };

    public Color GetPlayerColour(int playerId)
    {
        if (playerId >= 0 && playerId < PlayerColours.Count) return PlayerColours[playerId];
        return Color.white;
    }
}
