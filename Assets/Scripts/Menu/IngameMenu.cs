using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class IngameMenu : MonoBehaviour {
    [Header("Panels")]
    public GameObject topPanel;
    public GameObject bottomPanel;
    public GameObject pausePanel;
    public GameObject winPanel;
    public GameObject lostPanel;


    [Header("Other references")]
    public GameObject topText;
    public VoronoiBoardGenerator boardGenerator;

    void Start() {
        Resume();
        ChangeTopText();
    }

    public void Resume() {
        GameManager gm = GameManager.Instance;
        if (gm != null) {
            gm.isInMenu = false;
        }

        winPanel.SetActive(false);
        lostPanel.SetActive(false);
        topPanel.SetActive(true);
        bottomPanel.SetActive(true);
        pausePanel.SetActive(false);
    }

    public void Reset() {
        GameManager gm = GameManager.Instance;
        if (gm != null) {
            gm.isInMenu = false;
        }

        boardGenerator.ResetLevel();
        ChangeTopText();
        Resume();
    }

    public void Pause() {
        GameManager gm = GameManager.Instance;
        if (gm != null) {
            gm.isInMenu = true;
        }

        winPanel.SetActive(false);
        lostPanel.SetActive(false);
        topPanel.SetActive(false);
        bottomPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    public void Leave() {
        SceneManager.LoadScene("Scenes/MainMenu");
    }

    public void Win() {
        winPanel.SetActive(true);
        lostPanel.SetActive(false);
        topPanel.SetActive(false);
        bottomPanel.SetActive(false);
        pausePanel.SetActive(false);
    }

    public void Lose() {
        lostPanel.SetActive(true);
        winPanel.SetActive(false);
        topPanel.SetActive(false);
        bottomPanel.SetActive(false);
        pausePanel.SetActive(false);
    }

    public void ChangeTopText() {
        if (topText != null) {
            GameManager gm = GameManager.Instance;
            if (gm != null) {
                topText.GetComponent<TextMeshProUGUI>().text = "" + gm.remainingMoves;
            }
        }
    }
}
