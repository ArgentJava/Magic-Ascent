using UnityEngine;

/// <summary>
/// Placeholder pin marking the tile of a player's most recent activity.
/// Swap in a real model by assigning a prefab on the MapGameController.
/// </summary>
public class ActivityMarker : MonoBehaviour
{
    [Tooltip("Sideways offset so two markers on the same tile don't overlap.")]
    public Vector3 offset;

    public HexCell Cell { get; private set; }

    public void SetCell(HexCell cell)
    {
        Cell = cell;
        gameObject.SetActive(cell != null);
        if (cell != null) transform.position = cell.WorldCenter + offset;
    }

    /// <summary>Builds a simple pole-and-ball pin in the given colour.</summary>
    public static ActivityMarker CreatePlaceholder(string name, Color colour, Transform parent)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);

        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", colour);
        block.SetColor("_Color", colour);

        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Pole";
        Destroy(pole.GetComponent<Collider>());
        pole.transform.SetParent(root.transform, false);
        pole.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        pole.transform.localScale = new Vector3(0.12f, 0.9f, 0.12f);
        pole.GetComponent<Renderer>().SetPropertyBlock(block);

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        Destroy(head.GetComponent<Collider>());
        head.transform.SetParent(root.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.95f, 0f);
        head.transform.localScale = Vector3.one * 0.55f;
        head.GetComponent<Renderer>().SetPropertyBlock(block);

        return root.AddComponent<ActivityMarker>();
    }
}
