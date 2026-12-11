using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Shared lane and local turn-based multiplayer.
public class BowlingGame : MonoBehaviour
{
    [Header("Pins in scene (empty = find automatically)")]
    [SerializeField] private BowlingPin[] pins;
    [SerializeField] private float minimumFallAngle = 45f;
    [SerializeField] private bool showScoreOnScreen = true;

    [SerializeField] private TMPro.TextMeshProUGUI text;

    private struct PinStart
    {
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 up;
        public Rigidbody body;
    }

    private PinStart[] starts;
    private bool[] countedInCurrentRack;
    private readonly List<PlayerState> players = new List<PlayerState>();
    private int currentPlayerIndex;
    private int pinsRemaining = 10;
    private bool finished;
    private string lastMessage = "Choose the number of players";
    private PlayerSelection selection;
    private BallReturn ballReturn;

    public bool IsGameRunning => players.Count > 0 && !finished;
    private PlayerState CurrentPlayer => players[currentPlayerIndex];

    private void Awake()
    {
        if (pins == null || pins.Length == 0)
            pins = FindObjectsByType<BowlingPin>(FindObjectsSortMode.None);

        starts = new PinStart[pins.Length];
        countedInCurrentRack = new bool[pins.Length];
        for (int i = 0; i < pins.Length; i++)
        {
            if (pins[i] == null) continue;
            starts[i].position = pins[i].transform.position;
            starts[i].rotation = pins[i].transform.rotation;
            starts[i].up = pins[i].transform.up;
            pins[i].SetFallAngle(minimumFallAngle);
            starts[i].body = pins[i].GetComponent<Rigidbody>();
        }
    }

    private void Start()
    {
        if (pins.Length != 10)
            Debug.LogWarning("BowlingGame: Expected 10 pins. Found: " + pins.Length);
        ballReturn = FindFirstObjectByType<BallReturn>();
        if (ballReturn != null) ballReturn.SetGameActive(false);

        selection = GetComponent<PlayerSelection>();
        if (selection == null) selection = gameObject.AddComponent<PlayerSelection>();
        selection.Initialize(this);
        RefreshScore();
    }

    public bool StartGame(int playerCount)
    {
        if (IsGameRunning || playerCount < 1 || playerCount > 4 || pins.Length != 10)
            return false;
        foreach (BowlingPin pin in pins)
            if (pin == null) return false;
        players.Clear();
        for (int i = 0; i < playerCount; i++)
            players.Add(new PlayerState(i + 1));
        currentPlayerIndex = 0;
        finished = false;
        lastMessage = "Ready for the first roll";
        ResetAllPins();
        if (ballReturn != null) ballReturn.SetGameActive(true);
        RefreshScore();
        return true;
    }

    private bool IsFallen(int i)
    {
        return pins[i] != null && pins[i].gameObject.activeSelf &&
               Vector3.Angle(pins[i].transform.up, starts[i].up) >= minimumFallAngle;
    }

    // Used by BallReturn to let moving pins settle before scoring.
    public bool ArePinsSettled()
    {
        for (int i = 0; i < pins.Length; i++)
        {
            if (pins[i] == null || !pins[i].gameObject.activeInHierarchy) continue;
            Rigidbody rb = starts[i].body;
            if (rb == null || rb.IsSleeping()) continue;
            if (rb.linearVelocity.sqrMagnitude > 0.05f * 0.05f ||
                rb.angularVelocity.sqrMagnitude > 0.15f * 0.15f)
                return false;
        }
        return true;
    }

