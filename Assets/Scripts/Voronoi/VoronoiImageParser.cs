using UnityEngine;
using System.Collections.Generic;
using System.IO;


[System.Serializable]
public class CellDataExport {
    public int id;
    public string initialColorHex;
    public List<Vector2> vertices;
    public List<int> neighborIds;
}

[System.Serializable]
public class LevelDataExport {
    public int levelId;
    public int maxMoves;
    public List<string> allowedPaletteColors;
    public List<CellDataExport> cells;
}
public class VoronoiImageParser : MonoBehaviour {
    public Texture2D sourceImage;

    void Start() { ParseAndSaveLevel(); }

    [ContextMenu("Parse Image to JSON")]
    public void ParseAndSaveLevel() {
        Debug.Log("Parseando nivel.");

        if (sourceImage == null) return;

        int width = sourceImage.width;
        int height = sourceImage.height;
        Color32[] pixels = sourceImage.GetPixels32();

        bool[,] visited = new bool[width, height];
        List<CellDataExport> cells = new List<CellDataExport>();
        int cellIdCounter = 0;

        for (int y = 0; y < height; y++) {
            for (int x = 0; x < width; x++) {
                int index = y * width + x;
                Color32 c = pixels[index];

                if (!visited[x, y] && !IsBorderOrDot(c)) {
                    List<Vector2Int> regionPixels = new List<Vector2Int>();
                    Color32 initialColor = c;

                    Queue<Vector2Int> queue = new Queue<Vector2Int>();
                    queue.Enqueue(new Vector2Int(x, y));
                    visited[x, y] = true;

                    while (queue.Count > 0) {
                        Vector2Int p = queue.Dequeue();
                        regionPixels.Add(p);

                        Vector2Int[] neighbors = new Vector2Int[]
                        {
                            new Vector2Int(p.x + 1, p.y),
                            new Vector2Int(p.x - 1, p.y),
                            new Vector2Int(p.x, p.y + 1),
                            new Vector2Int(p.x, p.y - 1)
                        };

                        foreach (var n in neighbors) {
                            if (n.x >= 0 && n.x < width && n.y >= 0 && n.y < height) {
                                int nIndex = n.y * width + n.x;
                                Color32 nc = pixels[nIndex];

                                if (!visited[n.x, n.y] && !IsBorderOrDot(nc) && IsSimilarColor(initialColor, nc)) {
                                    visited[n.x, n.y] = true;
                                    queue.Enqueue(n);
                                }
                            }
                        }
                    }

                    if (regionPixels.Count > 15) {
                        CellDataExport cellData = new CellDataExport();
                        cellData.id = cellIdCounter++;
                        cellData.initialColorHex = ColorUtility.ToHtmlStringRGB(initialColor);
                        cellData.vertices = ExtractBoundingVertices(regionPixels);
                        cells.Add(cellData);
                    }
                }
            }
        }

        LevelDataExport level = new LevelDataExport();
        level.levelId = 1;
        level.maxMoves = 5;
        level.allowedPaletteColors = new List<string> { "#66A398", "#D9CC68" };
        level.cells = cells;

        string json = JsonUtility.ToJson(level, true);
        File.WriteAllText(Application.dataPath + "/Resources/Level_01.json", json);
        Debug.Log("Nivel parseado correctamente en Resources/Level_01.json");
    }

    private bool IsBorderOrDot(Color32 c) {
        return c.r < 50 && c.g < 50 && c.b < 50;
    }

    private bool IsSimilarColor(Color32 c1, Color32 c2) {
        int threshold = 40;
        return Mathf.Abs(c1.r - c2.r) < threshold &&
               Mathf.Abs(c1.g - c2.g) < threshold &&
               Mathf.Abs(c1.b - c2.b) < threshold;
    }

    private List<Vector2> ExtractBoundingVertices(List<Vector2Int> regionPixels) {
        List<Vector2> simpleVertices = new List<Vector2>();
        if (regionPixels.Count == 0) return simpleVertices;

        float sumX = 0;
        float sumY = 0;
        foreach (var p in regionPixels) {
            sumX += p.x;
            sumY += p.y;
        }
        Vector2 center = new Vector2(sumX / regionPixels.Count, sumY / regionPixels.Count);

        regionPixels.Sort((a, b) => {
            float angleA = Mathf.Atan2(a.y - center.y, a.x - center.x);
            float angleB = Mathf.Atan2(b.y - center.y, b.x - center.x);
            return angleA.CompareTo(angleB);
        });

        int step = Mathf.Max(1, regionPixels.Count / 8);
        for (int i = 0; i < regionPixels.Count; i += step) {
            simpleVertices.Add(new Vector2(regionPixels[i].x / 100f, regionPixels[i].y / 100f));
        }

        return simpleVertices;
    }
}