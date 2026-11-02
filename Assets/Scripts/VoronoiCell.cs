using System.Collections.Generic;
using UnityEngine;

public class VoronoiCell : MonoBehaviour {
    public int cellId;
    public int colorId;
    public Color currentColor;
    public List<int> neighborIds = new List<int>();

    private MeshRenderer meshRenderer;

    void Awake() {
        meshRenderer = GetComponent<MeshRenderer>();
    }

    public void SetColorData(int newColorId, Color visualColor) {
        colorId = newColorId;
        currentColor = visualColor;
        if (meshRenderer != null) {
            meshRenderer.material.SetColor("_BaseColor", visualColor);
        }
    }

    public Color GetVisualColor() {
        return currentColor;
    }

    public void SetVisualColorOnly(Color newColor) {
        currentColor = newColor;
        if (meshRenderer != null) {
            meshRenderer.material.SetColor("_BaseColor", newColor);
        }
    }
}