    // Called once by BallReturn when a roll is complete.
    public void CompleteRoll()
    {
        if (!IsGameRunning || pins.Length != 10) return;

        int knocked = 0;
        for (int i = 0; i < pins.Length; i++)
        {
            if (countedInCurrentRack[i] || !IsFallen(i)) continue;
            countedInCurrentRack[i] = true;
            knocked++;
        }
        knocked = Mathf.Clamp(knocked, 0, pinsRemaining);
        pinsRemaining -= knocked;

        PlayerState player = CurrentPlayer;
        int frameIndex = player.FrameIndex;
        IReadOnlyList<int> previousFrame = player.CurrentFrame;
        bool spareOnRoll = (previousFrame.Count == 1 && previousFrame[0] != 10 &&
                            previousFrame[0] + knocked == 10) ||
                           (frameIndex == 9 && previousFrame.Count == 2 &&
                            previousFrame[0] == 10 && previousFrame[1] != 10 &&
                            previousFrame[1] + knocked == 10);
        bool turnEnded = player.AddRoll(knocked);
        lastMessage = "P" + player.Number + ": " + knocked + " pins";
        if (spareOnRoll) lastMessage += " - SPARE!";
        else if (knocked == 10) lastMessage += " - STRIKE!";

        if (turnEnded)
        {
            // AddRoll already advanced the personal frame index (except frame 10).
            // A new player always starts with a full rack.
            ResetAllPins();
            AdvancePlayer();
        }
        else
        {
            IReadOnlyList<int> current = player.CurrentFrame;
            bool spare = current.Count == 2 && current[0] != 10 &&
                         current[0] + current[1] == 10;

            // In frame 10 a strike or a spare can require a new rack for a bonus roll.
            if (frameIndex == 9 && (knocked == 10 || spare)) ResetAllPins();
            else HideFallenPins();
        }
        RefreshScore();
    }

    private void AdvancePlayer()
    {
        for (int i = 1; i <= players.Count; i++)
        {
            int next = (currentPlayerIndex + i) % players.Count;
            if (!players[next].Finished)
            {
                currentPlayerIndex = next;
                return;
            }
        }
        finished = true;
        lastMessage = WinnerText();
        if (ballReturn != null) ballReturn.SetGameActive(false);
        if (selection != null) selection.ShowMenu(true);
    }

    private string WinnerText()
    {
        int best = -1;
        List<string> winners = new List<string>();
        foreach (PlayerState player in players)
        {
            int score = player.GetTotalScore();
            if (score > best)
            {
                best = score;
                winners.Clear();
            }
            if (score == best) winners.Add("P" + player.Number);
        }
        if (players.Count == 1) return "Final score: " + best;
        return (winners.Count > 1 ? "Tie: " : "Winner: ") +
            string.Join(", ", winners) + " (" + best + ")";
    }

    private void HideFallenPins()
    {
        for (int i = 0; i < pins.Length; i++)
            if (countedInCurrentRack[i] && pins[i] != null)
                pins[i].gameObject.SetActive(false);
    }

    private void ResetAllPins()
    {
        for (int i = 0; i < pins.Length; i++)
        {
            countedInCurrentRack[i] = false;
            if (pins[i] == null) continue;
            GameObject pin = pins[i].gameObject;
            pin.SetActive(true);
            Rigidbody rb = starts[i].body;
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.position = starts[i].position;
                rb.rotation = starts[i].rotation;
                rb.Sleep();
            }
            pins[i].transform.SetPositionAndRotation(starts[i].position, starts[i].rotation);
        }
        pinsRemaining = 10;
    }

    // Preserved public method: score of the currently selected player.
    public int GetTotalScore()
    {
        return players.Count == 0 ? 0 : CurrentPlayer.GetTotalScore();
    }

    private string ScoreText()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("BOWLING - 10 FRAMES");
        if (players.Count == 0)
        {
            sb.AppendLine("Choose 1-4 players in the menu.");
            return sb.ToString();
        }
        if (finished) sb.AppendLine("GAME OVER");
        else sb.AppendLine("Player " + CurrentPlayer.Number + " | Frame " +
            (CurrentPlayer.FrameIndex + 1) + "/10 | Roll " +
            (CurrentPlayer.CurrentFrame.Count + 1));
        sb.AppendLine(lastMessage);
        foreach (PlayerState player in players)
        {
            sb.Append(!finished && player == CurrentPlayer ? "> " : "  ");
            sb.Append("P").Append(player.Number).Append(": ").Append(player.GetTotalScore());
            if (player.Finished) sb.Append(" (done)");
            sb.AppendLine();
            // Compact scoreboard, split over two lines to fit the existing screen.
            for (int start = 0; start < 10; start += 5)
            {
                sb.Append(start + 1).Append("-").Append(start + 5).Append(": ");
                for (int f = start; f < start + 5; f++)
                {
                    if (f != start) sb.Append(" | ");
                    sb.Append(player.FrameText(f));
                }
                sb.AppendLine();
            }
        }
        return sb.ToString().TrimEnd();
    }

    private void RefreshScore()
    {
        if (!showScoreOnScreen || text == null) return;
        text.enableAutoSizing = true;
        text.fontSizeMin = 6;
        text.fontSizeMax = 12;
        text.text = ScoreText();
    }
}
