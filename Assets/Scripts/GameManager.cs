using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour {
    public static GameManager Instance;
    public ColorPropagationSystem propagationSystem;
    public int maxMoves = -1;
    public int remainingMoves = -1;

    public int selectedColorId = -1;
    public Color selectedVisualColor = Color.white;

    public IngameMenu ingameMenu;

    public bool isInMenu = false;

    private bool isPropagating = false;

    public string previousSceneName;

    void Awake() {
        if (Instance == null) {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        } else {
            Destroy(gameObject);
        }
    }

    void Start() {
        FindSceneReferences();
    }

    private void FindSceneReferences() {
        propagationSystem = Object.FindAnyObjectByType<ColorPropagationSystem>();
        ingameMenu = Object.FindAnyObjectByType<IngameMenu>();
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
            isPropagating
            ||
            clickedCell.colorId == selectedColorId) return;

        if (selectedColorId == -1) {
            Debug.LogWarning("¡Selecciona un color primero!");
            return;
        }

        isPropagating = true;

        propagationSystem.PropagateColor(clickedCell, selectedColorId, selectedVisualColor, () => {
            remainingMoves--;
            ingameMenu.ChangeTopText();
            CheckWinCondition();

            isPropagating = false;
        });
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
        } else if (remainingMoves <= 0) {
            isInMenu = true;
            remainingMoves = maxMoves;
            ingameMenu.Lose();
        }
    }


    // -- All this sht is for show the levels in main menu --
    public void ChangeSceneWithOrigin(string sceneName) {
        previousSceneName = SceneManager.GetActiveScene().name;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.LoadScene(sceneName);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        StartCoroutine(WaitAndShowMenu());
    }

    private IEnumerator WaitAndShowMenu() {
        yield return null;

        if (previousSceneName.Contains("MainMenu")) {
            FindSceneReferences();
        } else {
            MainMenuManager menuManager = Object.FindAnyObjectByType<MainMenuManager>();
            if (menuManager != null) {
                menuManager.ShowLevels();
            }
        }
    }

    // ------------------------------------------------------
}