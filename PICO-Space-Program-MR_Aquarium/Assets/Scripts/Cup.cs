using UnityEngine;

namespace CupToss
{
    /// <summary>
    /// One cup. Has a lightweight rigidbody; counts as knocked down once per round
    /// when it stays tipped for a short moment.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Cup : MonoBehaviour
    {
        [SerializeField] private float tipDotThreshold = 0.55f;
        [SerializeField] private float tipHoldSeconds = 0.4f;

        public CupTossGame Game { get; set; }
        public bool Tipped { get; private set; }

        private float tipTimer;
        private Rigidbody rb;
        private Vector3 initialPosition;
        private Quaternion initialRotation;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.mass = 0.15f;
            initialPosition = transform.position;
            initialRotation = transform.rotation;
        }

        private void Update()
        {
            if (Tipped)
            {
                return;
            }
            if (Vector3.Dot(transform.up, Vector3.up) < tipDotThreshold)
            {
                tipTimer += Time.deltaTime;
                if (tipTimer >= tipHoldSeconds)
                {
                    Tipped = true;
                    Game?.OnCupTipped(this);
                }
            }
            else
            {
                tipTimer = 0f;
            }
        }

        public void ResetCup()
        {
            Tipped = false;
            tipTimer = 0f;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.Sleep();
            transform.position = initialPosition;
            transform.rotation = initialRotation;
        }
    }
}
