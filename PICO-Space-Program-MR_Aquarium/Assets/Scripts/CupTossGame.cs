using UnityEngine;

namespace CupToss
{
    /// <summary>
    /// Game manager for the Cup Toss smoke app: score (0-6), Reset, New Ball and
    /// the Throw Assist toggle. State is plain data so it survives pause/resume.
    /// </summary>
    public class CupTossGame : MonoBehaviour
    {
        public ThrowableBall ball;
        public Cup[] cups;
        public CupTossPanel panel;

        public int Score { get; private set; }
        public const int WinScore = 6;

        private void Start()
        {
            ResetRound();
        }

        public void OnCupTipped(Cup cup)
        {
            Score = Mathf.Min(WinScore, Score + 1);
            panel?.SetScore(Score);
            if (Score >= WinScore)
            {
                panel?.ShowWin();
            }
        }

        public void ResetRound()
        {
            Score = 0;
            foreach (var cup in cups)
            {
                if (cup != null)
                {
                    cup.ResetCup();
                }
            }
            ball?.Respawn();
            panel?.SetScore(0);
            panel?.HideWin();
        }

        public void NewBall()
        {
            ball?.Respawn();
        }

        public void SetThrowAssist(bool enabled)
        {
            if (ball != null)
            {
                ball.ThrowAssist = enabled;
            }
            panel?.SetAssist(enabled);
        }
    }
}
