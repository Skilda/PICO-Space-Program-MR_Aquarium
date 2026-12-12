using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ByteDance.PICO.XR;

namespace CupToss
{
    /// <summary>
    /// World-space control panel: instruction line, score, win banner and the
    /// Reset / New Ball / Throw Assist buttons. Buttons respond to finger poke
    /// (index tip enters the button) and to pinch on the hand aim ray. No mouse
    /// or controller is needed.
    /// </summary>
    public class CupTossPanel : MonoBehaviour
    {
        [Header("Wiring")]
        public CupTossGame game;
        public TextMeshProUGUI instructionText;
        public TextMeshProUGUI scoreText;
        public TextMeshProUGUI winText;
        public Button resetButton;
        public Button newBallButton;
        public Button assistButton;

        [Header("Feedback colours")]
        public Color normalColor = new Color(0.15f, 0.35f, 0.75f);
        public Color hoverColor = new Color(0.25f, 0.55f, 0.95f);
        public Color pressedColor = new Color(0.95f, 0.75f, 0.2f);
        public Color assistOnColor = new Color(0.2f, 0.75f, 0.45f);

        private bool assistOn;
        private readonly System.Collections.Generic.Dictionary<Button, bool> wasActive =
            new System.Collections.Generic.Dictionary<Button, bool>();

        private void Awake()
        {
            if (resetButton != null) resetButton.onClick.AddListener(() => game?.ResetRound());
            if (newBallButton != null) newBallButton.onClick.AddListener(() => game?.NewBall());
            if (assistButton != null) assistButton.onClick.AddListener(() => game?.SetThrowAssist(!assistOn));

            if (instructionText != null)
            {
                instructionText.text = "Pinch to grab. Toss to knock down cups. Push Reset to play again.";
            }
            SetScore(0);
            HideWin();
        }

        public void SetScore(int score)
        {
            if (scoreText != null)
            {
                scoreText.text = "Cups down: " + score + " / " + CupTossGame.WinScore;
            }
        }

        public void ShowWin()
        {
            if (winText != null)
            {
                winText.text = "You win! All cups down!";
                winText.gameObject.SetActive(true);
            }
        }

        public void HideWin()
        {
            if (winText != null)
            {
                winText.gameObject.SetActive(false);
            }
        }

        public void SetAssist(bool on)
        {
            assistOn = on;
            if (assistButton != null)
            {
                var image = assistButton.GetComponent<Image>();
                if (image != null)
                {
                    image.color = on ? assistOnColor : normalColor;
                }
                var label = assistButton.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null)
                {
                    label.text = on ? "Assist: ON" : "Assist: OFF";
                }
            }
        }

        private void Update()
        {
            if (game == null)
            {
                return;
            }
            var hands = new[] { HandType.HandLeft, HandType.HandRight };
            foreach (var hand in hands)
            {
                var s = HandInput.Sample(hand);
                if (!s.tracked)
                {
                    continue;
                }
                EvaluateButton(resetButton, s);
                EvaluateButton(newBallButton, s);
                EvaluateButton(assistButton, s);
            }
        }

        private void EvaluateButton(Button button, HandInput.HandState hand)
        {
            if (button == null || !button.gameObject.activeInHierarchy)
            {
                return;
            }
            var col = button.GetComponent<Collider>();
            var image = button.GetComponent<Image>();

            bool poked = false;
            if (col != null)
            {
                // Poke: index fingertip inside the button volume.
                poked = col.ClosestPoint(hand.pinchPosition) == hand.pinchPosition;
            }

            bool rayHit = false;
            if (col != null && hand.aimValid)
            {
                rayHit = col.Raycast(new Ray(hand.aimOrigin, hand.aimDirection), out _, 2f);
            }

            bool pressed = (poked || (rayHit && hand.pinchAmount > 0.8f));
            bool was = wasActive.ContainsKey(button) && wasActive[button];

            if (image != null)
            {
                if (pressed)
                {
                    image.color = pressedColor;
                }
                else if (poked || rayHit)
                {
                    image.color = hoverColor;
                }
                else if (button == assistButton && assistOn)
                {
                    image.color = assistOnColor;
                }
                else
                {
                    image.color = normalColor;
                }
            }

            if (pressed && !was)
            {
                button.onClick.Invoke();
            }
            wasActive[button] = pressed;
        }
    }
}
