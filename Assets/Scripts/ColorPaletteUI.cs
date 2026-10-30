using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class ColorPaletteUI : MonoBehaviour {
    public RectTransform paletteContainer;
    public Material glassMaterial;

    void Start() {
        if (paletteContainer == null) {
            paletteContainer = GetComponent<RectTransform>();
        }

        HorizontalLayoutGroup layout = paletteContainer.GetComponent<HorizontalLayoutGroup>();
        if (layout == null) {
            layout = paletteContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
        }

        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        CreatePaletteButtons();
    }

    void CreatePaletteButtons() {
        ColorPropagationSystem propagationSystem = Object.FindFirstObjectByType<ColorPropagationSystem>();
        if (propagationSystem == null || propagationSystem.cellLookup == null) return;

        Dictionary<int, Color> uniqueColors = new Dictionary<int, Color>();

        foreach (var kvp in propagationSystem.cellLookup) {
            VoronoiCell cell = kvp.Value;
            int id = cell.colorId;
            if (!uniqueColors.ContainsKey(id)) {
                Renderer rend = cell.GetComponent<Renderer>();
                Color cellColor = Color.white;
                if (rend != null && rend.sharedMaterial != null) {
                    if (rend.sharedMaterial.HasProperty("_BaseColor")) {
                        cellColor = rend.sharedMaterial.GetColor("_BaseColor");
                    }
                }

                uniqueColors[id] = cellColor;
            }
        }

        int totalButtons = uniqueColors.Count;
        if (totalButtons == 0) return;

        float containerWidth = paletteContainer.rect.width;
        float maxButtonSize = 350f;
        float minSpacing = 40f;

        float availableWidthForButtons = containerWidth - (minSpacing * (totalButtons - 1));
        float calculatedSize = availableWidthForButtons / totalButtons;

        float buttonSize = Mathf.Min(maxButtonSize, calculatedSize);
        float dynamicSpacing = totalButtons > 1 ? Mathf.Max(10f, (containerWidth - (buttonSize * totalButtons)) / (totalButtons - 1)) : 0f;

        HorizontalLayoutGroup layout = paletteContainer.GetComponent<HorizontalLayoutGroup>();
        if (layout != null) {
            layout.spacing = dynamicSpacing;
        }

        Sprite whiteSprite = Resources.Load<Sprite>("WhiteSquare");

        foreach (var pair in uniqueColors) {
            int id = pair.Key;
            Color col = pair.Value;

            GameObject btnObj = new GameObject("ColorBtn_" + id, typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(paletteContainer, false);

            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(buttonSize, buttonSize);

            Image img = btnObj.GetComponent<Image>();
            if (whiteSprite != null) {
                img.sprite = whiteSprite;
            }

            if (glassMaterial != null) {
                img.material = new Material(glassMaterial);
                if (img.material.HasProperty("_BaseColor")) {
                    img.material.SetColor("_BaseColor", col);
                }
            } else {
                img.color = col;
            }

            btnObj.GetComponent<Button>().onClick.AddListener(() => {
                GameManager.Instance.SelectColor(id, col);
            });
        }
    }
}