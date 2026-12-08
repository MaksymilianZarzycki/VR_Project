using System.Collections.Generic;
using System.Text;

// Each player has an independent score and frame history.
public class PlayerState
{
    public int Number { get; }
    public int FrameIndex { get; private set; }
    public bool Finished { get; private set; }
    private readonly List<int>[] frames = new List<int>[10];

    public PlayerState(int number)
    {
        Number = number;
        for (int i = 0; i < frames.Length; i++)
            frames[i] = new List<int>(3);
    }

    public IReadOnlyList<int> CurrentFrame => frames[FrameIndex];

    // Returns true only when this player's turn (one complete frame) ends.
    public bool AddRoll(int knocked)
    {
        if (Finished) return false;
        List<int> current = frames[FrameIndex];
        current.Add(knocked);
        if (FrameIndex < 9)
        {
            if (current[0] != 10 && current.Count < 2) return false;
            FrameIndex++;
            return true;
        }

        // Tenth frame: strike or spare earns a third delivery.
        if (current.Count < 2) return false;
        if (current.Count == 2 &&
            (current[0] == 10 || current[0] + current[1] == 10)) return false;
        Finished = true;
        return true;
    }

    // Only completed frames with known bonuses contribute to the total.
    public int GetTotalScore()
    {
        List<int> rolls = new List<int>();
        foreach (List<int> frame in frames) rolls.AddRange(frame);
        int score = 0;
        int roll = 0;
        for (int f = 0; f < 10 && roll < rolls.Count; f++)
        {
            if (f == 9)
            {
                if (Finished)
                    for (int j = roll; j < rolls.Count; j++) score += rolls[j];
                break;
            }
            if (rolls[roll] == 10)
            {
                if (roll + 2 >= rolls.Count) break;
                score += 10 + rolls[roll + 1] + rolls[roll + 2];
                roll++;
            }
            else
            {
                if (roll + 1 >= rolls.Count) break;
                int sum = rolls[roll] + rolls[roll + 1];
                if (sum == 10)
                {
                    if (roll + 2 >= rolls.Count) break;
                    score += 10 + rolls[roll + 2];
                }
                else score += sum;
                roll += 2;
            }
        }
        return score;
    }

    public string FrameText(int f)
    {
        List<int> frame = frames[f];
        if (frame.Count == 0) return "-";
        StringBuilder sb = new StringBuilder();
        for (int j = 0; j < frame.Count; j++)
        {
            int n = frame[j];
            bool spare = j == 1 && frame[0] != 10 && frame[0] + n == 10;
            if (f == 9 && j == 2 && frame[0] == 10 && frame[1] != 10)
                spare = frame[1] + n == 10;
            if (spare) sb.Append('/');
            else if (n == 10) sb.Append('X');
            else sb.Append(n);
        }
        return sb.ToString();
    }
}
