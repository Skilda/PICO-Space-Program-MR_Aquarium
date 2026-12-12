using System.Collections.Generic;
using UnityEngine;
using ByteDance.PICO.XR;

namespace CupToss
{
    /// <summary>
    /// The soft ball. Grabbed with a pinch near its surface, carried with the hand,
    /// and thrown on release. Release velocity is estimated from pinch-position
    /// samples over a short window; invalid (lost-tracking) samples are rejected and
    /// implausible spikes are clamped. An optional Throw Assist smooths the estimate
    /// (longer window, lower speed cap) for noisy monocular depth.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ThrowableBall : MonoBehaviour
    {
        [Header("Grab")]
        [SerializeField] private float grabRadius = 0.12f;

        [Header("Throw")]
        [SerializeField] private float velocityWindowSeconds = 0.15f;
        [SerializeField] private float maxThrowSpeed = 6f;
        [SerializeField] private float assistMaxThrowSpeed = 4.5f;
        [SerializeField] private float minThrowSpeed = 0.4f;

        [Header("Bounds")]
        [SerializeField] private float outOfBoundsY = -1.5f;
        [SerializeField] private float outOfBoundsDistance = 5f;

        public Vector3 SpawnPoint;
        public bool ThrowAssist;
        public bool IsHeld { get; private set; }

        private Rigidbody rb;
        private readonly Dictionary<HandType, bool> pinching = new Dictionary<HandType, bool>();
        private readonly Dictionary<HandType, bool> pinchEdge = new Dictionary<HandType, bool>();
        private HandType? holdingHand;
        private bool trackingLostWhileHeld;
        private readonly Queue<KeyValuePair<float, Vector3>> samples = new Queue<KeyValuePair<float, Vector3>>();

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            SpawnPoint = transform.position;
        }

        private void Update()
        {
            var hands = new[] { HandType.HandLeft, HandType.HandRight };

            foreach (var hand in hands)
            {
                var s = HandInput.Sample(hand);

                bool was = pinching.ContainsKey(hand) && pinching[hand];
                bool now = was ? s.pinchAmount < 0.3f ? false : true : s.pinchAmount > 0.8f;
                pinchEdge[hand] = now && !was;
                pinching[hand] = now;

                if (IsHeld && holdingHand == hand)
                {
                    if (!s.tracked)
                    {
                        // Tracking lost mid-hold: drop the ball, never throw on reacquisition.
                        trackingLostWhileHeld = true;
                        Release(throwBall: false);
                        continue;
                    }
                    if (!now)
                    {
                        Release(throwBall: !trackingLostWhileHeld);
                        continue;
                    }
                    // Carry the ball with the pinch point.
                    rb.isKinematic = true;
                    transform.position = s.pinchPosition;
                    RecordSample(s.pinchPosition);
                }
                else if (!IsHeld && pinchEdge[hand] && s.tracked)
                {
                    if (Vector3.Distance(s.pinchPosition, transform.position) <= grabRadius)
                    {
                        Grab(hand, s.pinchPosition);
                    }
                }
            }

            if (!IsHeld && transform.position.y < outOfBoundsY
                || Vector3.Distance(transform.position, SpawnPoint) > outOfBoundsDistance && transform.position.y < 0f)
            {
                Respawn();
            }
        }

        private void FixedUpdate()
        {
            // Safety: if the ball somehow falls asleep out of bounds, bring it back.
            if (!IsHeld && rb.position.y < outOfBoundsY)
            {
                Respawn();
            }
        }

        private void Grab(HandType hand, Vector3 pinchPosition)
        {
            holdingHand = hand;
            trackingLostWhileHeld = false;
            IsHeld = true;
            samples.Clear();
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            transform.position = pinchPosition;
            RecordSample(pinchPosition);
        }

        private void Release(bool throwBall)
        {
            IsHeld = false;
            holdingHand = null;
            rb.isKinematic = false;

            if (throwBall)
            {
                Vector3 v = EstimateVelocity();
                if (v.sqrMagnitude > minThrowSpeed * minThrowSpeed)
                {
                    float cap = ThrowAssist ? assistMaxThrowSpeed : maxThrowSpeed;
                    if (v.magnitude > cap)
                    {
                        v = v.normalized * cap; // clamp implausible webcam spikes
                    }
                    rb.linearVelocity = v;
                }
            }
            samples.Clear();
        }

        private void RecordSample(Vector3 position)
        {
            float t = Time.time;
            samples.Enqueue(new KeyValuePair<float, Vector3>(t, position));
            float window = ThrowAssist ? velocityWindowSeconds * 2f : velocityWindowSeconds;
            while (samples.Count > 2 && t - samples.Peek().Key > window)
            {
                samples.Dequeue();
            }
        }

        private Vector3 EstimateVelocity()
        {
            if (samples.Count < 2)
            {
                return Vector3.zero;
            }
            var first = samples.Peek();
            var last = samples.Count > 0 ? LastSample() : first;
            float dt = last.Key - first.Key;
            if (dt <= 0.001f)
            {
                return Vector3.zero;
            }
            return (last.Value - first.Value) / dt;
        }

        private KeyValuePair<float, Vector3> LastSample()
        {
            var arr = samples.ToArray();
            return arr[arr.Length - 1];
        }

        public void Respawn()
        {
            IsHeld = false;
            holdingHand = null;
            trackingLostWhileHeld = false;
            samples.Clear();
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            transform.position = SpawnPoint;
            transform.rotation = Quaternion.identity;
        }
    }
}
