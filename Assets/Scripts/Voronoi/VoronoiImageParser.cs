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
        int cellIdCounter = 0;

        Debug.Log("Bucle gordo");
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

                    if (regionPixels.Count > minimalRegionPixelSize) {
                        // Calcular el color promedio de toda la region para evitar variaciones por compresion o bordes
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

                        // Forzar a color exacto de paleta mediante umbral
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
        level.allowedPaletteColors = new List<string> { "#66A398", "#D9CC68" };
        level.cells = cells;

        Debug.Log("Creo la salida");
        string json = JsonUtility.ToJson(level, true);
        File.WriteAllText(Application.dataPath + "/Resources/Level_01.json", json);
        Debug.Log("Nivel parseado y limpiado correctamente en Resources/Level_01.json");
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
        // Definicion de los colores maestros
        Color32 masterGreen = new Color32(102, 163, 152, 255);
        Color32 masterYellow = new Color32(217, 204, 104, 255);

        // Se calcula la distancia euclidea al cuadrado para cada uno
        float distGreen = Mathf.Pow(c.r - masterGreen.r, 2) + Mathf.Pow(c.g - masterGreen.g, 2) + Mathf.Pow(c.b - masterGreen.b, 2);
        float distYellow = Mathf.Pow(c.r - masterYellow.r, 2) + Mathf.Pow(c.g - masterYellow.g, 2) + Mathf.Pow(c.b - masterYellow.b, 2);

        // El umbral maximo de tolerancia (se puede subir o bajar si hace falta, ej: 10000 o 20000)
        float threshold = 30000f;

        if (distGreen < distYellow && distGreen < threshold) {
            return masterGreen;
        } else if (distYellow <= distGreen && distYellow < threshold) {
            return masterYellow;
        }

        // Si por lo que sea cae fuera de rango, se devuelve el promedio original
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
}