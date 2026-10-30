using UnityEngine;
using System.Collections.Generic;
using System.IO;

public class VoronoiImageParser : MonoBehaviour {
    public Texture2D sourceImage;
    public int minimalRegionPixelSize = 220;

    void Start() { ParseAndSaveLevel(); }

    [ContextMenu("Parse Image to JSON")]
    public void ParseAndSaveLevel() {
        Debug.Log("Empezamos parseo");
        if (sourceImage == null) return;

        int width = sourceImage.width;
        int height = sourceImage.height;
        Color32[] pixels = sourceImage.GetPixels32();

        bool[,] visited = new bool[width, height];
        List<CellDataExport> cells = new List<CellDataExport>();
        List<Vector2> borderPixels = new List<Vector2>();
        int cellIdCounter = 0;

        Debug.Log("Bucle gordo");
        for (int y = 0; y < height; y++) {
            for (int x = 0; x < width; x++) {
                int index = y * width + x;
                Color32 c = pixels[index];

                if (IsBorderOrDot(c)) {
                    borderPixels.Add(new Vector2((float)x / 100f, (float)y / 100f));
                }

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

                    if (regionPixels.Count > minimalRegionPixelSize) {
                        long totalR = 0, totalG = 0, totalB = 0;
                        foreach (var p in regionPixels) {
                            Color32 pxColor = pixels[p.y * width + p.x];
                            totalR += pxColor.r;
                            totalG += pxColor.g;
                            totalB += pxColor.b;
                        }
                        Color32 averageColor = new Color32(
                            (byte)(totalR / regionPixels.Count),
                            (byte)(totalG / regionPixels.Count),
                            (byte)(totalB / regionPixels.Count),
                            255
                        );

                        Color32 cleanColor = SnapToMasterPalette(averageColor);

                        CellDataExport cellData = new CellDataExport();
                        cellData.id = cellIdCounter++;
                        cellData.initialColorHex = ColorUtility.ToHtmlStringRGB(cleanColor);
                        cellData.vertices = CalculateConvexHull(regionPixels, width);
                        cells.Add(cellData);
                    }
                }
            }
        }

        Debug.Log("Creo el data");
        LevelDataExport level = new LevelDataExport();
        level.levelId = 1;
        level.maxMoves = 5;
        level.allowedPaletteColors = new List<string> { "#66A398", "#D9CC68", "66BEF7", "CE66F7", "F72F2F", "FF008E" };
        level.cells = cells;
        level.borderPixels = borderPixels;

        Debug.Log("Creo la salida");
        string json = JsonUtility.ToJson(level, true);
        File.WriteAllText(Application.dataPath + "/Resources/Level_NN.json", json);
        Debug.Log("Nivel parseado y limpiado correctamente en Resources/Level_NN.json");
    }

    private bool IsBorderOrDot(Color32 c) {
        return c.r < 70 && c.g < 70 && c.b < 70;
    }

    private bool IsSimilarColor(Color32 c1, Color32 c2) {
        int threshold = 35;
        return Mathf.Abs(c1.r - c2.r) < threshold &&
               Mathf.Abs(c1.g - c2.g) < threshold &&
               Mathf.Abs(c1.b - c2.b) < threshold;
    }

    private List<Vector2> CalculateConvexHull(List<Vector2Int> points, int imageWidth) {
        List<Vector2> hull = new List<Vector2>();
        if (points.Count < 3) return hull;

        Vector2Int start = points[0];
        foreach (var p in points) {
            if (p.x < start.x || (p.x == start.x && p.y < start.y))
                start = p;
        }

        Vector2Int current = start;
        do {
            Vector2Int next = points[0];
            foreach (var p in points) {
                if (p.Equals(current)) continue;
                int cross = CrossProduct(current, next, p);
                if (next.Equals(current) || cross > 0 || (cross == 0 && Vector2Int.Distance(current, p) > Vector2Int.Distance(current, next))) {
                    next = p;
                }
            }
            current = next;

            hull.Add(new Vector2((float)current.x / 100f, (float)current.y / 100f));
        }
        while (!current.Equals(start) && hull.Count < points.Count);

        return hull;
    }

    private int CrossProduct(Vector2Int a, Vector2Int b, Vector2Int c) {
        return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    }

    private Color32 SnapToMasterPalette(Color32 c) {
        Color32 masterGreen = new Color32(102, 163, 152, 255);      // #66a398
        Color32 masterOrange = new Color32(217, 204, 104, 255);     // #d9cc68
        Color32 masterBlue = new Color32(102, 190, 247, 255);       // #66bef7
        Color32 masterPurple = new Color32(206, 102, 247, 255);     // #ce66f7
        Color32 masterRed = new Color32(247, 47, 47, 255);          // #f72f2f
        Color32 masterPink = new Color32(255, 0, 142, 255);         // #ff008e

        float distGreen = Mathf.Pow(c.r - masterGreen.r, 2) + Mathf.Pow(c.g - masterGreen.g, 2) + Mathf.Pow(c.b - masterGreen.b, 2);
        float distOrange = Mathf.Pow(c.r - masterOrange.r, 2) + Mathf.Pow(c.g - masterOrange.g, 2) + Mathf.Pow(c.b - masterOrange.b, 2);
        float distBlue = Mathf.Pow(c.r - masterBlue.r, 2) + Mathf.Pow(c.g - masterBlue.g, 2) + Mathf.Pow(c.b - masterBlue.b, 2);
        float distPurple = Mathf.Pow(c.r - masterPurple.r, 2) + Mathf.Pow(c.g - masterPurple.g, 2) + Mathf.Pow(c.b - masterPurple.b, 2);
        float distRed = Mathf.Pow(c.r - masterRed.r, 2) + Mathf.Pow(c.g - masterRed.g, 2) + Mathf.Pow(c.b - masterRed.b, 2);
        float distPink = Mathf.Pow(c.r - masterPink.r, 2) + Mathf.Pow(c.g - masterPink.g, 2) + Mathf.Pow(c.b - masterPink.b, 2);

        float minDistance = distGreen;
        Color32 closestColor = masterGreen;

        if (distOrange < minDistance) {
            minDistance = distOrange;
            closestColor = masterOrange;
        }
        if (distBlue < minDistance) {
            minDistance = distBlue;
            closestColor = masterBlue;
        }
        if (distPurple < minDistance) {
            minDistance = distPurple;
            closestColor = masterPurple;
        }
        if (distRed < minDistance) {
            minDistance = distRed;
            closestColor = masterRed;
        }
        if (distPink < minDistance) {
            minDistance = distPink;
            closestColor = masterPink;
        }

        float threshold = 30000f;

        if (minDistance < threshold) {
            return closestColor;
        }

        return c;
    }
}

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
    public List<Vector2> borderPixels;
}