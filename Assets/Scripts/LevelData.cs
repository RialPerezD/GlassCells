using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class CellData {
    public int id;
    public string initialColorHex;
    public List<Vector2> vertices;
    public List<int> neighborIds;
}

[Serializable]
public class LevelData {
    public int levelId;
    public int maxMoves;
    public List<string> allowedPaletteColors;
    public List<CellData> cells;
    public List<Vector2> borderPixels;
}