using System.Collections.Generic;
using UnityEngine;

public class VoronoiBoardGenerator : MonoBehaviour {
    public int currentLevelId = 1;
    public Material stainedGlassMaterial;
    private ColorPropagationSystem colorPropagationSystem;

    void Start() {
        Camera.main.backgroundColor = new Color(0.15f, 0.15f, 0.15f);
        colorPropagationSystem = gameObject.AddComponent<ColorPropagationSystem>();
        GenerateBoard();
    }

    public void GenerateBoard() {
        TextAsset jsonAsset = Resources.Load<TextAsset>("Level_0" + currentLevelId);
        if (jsonAsset == null) {
            jsonAsset = Resources.Load<TextAsset>("LevelParsed");
        }
        if (jsonAsset == null) return;

        LevelData levelData = JsonUtility.FromJson<LevelData>(jsonAsset.text);
        Vector3 centerOffset = new Vector3(-5.12f, -5.12f, 0f);

        Dictionary<int, VoronoiCell> spawnedCells = new Dictionary<int, VoronoiCell>();
        Dictionary<int, List<Vector2>> cellVerticesMap = new Dictionary<int, List<Vector2>>();

        foreach (var cellData in levelData.cells) {
            // Clean duplicate vertices from JSON for safety
            List<Vector2> cleanVertices = GetUniqueVertices(cellData.vertices);
            if (cleanVertices.Count < 3) continue; // Ignore invalid geometries

            GameObject cellObj = new GameObject("Cell_" + cellData.id);
            cellObj.transform.parent = this.transform;

            MeshFilter mf = cellObj.AddComponent<MeshFilter>();
            MeshRenderer mr = cellObj.AddComponent<MeshRenderer>();
            MeshCollider mc = cellObj.AddComponent<MeshCollider>();
            VoronoiCell cellComponent = cellObj.AddComponent<VoronoiCell>();

            cellComponent.cellId = cellData.id;

            Vector2 sum = Vector2.zero;
            foreach (var v in cleanVertices) sum += v;
            Vector2 centroid = sum / cleanVertices.Count;
            cellObj.transform.position = new Vector3(centroid.x, centroid.y, 0) + centerOffset;

            Mesh mesh = GeneratePolygonMesh(cleanVertices, centroid);
            mf.mesh = mesh;
            mc.sharedMesh = mesh;

            cellObj.transform.localScale = Vector3.one * 0.98f;

            Renderer cellRenderer = cellObj.GetComponent<Renderer>();

            if (ColorUtility.TryParseHtmlString("#" + cellData.initialColorHex, out Color parsedColor)) {
                int assignedColorId = (parsedColor.g > parsedColor.r) ? 1 : 2;

                cellComponent.SetColorData(assignedColorId, parsedColor);

                cellRenderer.material = new Material(stainedGlassMaterial);
                cellRenderer.material.SetColor("_BaseColor", parsedColor);
            }

            spawnedCells.Add(cellData.id, cellComponent);
            cellVerticesMap.Add(cellData.id, cleanVertices);
            colorPropagationSystem.RegisterCell(cellComponent);
        }

        foreach (var cell in spawnedCells.Values) {
            cell.neighborIds = FindNeighbors(cell, spawnedCells, cellVerticesMap);
        }
    }

    private List<Vector2> GetUniqueVertices(List<Vector2> rawVertices) {
        List<Vector2> unique = new List<Vector2>();
        foreach (var v in rawVertices) {
            bool isDuplicate = false;
            foreach (var u in unique) {
                if (Vector2.Distance(v, u) < 0.001f) {
                    isDuplicate = true;
                    break;
                }
            }
            if (!isDuplicate) {
                unique.Add(v);
            }
        }
        return unique;
    }

    private Mesh GeneratePolygonMesh(List<Vector2> vertices2D, Vector2 centroid) {
        Mesh mesh = new Mesh();

        // Note: Add +1 to include the central vertex that will act as the "white core"
        int totalVertices = vertices2D.Count + 1;
        Vector3[] vertices = new Vector3[totalVertices];
        Vector2[] uvs = new Vector2[totalVertices];
        Color[] colors = new Color[totalVertices]; // Array for vertex colors

        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;
        foreach (var v in vertices2D) {
            if (v.x < minX) minX = v.x;
            if (v.x > maxX) maxX = v.x;
            if (v.y < minY) minY = v.y;
            if (v.y > maxY) maxY = v.y;
        }

        float width = maxX - minX;
        float height = maxY - minY;
        if (width == 0f) width = 1f;
        if (height == 0f) height = 1f;

        // 1. The first vertex (index 0) will be the CENTER (White Color / Fill)
        vertices[0] = Vector3.zero; // In cell local space, the center is 0,0
        uvs[0] = new Vector2((centroid.x - minX) / width, (centroid.y - minY) / height);
        colors[0] = Color.white; // White in the center (Fill)

        // 2. Add the BORDER vertices (Black Color / Outline)
        for (int i = 0; i < vertices2D.Count; i++) {
            Vector2 localVertex = vertices2D[i] - centroid;
            Vector2 dir = localVertex.normalized;

            // Push slightly outward as before
            Vector2 adjustedVertex = localVertex + (dir * 0.005f);

            int index = i + 1; // Offset by 1 because index 0 is the center
            vertices[index] = new Vector3(adjustedVertex.x, adjustedVertex.y, 0);

            // Optional: keep UVs just in case they are used for something else
            uvs[index] = new Vector2((vertices2D[i].x - minX) / width, (vertices2D[i].y - minY) / height);

            // BLACK on the outer border
            colors[index] = Color.black;
        }

        // 3. Generate triangles connecting the center (0) to the borders in a fan shape
        List<int> triangles = new List<int>();
        int count = vertices2D.Count;
        for (int i = 0; i < count; i++) {
            int current = i + 1;
            int next = (i + 1) % count + 1; // Connects the last vertex with the first to close the loop

            triangles.Add(0);       // Center
            triangles.Add(current);
            triangles.Add(next);
        }

        // Assign everything to the Mesh
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.colors = colors; // Inject colors into the mesh here!
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        return mesh;
    }

    private List<int> FindNeighbors(VoronoiCell target, Dictionary<int, VoronoiCell> allCells, Dictionary<int, List<Vector2>> cellVerticesMap) {
        List<int> neighbors = new List<int>();
        List<Vector2> targetVerts = cellVerticesMap[target.cellId];

        foreach (var pair in allCells) {
            if (pair.Key == target.cellId) continue;

            List<Vector2> otherVerts = cellVerticesMap[pair.Key];
            int sharedVerticesCount = 0;

            foreach (var v1 in targetVerts) {
                foreach (var v2 in otherVerts) {
                    // Check if vertex coordinates match (with a small tolerance)
                    if (Vector2.Distance(v1, v2) < 0.08f) {
                        sharedVerticesCount++;
                        break;
                    }
                }
            }

            // If they share 2 or more vertices, they share an edge and are direct neighbors
            if (sharedVerticesCount >= 2) {
                neighbors.Add(pair.Key);
            }
        }
        return neighbors;
    }
}