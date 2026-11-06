using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class MainMenuManager : MonoBehaviour {
    [Header("Panels")]
    public GameObject mainMenuPanel;
    public GameObject levelsPanel;
    public GameObject optionsPanel;
    public GameObject creditsPanel;
    public Material backgroundMaterial;

    [Header("Levels Grid")]
    public Transform gridContainer;
    public GameObject levelButtonPrefab;

    [Header("Options References")]
    public Toggle musicToggle;

    void Start() {
        // Show main menu on start
        ShowMainMenu();

        // Load saved option values
        bool savedMusic = PlayerPrefs.GetInt("GameMusic", 1) == 1;

        if (musicToggle != null) {
            musicToggle.isOn = savedMusic;
            musicToggle.onValueChanged.AddListener(SetMusic);
        }

        // Generate the 4x4 level grid automatically
        GenerateLevelGrid();
    }

    // --- Panel Navigation ---
    public void ShowMainMenu() {
        mainMenuPanel.SetActive(true);
        levelsPanel.SetActive(false);
        optionsPanel.SetActive(false);
        creditsPanel.SetActive(false);
    }

    public void ShowLevels() {
        mainMenuPanel.SetActive(false);
        levelsPanel.SetActive(true);
        optionsPanel.SetActive(false);
        creditsPanel.SetActive(false);
    }

    public void ShowOptions() {
        mainMenuPanel.SetActive(false);
        levelsPanel.SetActive(false);
        optionsPanel.SetActive(true);
        creditsPanel.SetActive(false);
    }

    public void ShowCredits() {
        mainMenuPanel.SetActive(false);
        levelsPanel.SetActive(false);
        optionsPanel.SetActive(false);
        creditsPanel.SetActive(true);
    }

    // --- Open LinkedIn ---
    public void OpenLinkedInAbout() {
        Application.OpenURL("https://www.linkedin.com/in/david-rial-perez-b59b50189/");
    }
    public void OpenLinkedInMusician() {
        Application.OpenURL("https://www.linkedin.com/in/facundo-castenetto-44b2803b9/");
    }

    // --- Generate 4x4 Level Grid ---
    void GenerateLevelGrid() {
        // Clear just in case
        foreach (Transform child in gridContainer) {
            Destroy(child.gameObject);
        }

        // Create 16 buttons (4x4)
        for (int i = 1; i <= 16; i++) {
            GameObject btnObj = new GameObject("LevelBtn_" + i, typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(gridContainer, false);

            // Add text to the button
            GameObject textObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(btnObj.transform, false);

            TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
            tmp.text = i.ToString();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 60;
            tmp.color = Color.orange;

            // Adjust text to fill the button
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;

            // Change background
            Image image = btnObj.GetComponent<Image>();
            image.material = new Material(backgroundMaterial);

            // Configure level button functionality
            int levelIndex = i;
            Button btn = btnObj.GetComponent<Button>();
            btn.onClick.AddListener(() => LoadLevel(levelIndex));
        }
    }

    void LoadLevel(int levelNumber) {
        if (GameManager.Instance != null) {
            GameManager.Instance.ChangeSceneWithOrigin("Scenes/Levels/Level" + levelNumber);
        } else {
            SceneManager.LoadScene("Scenes/Levels/Level" + levelNumber);
        }
    }

    // --- Options ---
    public void SetMusic(bool isActive) {
        int value = isActive ? 1 : 0;
        PlayerPrefs.SetInt("GameMusic", value);

        // Control audio listener or music source based on the toggle
        AudioListener.volume = isActive ? 1f : 0f;
    }

    public void SetVibration(bool isActive) {
        int value = isActive ? 1 : 0;
        PlayerPrefs.SetInt("GameVibration", value);

        if (isActive) {
            Handheld.Vibrate(); // Quick vibration test upon activation
        }
    }

    public void QuitGame() {
        Application.Quit();
        Debug.Log("Quitting game...");
    }
}