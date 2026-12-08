using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class BallReturn : MonoBehaviour
{

    [SerializeField] public GameObject ball;
    [SerializeField] public Transform returnPos;
    [SerializeField] public float time;

    private Rigidbody ballRB;
    private XRGrabInteractable grabInteractable;
    private BowlingGame game;
    private bool timerActive = false;
    private bool outsideReturnArea;
    private float counter;
    private float settledTime;
    private const float RequiredSettledTime = 0.3f;
    private const float MaxExtraTime = 5f;

    void Awake()
    {
        if (ball == null || returnPos == null)
        {
            Debug.LogError("BallReturn: Missing ball or return position.");
            enabled = false;
            return;
        }
        ballRB = ball.GetComponent<Rigidbody>();
        grabInteractable = ball.GetComponent<XRGrabInteractable>();
        game = FindFirstObjectByType<BowlingGame>();
        if (ballRB == null)
        {
            Debug.LogError("BallReturn: Missing ball Rigidbody.");
            enabled = false;
        }
    }

    // Called at the beginning/end of a multiplayer match.
    public void SetGameActive(bool active)
    {
        timerActive = false;
        outsideReturnArea = false;
        settledTime = 0f;
        if (grabInteractable != null) grabInteractable.enabled = active;
        if (ballRB != null && returnPos != null) ReturnBall();
    }

    private void ReturnBall()
    {
        ballRB.linearVelocity = Vector3.zero;
        ballRB.angularVelocity = Vector3.zero;
        ballRB.position = returnPos.position;
        ball.transform.position = returnPos.position;
    }

    void FixedUpdate()
    {
        if (game != null && !game.IsGameRunning) return;
        // Carrying the ball is not a roll. Restart the timer only after release.
        if (grabInteractable != null && grabInteractable.isSelected)
        {
            timerActive = false;
            return;
        }

        if (!timerActive && outsideReturnArea)
            startTimer();

        if (!timerActive) return;

        counter -= Time.fixedDeltaTime;
        if (game == null || game.ArePinsSettled())
            settledTime += Time.fixedDeltaTime;
        else
            settledTime = 0f;

        // Keep the original delay, then wait briefly for moving pins if needed.
        // The extra timeout prevents a rolling or vibrating pin from blocking play.
        if (counter > 0f || (settledTime < RequiredSettledTime && counter > -MaxExtraTime))
            return;

        timerActive = false;
        outsideReturnArea = false;
        ReturnBall();

        if (game != null) game.CompleteRoll();
    }

    void OnTriggerExit(Collider other)
    {
        if (other.gameObject == ball && (game == null || game.IsGameRunning))
            outsideReturnArea = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject == ball)
        {
            outsideReturnArea = false;
            timerActive = false;
        }
    }

    void startTimer()
    {
        counter = time;
        settledTime = 0f;
        timerActive = true;
    }
}
