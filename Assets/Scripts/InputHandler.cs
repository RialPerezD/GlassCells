using UnityEngine;
using UnityEngine.InputSystem;

public class InputHandler : MonoBehaviour {
    void Update() {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) {
            Debug.Log("1. Click izquierdo detectado.");

            Vector2 mousePos = Mouse.current.position.ReadValue();
            Ray ray = Camera.main.ScreenPointToRay(mousePos);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit)) {
                Debug.Log("2. El raycast chocó con: " + hit.collider.gameObject.name);

                VoronoiCell clickedCell = hit.collider.GetComponent<VoronoiCell>();
                if (clickedCell != null) {
                    Debug.Log("3. La celda tiene el script VoronoiCell (ID: " + clickedCell.cellId + ").");

                    if (GameManager.Instance != null) {
                        Debug.Log("4. GameManager encontrado. Ejecutando OnCellClicked.");
                        GameManager.Instance.OnCellClicked(clickedCell);
                    } else {
                        Debug.LogError("ERROR: GameManager.Instance es NULL en la escena.");
                    }
                } else {
                    Debug.LogError("ERROR: El objeto golpeado NO tiene el componente VoronoiCell.");
                }
            } else {
                Debug.LogWarning("ADVERTENCIA: El raycast no chocó con ningún colisionador.");
            }
        }
    }
}