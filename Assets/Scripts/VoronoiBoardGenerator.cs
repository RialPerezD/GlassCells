using System.Collections.Generic;
using UnityEngine;

public class VoronoiBoardGenerator : MonoBehaviour {
    public int currentLevelId = 1;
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
            // Limpiamos vértices duplicados del JSON por seguridad
            List<Vector2> cleanVertices = GetUniqueVertices(cellData.vertices);
            if (cleanVertices.Count < 3) continue; // Ignoramos geometrías inválidas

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

            if (ColorUtility.TryParseHtmlString("#" + cellData.initialColorHex, out Color parsedColor)) {
                int assignedColorId = (parsedColor.g > parsedColor.r) ? 1 : 2;

                cellComponent.SetColorData(assignedColorId, parsedColor);
                mr.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                mr.material.color = parsedColor;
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
        Vector3[] vertices = new Vector3[vertices2D.Count];

        for (int i = 0; i < vertices2D.Count; i++) {
            Vector2 localVertex = vertices2D[i] - centroid;
            Vector2 dir = localVertex.normalized;
            Vector2 adjustedVertex = localVertex + (dir * 0.005f);
            vertices[i] = new Vector3(adjustedVertex.x, adjustedVertex.y, 0);
        }

        List<int> triangles = new List<int>();
        for (int i = 1; i < vertices2D.Count - 1; i++) {
            triangles.Add(0);
            triangles.Add(i);
            triangles.Add(i + 1);
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateNormals();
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
                    // Comprobamos si las coordenadas de los vertices coinciden (con pequeña tolerancia)
                    if (Vector2.Distance(v1, v2) < 0.08f) {
                        sharedVerticesCount++;
                        break;
                    }
                }
            }

            // Si comparten 2 o más vertices, comparten una arista y son vecinos directos
            if (sharedVerticesCount >= 2) {
                neighbors.Add(pair.Key);
            }
        }
        return neighbors;
    }
}