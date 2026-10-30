using System.Collections.Generic;
using UnityEngine;

public class VoronoiBoardGenerator : MonoBehaviour {
    public int currentLevelId = 1;
    public Material stainedGlassMaterial;
    public Material metalicMaterial;
    private ColorPropagationSystem colorPropagationSystem;
    public GameManager gameManager;

    void Start() {
        Camera.main.backgroundColor = new Color(0.15f, 0.15f, 0.15f);
        colorPropagationSystem = gameObject.AddComponent<ColorPropagationSystem>();
        GenerateBoard();
    }

    public void ResetLevel() {
        foreach (Transform child in transform) {
            Destroy(child.gameObject);
        }

        colorPropagationSystem.Reset();

        GenerateBoard();
    }

    public void GenerateBoard() {
        TextAsset jsonAsset;
        if (currentLevelId < 10) {
            jsonAsset = Resources.Load<TextAsset>("Level_0" + currentLevelId);
        } else {
            jsonAsset = Resources.Load<TextAsset>("Level_" + currentLevelId);
        }

        if (jsonAsset == null) {
            jsonAsset = Resources.Load<TextAsset>("LevelParsed");
        }
        if (jsonAsset == null) return;

        LevelData levelData = JsonUtility.FromJson<LevelData>(jsonAsset.text);
        Vector3 centerOffset = new Vector3(-5.12f, -5.12f, 0f);

        if (gameManager) {
            gameManager.maxMoves = levelData.maxMoves;
            gameManager.remainingMoves = levelData.maxMoves;
        }

        CreateMetalBorderMesh(levelData.borderPixels, centerOffset);

        Dictionary<int, VoronoiCell> spawnedCells = new Dictionary<int, VoronoiCell>();
        Dictionary<int, List<Vector2>> cellVerticesMap = new Dictionary<int, List<Vector2>>();

        foreach (var cellData in levelData.cells) {
            List<Vector2> cleanVertices = GetUniqueVertices(cellData.vertices);
            if (cleanVertices.Count < 3) continue;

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
                int assignedColorId = levelData.allowedPaletteColors.IndexOf("#" + cellData.initialColorHex);

                if (assignedColorId == -1) {
                    assignedColorId = levelData.allowedPaletteColors.IndexOf(cellData.initialColorHex);
                }

                if (assignedColorId == -1) {
                    assignedColorId = 0;
                }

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

    private void CreateMetalBorderMesh(List<Vector2> borderPixels, Vector3 centerOffset) {
        if (borderPixels == null || borderPixels.Count == 0) return;

        GameObject metalObj = new GameObject("StainedGlass_MetalBorder");
        metalObj.transform.parent = this.transform;
        metalObj.transform.position = centerOffset;
        metalObj.transform.position = new Vector3(metalObj.transform.position.x, metalObj.transform.position.y, -1.0f);

        MeshFilter mf = metalObj.AddComponent<MeshFilter>();
        MeshRenderer mr = metalObj.AddComponent<MeshRenderer>();

        Mesh mesh = new Mesh();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        int quadCount = borderPixels.Count;
        Vector3[] vertices = new Vector3[quadCount * 4];
        int[] triangles = new int[quadCount * 6];
        Color[] colors = new Color[quadCount * 4];

        float halfSize = 0.02f;

        for (int i = 0; i < quadCount; i++) {
            Vector2 p = borderPixels[i];
            int vIndex = i * 4;
            int tIndex = i * 6;

            vertices[vIndex + 0] = new Vector3(p.x - halfSize, p.y - halfSize, 0);
            vertices[vIndex + 1] = new Vector3(p.x + halfSize, p.y - halfSize, 0);
            vertices[vIndex + 2] = new Vector3(p.x + halfSize, p.y + halfSize, 0);
            vertices[vIndex + 3] = new Vector3(p.x - halfSize, p.y + halfSize, 0);

            colors[vIndex + 0] = Color.black;
            colors[vIndex + 1] = Color.black;
            colors[vIndex + 2] = Color.black;
            colors[vIndex + 3] = Color.black;

            triangles[tIndex + 0] = vIndex + 0;
            triangles[tIndex + 1] = vIndex + 2;
            triangles[tIndex + 2] = vIndex + 1;

            triangles[tIndex + 3] = vIndex + 0;
            triangles[tIndex + 4] = vIndex + 3;
            triangles[tIndex + 5] = vIndex + 2;
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.colors = colors;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();

        mf.mesh = mesh;

        Material metalMaterial = new Material(metalicMaterial);
        mr.material = metalMaterial;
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

        int totalVertices = vertices2D.Count + 1;
        Vector3[] vertices = new Vector3[totalVertices];
        Vector2[] uvs = new Vector2[totalVertices];
        Color[] colors = new Color[totalVertices];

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

        vertices[0] = Vector3.zero;
        uvs[0] = new Vector2((centroid.x - minX) / width, (centroid.y - minY) / height);
        colors[0] = Color.white;

        for (int i = 0; i < vertices2D.Count; i++) {
            Vector2 localVertex = vertices2D[i] - centroid;
            Vector2 dir = localVertex.normalized;

            Vector2 adjustedVertex = localVertex + (dir * 0.005f);

            int index = i + 1;
            vertices[index] = new Vector3(adjustedVertex.x, adjustedVertex.y, 0);

            uvs[index] = new Vector2((vertices2D[i].x - minX) / width, (vertices2D[i].y - minY) / height);

            colors[index] = Color.black;
        }

        List<int> triangles = new List<int>();
        int count = vertices2D.Count;
        for (int i = 0; i < count; i++) {
            int current = i + 1;
            int next = (i + 1) % count + 1;

            triangles.Add(0);
            triangles.Add(current);
            triangles.Add(next);
        }

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.colors = colors;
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
                    if (Vector2.Distance(v1, v2) < 0.08f) {
                        sharedVerticesCount++;
                        break;
                    }
                }
            }

            if (sharedVerticesCount >= 2) {
                neighbors.Add(pair.Key);
            }
        }
        return neighbors;
    }
}