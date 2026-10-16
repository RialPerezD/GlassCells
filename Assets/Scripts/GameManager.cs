using UnityEngine;

public class GameManager : MonoBehaviour {
    public static GameManager Instance;
    public ColorPropagationSystem propagationSystem;
    private int remainingMoves = 5;

    void Awake() {
        if (Instance == null) Instance = this;
    }

    void Start() {
        propagationSystem = FindFirstObjectByType<ColorPropagationSystem>();
    }

    public void OnCellClicked(VoronoiCell clickedCell) {
        if (remainingMoves <= 0) return;

        // Definimos un color de prueba por ID (ej. ID 2 = Amarillo/Magenta objetivo)
        int targetColorId = 2;
        Color targetVisualColor = Color.magenta;

        propagationSystem.PropagateColor(clickedCell, targetColorId, targetVisualColor);

        remainingMoves--;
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
            Debug.Log("¡Nivel Completado con Éxito!");
        } else if (remainingMoves <= 0) {
            Debug.Log("¡Derrota! Te has quedado sin movimientos.");
        }
    }
}