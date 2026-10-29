using System.Collections.Generic;
using UnityEngine;

public class ColorPropagationSystem : MonoBehaviour {
    [SerializeField] public Dictionary<int, VoronoiCell> cellLookup = new Dictionary<int, VoronoiCell>();

    public void Reset() {
        cellLookup.Clear();
    }

    public void RegisterCell(VoronoiCell cell) {
        if (!cellLookup.ContainsKey(cell.cellId)) {
            cellLookup.Add(cell.cellId, cell);
        }
    }

    public void PropagateColor(VoronoiCell startCell, int targetColorId, Color targetVisualColor) {
        if (startCell.colorId == targetColorId) return;

        int initialColorId = startCell.colorId;
        List<VoronoiCell> connectedRegion = GetConnectedCells(startCell, initialColorId);

        foreach (var cell in connectedRegion) {
            cell.SetColorData(targetColorId, targetVisualColor);
        }
    }

    public List<VoronoiCell> GetConnectedCells(VoronoiCell startCell, int initialColorId) {
        List<VoronoiCell> connected = new List<VoronoiCell>();
        HashSet<VoronoiCell> visited = new HashSet<VoronoiCell>();
        Queue<VoronoiCell> queue = new Queue<VoronoiCell>();

        queue.Enqueue(startCell);
        visited.Add(startCell);

        while (queue.Count > 0) {
            VoronoiCell current = queue.Dequeue();
            connected.Add(current);

            foreach (int neighborId in current.neighborIds) {
                if (cellLookup.ContainsKey(neighborId)) {
                    VoronoiCell neighborCell = cellLookup[neighborId];
                    if (!visited.Contains(neighborCell) && neighborCell.colorId == initialColorId) {
                        visited.Add(neighborCell);
                        queue.Enqueue(neighborCell);
                    }
                }
            }
        }

        return connected;
    }
}