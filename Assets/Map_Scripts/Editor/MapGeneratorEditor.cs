using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(MapGenerator))]
public class MapGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        MapGenerator mapGen = (MapGenerator)target;
        EditorGUILayout.Space(8);
        EditorGUILayout.HelpBox(
            "Generate overwrites every tile that isn't Locked. Tiles you edit on the HexGrid are locked automatically.",
            MessageType.None);

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Generate Map"))
            {
                Undo.RecordObjects(new Object[] { mapGen, mapGen.hexGrid != null ? mapGen.hexGrid : (Object)mapGen }, "Generate Map");
                mapGen.GenerateMap();
                MarkDirty(mapGen);
            }
            if (GUILayout.Button("Reroll Resources"))
            {
                Undo.RecordObjects(new Object[] { mapGen, mapGen.hexGrid != null ? mapGen.hexGrid : (Object)mapGen }, "Reroll Resources");
                mapGen.RerollResources();
                MarkDirty(mapGen);
            }
        }
    }

    private static void MarkDirty(MapGenerator mapGen)
    {
        EditorUtility.SetDirty(mapGen);
        if (mapGen.hexGrid != null) EditorUtility.SetDirty(mapGen.hexGrid);
        if (!Application.isPlaying) EditorSceneManager.MarkSceneDirty(mapGen.gameObject.scene);
    }
}
