using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Reuses the existing Menu Canvas, Slider and Button from SampleScene.
public class PlayerSelection : MonoBehaviour
{
    [SerializeField] private GameObject menuCanvas;
    [SerializeField] private Slider playerSlider;
    [SerializeField] private Button startButton;
    private TMP_Text buttonText;
    private BowlingGame game;
    private bool initialized;
    private bool newGame;

    public bool Initialize(BowlingGame bowlingGame)
    {
        if (initialized) return true;
        game = bowlingGame;
        if (menuCanvas == null) menuCanvas = GameObject.Find("Menu Canvas");
        if (menuCanvas != null)
        {
            if (playerSlider == null) playerSlider = menuCanvas.GetComponentInChildren<Slider>(true);
            if (startButton == null) startButton = menuCanvas.GetComponentInChildren<Button>(true);
        }
        if (menuCanvas == null || playerSlider == null || startButton == null)
        {
            Debug.LogError("PlayerSelection: Menu Canvas, Slider or Button missing. Assign them in Inspector.");
            return false;
        }

        buttonText = startButton.GetComponentInChildren<TMP_Text>(true);
        if (buttonText != null)
        {
            buttonText.enableAutoSizing = true;
            buttonText.fontSizeMin = 10;
            buttonText.fontSizeMax = 24;
        }
        playerSlider.minValue = 1;
        playerSlider.maxValue = 4;
        playerSlider.wholeNumbers = true;
        playerSlider.SetValueWithoutNotify(2);
        playerSlider.onValueChanged.AddListener(OnCountChanged);
        startButton.onClick.AddListener(OnStartClicked);
        initialized = true;
        ShowMenu(false);
        return true;
    }

    public void ShowMenu(bool afterGame)
    {
        if (!initialized) return;
        newGame = afterGame;
        menuCanvas.SetActive(true);
        OnCountChanged(playerSlider.value);
    }

    private void OnCountChanged(float value)
    {
        int count = Mathf.RoundToInt(value);
        if (buttonText != null)
            buttonText.text = (newGame ? "New game: " : "Start: ") + count +
                (count == 1 ? " player" : " players");
    }

    private void OnStartClicked()
    {
        if (game.StartGame(Mathf.RoundToInt(playerSlider.value)))
            menuCanvas.SetActive(false);
    }

    private void OnDestroy()
    {
        if (playerSlider != null) playerSlider.onValueChanged.RemoveListener(OnCountChanged);
        if (startButton != null) startButton.onClick.RemoveListener(OnStartClicked);
    }
}
