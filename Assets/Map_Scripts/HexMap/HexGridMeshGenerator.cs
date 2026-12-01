using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//Creates MeshFilter, MeshRenderer, and MeshCollider if they don't already exist.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]

public class HexGridMeshGenerator : MonoBehaviour
{
    // -- Serialized Fields ------------------------------------------------------------------//
    [field: SerializeField] public LayerMask gridLayer {get; private set;}
    [field: SerializeField] public HexGrid hexGrid {get; private set;}
    public Transform explosionTest;



    // -- End of Serialized Fields -----------------------------------------------------------//
    //
    // -- Automated Functions: Start, Awake, Etc. ---------------------------------------------------------------------------//
    private void Awake()
    {
        if(hexGrid == null){
            hexGrid = GetComponent<HexGrid>();}
        if (hexGrid == null){
            Debug.LogError("HexGridMeshGenerator could not find a HexGrid component in its parent or itself.");}
    }

    private void OnEnable()
    {
        MouseController.Instance.OnLeftMouseClick += OnLeftMouseClick;
        MouseController.Instance.OnRightMouseClick += OnRightMouseClick;
    }

    private void OnDisable()
    {
        MouseController.Instance.OnLeftMouseClick -= OnLeftMouseClick;
        MouseController.Instance.OnRightMouseClick -= OnRightMouseClick;
    }
    // -- End of Automated Functions: Start, Awake, Etc. --------------------------------------------------------------------//
    //
    // -- Functions ---------------------------------------------------------------------------------------------------------//

    public void CreateHexMesh()
    {
        CreateHexMesh(hexGrid.Width, hexGrid.Height, hexGrid.HexSize, hexGrid.Orientation, gridLayer);
    }
    public void CreateHexMesh(HexGrid hexGrid, LayerMask layermask)
    {
        this.hexGrid = hexGrid;
        this.gridLayer = layermask;
        CreateHexMesh(hexGrid.Width, hexGrid.Height, hexGrid.HexSize, hexGrid.Orientation, layermask);
    }

    public void CreateHexMesh(int width, int height, float hexSize, HexOrientation orientation, LayerMask layermask)
    {
        ClearHexGridMesh();
        Vector3[] vertices = new Vector3[width * height * 7];

        for (int z = 0; z < height; z++)
        {
            for(int x = 0; x < width; x++)
            {
                Vector3 centrePosition = HexMetrics.Center(hexSize, x, z, orientation);
                vertices[(z * width + x) * 7] = centrePosition;
                for (int s = 0; s < HexMetrics.Corners(hexSize, orientation).Length; s++)
                {
                    vertices[(z * width + x) * 7 + s + 1] = centrePosition + HexMetrics.Corners(hexSize, orientation)[s%6];
                }
            }
        }

        int[] triangles = new int[3 * 6 * width * height];
        for (int z = 0; z < height; z++)
        {
            for (int x = 0; x < width; x++)
            {
                for (int s = 0; s < HexMetrics.Corners(hexSize, orientation).Length; s++)
                {
                    int cornerIndex = s + 2 > 6 ? s + 2 - 6 : s + 2;
                    int baseVertex = (z * width + x) * 7;
                    // Swap the last two indices so the triangle winding is reversed (front face points up)
                    triangles[3 * 6 * (z * width + x) + s * 3 + 0] = baseVertex + s + 1;
                    triangles[3 * 6 * (z * width + x) + s * 3 + 1] = baseVertex + cornerIndex;
                    triangles[3 * 6 * (z * width + x) + s * 3 + 2] = baseVertex;
                }
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "Hex Mesh";
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mesh.Optimize();
        mesh.RecalculateUVDistributionMetrics();

        GetComponent<MeshFilter>().sharedMesh = mesh;
        GetComponent<MeshCollider>().sharedMesh = mesh;

        int gridLayerIndex = GetLayerIndex(layermask);

        gameObject.layer = gridLayerIndex;
    }

    public void ClearHexGridMesh()
    {
        if (GetComponent<MeshFilter>().sharedMesh == null){
            return;}
        GetComponent<MeshFilter>().sharedMesh.Clear();
        GetComponent<MeshCollider>().sharedMesh.Clear();
    }

    private int GetLayerIndex(LayerMask layerMask)
    {
        int layerMaskValue = layerMask.value;
        for(int i = 0; i < 32; i++)
        {
            if (((1 << i) & layerMaskValue) != 0)
            {
                return i;
            }
        }
        return 0;
    }

    private void OnLeftMouseClick(RaycastHit hit)
    {
        HexCell cell = hexGrid.GetCellAtWorldPosition(hit.point);
        Debug.Log(cell != null ? "Clicked " + cell : "Clicked outside the map at " + hit.point);
    }

    private void OnRightMouseClick(RaycastHit hit)
    {
        HexCell cell = hexGrid.GetCellAtWorldPosition(hit.point);
        if (cell == null) return;
        Debug.Log("Right Clicked on Hex: " + cell);
        if (explosionTest != null)
        {
            Instantiate(explosionTest, cell.WorldCenter, Quaternion.identity);
        }
    }
    // -- End of Functions --------------------------------------------------------------------------------------------------//
}
