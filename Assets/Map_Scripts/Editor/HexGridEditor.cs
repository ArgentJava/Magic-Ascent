using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Inspector + Scene view tools for hand-editing the map.
///   Select mode: click a hex in the Scene view to edit its terrain, resources, owner and lock.
///   Paint mode:  click/drag over hexes to paint the chosen terrain.
/// All edits support Undo and are saved with the scene.
/// </summary>
[CustomEditor(typeof(HexGrid))]
public class HexGridEditor : Editor
{
    private enum ToolMode { Off, Select, Paint }

    private static ToolMode mode = ToolMode.Off;
    private static Vector2Int selected = new Vector2Int(-1, -1);
    private static TerrainType paintTerrain;
    private static bool lockPaintedTiles = true;
    private static bool rerollOnPaint = true;
    private static bool showCoordinates;
    private static bool showStats = true;

    private HexGrid grid;
    private TerrainType[] terrainTypes = new TerrainType[0];
    private string[] terrainNames = new string[0];
    private HexCell hovered;
    private readonly System.Random rng = new System.Random();

    private void OnEnable()
    {
        grid = (HexGrid)target;
        LoadTerrainTypes();
        Undo.undoRedoPerformed += OnUndoRedo;
    }

    private void OnDisable()
    {
        Undo.undoRedoPerformed -= OnUndoRedo;
    }

    private void OnUndoRedo()
    {
        if (grid != null && grid.HasCells) grid.RefreshAllTiles();
    }

    private void LoadTerrainTypes()
    {
        terrainTypes = AssetDatabase.FindAssets("t:TerrainType")
            .Select(guid => AssetDatabase.LoadAssetAtPath<TerrainType>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(t => t != null)
            .OrderBy(t => t.Id)
            .ToArray();
        terrainNames = terrainTypes.Select(t => t.DisplayName).ToArray();
        if (paintTerrain == null && terrainTypes.Length > 0) paintTerrain = terrainTypes[0];
    }

    // -- Inspector ------------------------------------------------------------------------------ //

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        int oldW = grid.Width, oldH = grid.Height;
        float oldSize = grid.HexSize;
        HexOrientation oldOrientation = grid.Orientation;

        EditorGUI.BeginChangeCheck();
        DrawPropertiesExcluding(serializedObject, "cells");
        bool settingsChanged = EditorGUI.EndChangeCheck();
        serializedObject.ApplyModifiedProperties();

        if (settingsChanged && grid.HasCells || (oldW != grid.Width || oldH != grid.Height))
        {
            if (oldW != grid.Width || oldH != grid.Height) grid.Resize(grid.Width, grid.Height);
            else if (oldSize != grid.HexSize || oldOrientation != grid.Orientation) grid.RebuildTiles();
            else grid.RefreshAllTiles();
            MarkDirty();
        }

        EditorGUILayout.Space(8);
        DrawMapButtons();
        EditorGUILayout.Space(8);
        DrawToolPanel();
        EditorGUILayout.Space(8);
        DrawSelectedCellPanel();
        EditorGUILayout.Space(8);
        DrawStats();
    }

