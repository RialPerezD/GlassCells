using UnityEngine;
using UnityEngine.InputSystem;

public class InputHandler : MonoBehaviour {

    private bool debug = false;

    void Update() {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) {

            if (debug) {
                Debug.Log("1. Click izquierdo detectado.");
            }

            Vector2 mousePos = Mouse.current.position.ReadValue();
            Ray ray = Camera.main.ScreenPointToRay(mousePos);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit)) {
                if (debug) {
                    Debug.Log("2. El raycast choco con: " + hit.collider.gameObject.name);
                }

                VoronoiCell clickedCell = hit.collider.GetComponent<VoronoiCell>();
                if (clickedCell != null) {
                    if (debug) {
                        Debug.Log("3. La celda tiene el script VoronoiCell (ID: " + clickedCell.cellId + ").");
                    }

                    if (GameManager.Instance != null) {
                        if (debug) {
                            Debug.Log("4. GameManager encontrado. Ejecutando OnCellClicked.");
                        }

                        GameManager.Instance.OnCellClicked(clickedCell);
                    } else {
                        if (debug) {
                            Debug.LogError("ERROR: GameManager.Instance es NULL en la escena.");
                        }
                    }
                } else {
                    if (debug) {
                        Debug.LogError("ERROR: El objeto golpeado NO tiene el componente VoronoiCell.");
                    }
                }
            } else {
                if (debug) {
                    Debug.LogWarning("ADVERTENCIA: El raycast no choco con ningun colisionador.");
                }
            }
        }
    }
}