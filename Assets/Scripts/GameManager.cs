using UnityEngine;

public class GameManager : MonoBehaviour {
    public static GameManager Instance;
    public ColorPropagationSystem propagationSystem;
    public int maxMoves = -1;
    public int remainingMoves = -1;

    public int selectedColorId = -1;
    public Color selectedVisualColor = Color.white;

    public IngameMenu ingameMenu;

    public bool isInMenu = false;

    void Awake() {
        if (Instance == null) {
            Instance = this;
        } else {
            Destroy(gameObject);
        }
    }

    void Start() {
        if (propagationSystem == null) {
            propagationSystem = Object.FindFirstObjectByType<ColorPropagationSystem>();
        }
    }

    public void SelectColor(int colorId, Color visualColor) {
        selectedColorId = colorId;
        selectedVisualColor = visualColor;
    }

    public void OnCellClicked(VoronoiCell clickedCell) {
        if (remainingMoves <= 0
            ||
            isInMenu
            ||
            clickedCell.colorId == selectedColorId) return;

        if (selectedColorId == -1) {
            Debug.LogWarning("¡Selecciona un color primero!");
            return;
        }

        propagationSystem.PropagateColor(clickedCell, selectedColorId, selectedVisualColor);

        remainingMoves--;
        ingameMenu.ChangeTopText();

        CheckWinCondition();
    }

    private void CheckWinCondition() {
        bool allSameColor = true;
        int firstColorId = -1;
        bool first = true;

        foreach (var cell in propagationSystem.cellLookup.Values) {
            if (first) {
                firstColorId = cell.colorId;
                first = false;
            } else if (cell.colorId != firstColorId) {
                allSameColor = false;
                break;
            }
        }

        if (allSameColor) {
            isInMenu = true;
            remainingMoves = maxMoves;
            ingameMenu.Win();
            //Debug.Log("¡Nivel Completado con Exito!");
        } else if (remainingMoves <= 0) {
            isInMenu = true;
            remainingMoves = maxMoves;
            ingameMenu.Lose();
            //Debug.Log("¡Derrota! Te has quedado sin movimientos.");
        }
    }
}