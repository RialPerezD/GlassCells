using System;
using System.Collections;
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

    public void PropagateColor(VoronoiCell startCell, int targetColorId, Color targetVisualColor, Action onComplete = null) {
        StartCoroutine(PropagateColorRoutine(startCell, targetColorId, targetVisualColor, onComplete));
    }

    private IEnumerator PropagateColorRoutine(VoronoiCell startCell, int targetColorId, Color targetVisualColor, Action onComplete) {
        if (startCell.colorId == targetColorId) {
            onComplete?.Invoke();
            yield break;
        }

        int initialColorId = startCell.colorId;
        HashSet<VoronoiCell> visited = new HashSet<VoronoiCell>();
        Queue<VoronoiCell> currentQueue = new Queue<VoronoiCell>();
        Queue<VoronoiCell> nextQueue = new Queue<VoronoiCell>();

        currentQueue.Enqueue(startCell);
        visited.Add(startCell);

        while (currentQueue.Count > 0) {
            nextQueue.Clear();

            List<IEnumerator> cellTransitions = new List<IEnumerator>();

            foreach (var cell in currentQueue) {
                cellTransitions.Add(AnimateCellColor(cell, targetColorId, targetVisualColor, 0.2f));

                foreach (int neighborId in cell.neighborIds) {
                    if (cellLookup.ContainsKey(neighborId)) {
                        VoronoiCell neighborCell = cellLookup[neighborId];
                        if (!visited.Contains(neighborCell) && neighborCell.colorId == initialColorId) {
                            visited.Add(neighborCell);
                            nextQueue.Enqueue(neighborCell);
                        }
                    }
                }
            }

            YieldInstruction parallelRoutine = StartCoroutine(RunParallel(cellTransitions));
            yield return parallelRoutine;

            var temp = currentQueue;
            currentQueue = nextQueue;
            nextQueue = temp;

            yield return new WaitForSeconds(0.1f);
        }

        // Once the propagation is complete, invoke the callback
        onComplete?.Invoke();
    }

    private IEnumerator AnimateCellColor(VoronoiCell cell, int targetColorId, Color targetVisualColor, float duration) {
        Color startColor = cell.GetVisualColor();
        float elapsed = 0f;

        cell.colorId = targetColorId;

        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Color currentColor = Color.Lerp(startColor, targetVisualColor, t);
            cell.SetVisualColorOnly(currentColor);
            yield return null;
        }

        cell.SetColorData(targetColorId, targetVisualColor);
    }

    private IEnumerator RunParallel(List<IEnumerator> routines) {
        List<Coroutine> activeCoroutines = new List<Coroutine>();
        foreach (var routine in routines) {
            activeCoroutines.Add(StartCoroutine(routine));
        }
        foreach (var coro in activeCoroutines) {
            yield return coro;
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