    private void DrawMapButtons()
    {
        EditorGUILayout.LabelField("Map", EditorStyles.boldLabel);
        MapGenerator generator = grid.GetComponent<MapGenerator>();

        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUI.DisabledScope(generator == null))
            {
                if (GUILayout.Button(new GUIContent("Generate Map", "Generate terrain + resources. Locked tiles are kept.")))
                {
                    Undo.RecordObjects(new Object[] { grid, generator }, "Generate Map");
                    generator.GenerateMap();
                    MarkDirty();
                }
                if (GUILayout.Button(new GUIContent("Reroll Resources", "New resource amounts on unlocked tiles; terrain unchanged.")))
                {
                    Undo.RecordObjects(new Object[] { grid, generator }, "Reroll Resources");
                    generator.RerollResources();
                    MarkDirty();
                }
            }
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button(new GUIContent("Rebuild Tiles", "Respawn every tile object from the cell data.")))
            {
                grid.RebuildTiles();
                MarkDirty();
            }
            if (GUILayout.Button("Clear Owners"))
            {
                Undo.RecordObject(grid, "Clear Owners");
                grid.ClearAllOwners();
                MarkDirty();
            }
            if (GUILayout.Button("Unlock All"))
            {
                Undo.RecordObject(grid, "Unlock All");
                foreach (HexCell c in grid.Cells) c.Locked = false;
                MarkDirty();
            }
        }
        if (generator == null)
        {
            EditorGUILayout.HelpBox("Add a MapGenerator to this object to generate terrain.", MessageType.Info);
        }
    }

    private void DrawToolPanel()
    {
        EditorGUILayout.LabelField("Scene View Editing", EditorStyles.boldLabel);
        ToolMode newMode = (ToolMode)GUILayout.Toolbar((int)mode, new[] { "Off", "Select Tile", "Paint Terrain" });
        if (newMode != mode)
        {
            mode = newMode;
            SceneView.RepaintAll();
        }

        if (mode == ToolMode.Paint)
        {
            if (terrainTypes.Length == 0)
            {
                EditorGUILayout.HelpBox("No TerrainType assets found.", MessageType.Warning);
            }
            else
            {
                int index = Mathf.Max(0, System.Array.IndexOf(terrainTypes, paintTerrain));
                index = GUILayout.Toolbar(index, terrainNames);
                paintTerrain = terrainTypes[index];
            }
            rerollOnPaint = EditorGUILayout.Toggle(new GUIContent("Reroll Resources", "Roll resources from the new terrain's range when painting."), rerollOnPaint);
            lockPaintedTiles = EditorGUILayout.Toggle(new GUIContent("Lock Painted Tiles", "Locked tiles are kept when the map is regenerated."), lockPaintedTiles);
            EditorGUILayout.HelpBox("Click or drag over hexes in the Scene view to paint.", MessageType.None);
        }
        else if (mode == ToolMode.Select)
        {
            EditorGUILayout.HelpBox("Click a hex in the Scene view to edit it below.", MessageType.None);
        }

        showCoordinates = EditorGUILayout.Toggle("Show Coordinates", showCoordinates);
    }

    private void DrawSelectedCellPanel()
    {
        HexCell cell = grid.GetCell(selected);
        if (cell == null) return;

        EditorGUILayout.LabelField($"Selected Tile [{cell.X}, {cell.Y}]", EditorStyles.boldLabel);
        using (new EditorGUI.IndentLevelScope())
        {
            int terrainIndex = System.Array.IndexOf(terrainTypes, cell.TerrainType);
            int newTerrainIndex = EditorGUILayout.Popup("Terrain", terrainIndex, terrainNames);
            if (newTerrainIndex != terrainIndex && newTerrainIndex >= 0)
            {
                Undo.RecordObject(grid, "Change Tile Terrain");
                cell.SetTerrainType(terrainTypes[newTerrainIndex], rerollResources: true, rng);
                cell.Locked = true;
                MarkDirty();
            }

            using (new EditorGUI.DisabledScope(cell.TerrainType != null && cell.TerrainType.MaxResources <= 0 && cell.Resources == 0))
            {
                int res = EditorGUILayout.IntField("Resources", cell.Resources);
                if (res != cell.Resources)
                {
                    Undo.RecordObject(grid, "Change Tile Resources");
                    cell.SetResources(res);
                    cell.Locked = true;
                    MarkDirty();
                }
            }
            if (cell.TerrainType != null)
            {
                EditorGUILayout.LabelField(" ", $"Terrain range: {cell.TerrainType.MinResources}–{cell.TerrainType.MaxResources}", EditorStyles.miniLabel);
            }

            using (new EditorGUI.DisabledScope(!cell.CanBeOccupied))
            {
                int owner = EditorGUILayout.IntField(new GUIContent("Owner", "-1 = nobody. Use for starting positions."), cell.OwnerId);
                if (owner != cell.OwnerId)
                {
                    Undo.RecordObject(grid, "Change Tile Owner");
                    cell.SetOwner(Mathf.Max(HexCell.NoOwner, owner));
                    MarkDirty();
                }
            }

            bool locked = EditorGUILayout.Toggle(new GUIContent("Locked", "Locked tiles are kept when the map is regenerated."), cell.Locked);
            if (locked != cell.Locked)
            {
                Undo.RecordObject(grid, "Toggle Tile Lock");
                cell.Locked = locked;
                MarkDirty();
            }
        }
    }

    private void DrawStats()
    {
        if (!grid.HasCells) return;
        showStats = EditorGUILayout.Foldout(showStats, "Map Statistics", true);
        if (!showStats) return;

        using (new EditorGUI.IndentLevelScope())
        {
            int total = grid.Cells.Count;
            foreach (var group in grid.Cells.GroupBy(c => c.TerrainType).OrderBy(g => g.Key != null ? g.Key.Id : 999))
            {
                string name = group.Key != null ? group.Key.DisplayName : "None";
                int count = group.Count();
                int res = group.Sum(c => c.Resources);
                EditorGUILayout.LabelField(name, $"{count} tiles ({100f * count / total:0}%)   {res} resources");
            }
            EditorGUILayout.LabelField("Total resources", grid.Cells.Sum(c => c.Resources).ToString());
            EditorGUILayout.LabelField("Locked tiles", grid.Cells.Count(c => c.Locked).ToString());
        }
    }

    // -- Scene view ----------------------------------------------------------------------------- //

    private void OnSceneGUI()
    {
        if (grid == null) return;

        if (showCoordinates) DrawCoordinateLabels();
        if (mode == ToolMode.Off || !grid.HasCells) return;

        Event e = Event.current;
        int controlId = GUIUtility.GetControlID(FocusType.Passive);
        if (e.type == EventType.Layout) HandleUtility.AddDefaultControl(controlId);

        hovered = CellUnderMouse(e.mousePosition);

        if (e.type == EventType.MouseMove) SceneView.RepaintAll();

        if ((e.type == EventType.MouseDown || (e.type == EventType.MouseDrag && mode == ToolMode.Paint))
            && e.button == 0 && !e.alt && hovered != null)
        {
            if (mode == ToolMode.Select)
            {
                selected = new Vector2Int(hovered.X, hovered.Y);
                Repaint();
            }
            else if (mode == ToolMode.Paint && paintTerrain != null && hovered.TerrainType != paintTerrain)
            {
                Undo.RecordObject(grid, "Paint Terrain");
                hovered.SetTerrainType(paintTerrain, rerollOnPaint, rng);
                if (lockPaintedTiles) hovered.Locked = true;
                selected = new Vector2Int(hovered.X, hovered.Y);
                MarkDirty();
                Repaint();
            }
            e.Use();
        }

        if (hovered != null) DrawHexOutline(hovered, mode == ToolMode.Paint ? Color.yellow : Color.cyan, 2f);
        HexCell sel = grid.GetCell(selected);
        if (sel != null) DrawHexOutline(sel, Color.white, 4f);
    }

    private HexCell CellUnderMouse(Vector2 mousePosition)
    {
        Ray ray = HandleUtility.GUIPointToWorldRay(mousePosition);
        Plane plane = new Plane(Vector3.up, grid.transform.position);
        return plane.Raycast(ray, out float distance) ? grid.GetCellAtWorldPosition(ray.GetPoint(distance)) : null;
    }

    private void DrawHexOutline(HexCell cell, Color colour, float thickness)
    {
        Vector3 centre = cell.WorldCenter + Vector3.up * 0.05f;
        Vector3[] corners = HexMetrics.Corners(grid.HexSize, grid.Orientation);
        var points = new Vector3[7];
        for (int i = 0; i < 7; i++) points[i] = centre + corners[i % 6];
        Handles.color = colour;
        Handles.DrawAAPolyLine(thickness, points);
    }

    private void DrawCoordinateLabels()
    {
        for (int z = 0; z < grid.Height; z++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                Vector3 centre = HexMetrics.Center(grid.HexSize, x, z, grid.Orientation) + grid.transform.position;
                HexCell cell = grid.GetCell(x, z);
                string extra = cell != null && cell.Resources > 0 ? $"\n{cell.Resources} res" : "";
                Handles.Label(centre + Vector3.up * 0.5f, $"[{x}, {z}]{extra}");
            }
        }
    }

    private void MarkDirty()
    {
        EditorUtility.SetDirty(grid);
        if (!Application.isPlaying) EditorSceneManager.MarkSceneDirty(grid.gameObject.scene);
        SceneView.RepaintAll();
    }
}
