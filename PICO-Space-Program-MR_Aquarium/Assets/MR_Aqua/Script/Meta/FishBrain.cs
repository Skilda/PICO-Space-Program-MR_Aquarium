 using UnityEngine;

public class FishBrain : MonoBehaviour
{
    [Header("Vitesse")]
    public float maxSpeed = 3f;
    public float acceleration = 2f;
    public float rotationSpeed = 3f;

    [Header("Zone de nage")]
    public float sphereRadius = 5f;
    public Transform centerPoint;

    [Header("Courbe de Bézier")]
    public float curveTriggerDistance = 1.5f;  // Distance avant la cible où on déclenche la courbe
    public float controlPointLength = 2f;       // Longueur du vecteur de contrôle (courbure)

    [Header("Nourriture")]
    public string foodTag = "Food";             // Tag de la nourriture que cette espèce mange (ex: "FoodPlancton")
    public float foodDetectionRadius = 4f;      // Rayon de détection de la nourriture
    public float eatDistance = 0.35f;           // Distance à laquelle le poisson mange
    public float foodSpeedMultiplier = 1.3f;    // Le poisson nage plus vite vers la nourriture

    [Header("Optimisation")]
    [Tooltip("Fréquence de scan de la nourriture (Hz). Le scan n'a pas besoin de 50 Hz.")]
    public float foodScanHz = 7f;               // Scan de la nourriture ~7 fois/seconde au lieu de 50

    // État courant
    //private FoodPellet foodTarget;              // TODO: voir comment implémenter a nouveaux // Nourriture actuellement visée (null si aucune)
    private Vector3 currentTarget;
    private Vector3 nextTarget;
    private bool hasNextTarget = false;

    // Paramètres de la courbe en cours
    private Vector3 curveP0;       // Point de départ de la courbe
    private Vector3 curveP1;       // Point de contrôle
    private Vector3 curveP2;       // Point d'arrivée (prochaine cible)
    private float curveT = 0f;     // Progression sur la courbe [0..1]
    private bool onCurve = false;
    private float curveLength = 1f; // Longueur estimée, calculée UNE fois par courbe (pas à chaque tick)

    private float currentSpeed = 0f;
    private Vector3 lastDirection = Vector3.forward;
    private float nextScanTime = 0f;

    void Awake()
    {
        // Cache la référence au centre de nage une seule fois (évite un Find par Update)
        if (centerPoint == null)
        {
            GameObject found = GameObject.Find("Fish_CenterPoint");
            if (found != null) centerPoint = found.transform;
        }
    }

    void Start()
    {
        currentTarget = GetRandomPoint();
        transform.position = currentTarget;

        // Décale le premier scan de chaque poisson pour répartir la charge sur le temps
        nextScanTime = Time.time + Random.value / Mathf.Max(foodScanHz, 0.1f);
    }

    void FixedUpdate()
    {
        // --- PRIORITÉ : chercher de la nourriture correspondant au tag de l'espèce ---
        // Scan à cadence réduite (foodScanHz) au lieu de chaque FixedUpdate.
        if (Time.time >= nextScanTime)
        {
            nextScanTime = Time.time + 1f / Mathf.Max(foodScanHz, 0.1f);
            //ScanForFood();
        }

        // if (foodTarget != null)
        // {
        //     ChaseFood();
        //     return;
        // }

        if (!onCurve)
        {
            // Mode ligne droite vers la cible actuelle
            float dist = Vector3.Distance(transform.position, currentTarget);

            // Déclenche une nouvelle courbe avant d'arriver
            if (dist < curveTriggerDistance && !hasNextTarget)
            {
                StartNewCurve();
            }

            MoveStraight(dist);
        }
        else
        {
            // Mode courbe de Bézier vers la prochaine cible
            MoveAlongCurve();
        }
    }

    // --- Détection de la nourriture : parcourt le registre des granules actifs ---
    // (pas de Physics.OverlapSphere, pas d'allocation, callés à foodScanHz)
    /*private void ScanForFood()
    {
        FoodPellet closest = null;
        float radiusSqr = foodDetectionRadius * foodDetectionRadius;
        float closestDistSqr = float.MaxValue;
        Vector3 pos = transform.position;

        var pellets = FoodPellet.Active;
        for (int i = 0; i < pellets.Count; i++)
        {
            FoodPellet p = pellets[i];
            if (p == null || !p.CompareTag(foodTag)) continue;

            float d = (p.transform.position - pos).sqrMagnitude;
            if (d < radiusSqr && d < closestDistSqr)
            {
                closestDistSqr = d;
                closest = p;
            }
        }

        foodTarget = closest; // null si aucun granulé comestible dans le rayon
    }

    // --- Poursuite de la nourriture (ligne droite, prioritaire sur la courbe) ---
    private void ChaseFood()
    {
        // La nourriture a peut-être été mangée par un autre poisson entre-temps,
        // ou retournée au pool par un autre joueur (RPC)
        if (foodTarget == null || !foodTarget.isActiveAndEnabled)
        {
            foodTarget = null;
            return;
        }

        Vector3 foodPos = foodTarget.transform.position;
        float dist = Vector3.Distance(transform.position, foodPos);

        // Assez proche : le poisson mange
        if (dist < eatDistance)
        {
            foodTarget.Eaten();
            foodTarget = null;
            currentSpeed *= 0.5f; // petit ralentissement après avoir mangé
            return;
        }

        // Nage vers la nourriture, plus vite que la nage normale
        currentSpeed = Mathf.MoveTowards(currentSpeed, maxSpeed * foodSpeedMultiplier, acceleration * 2f * Time.deltaTime);
        Vector3 dir = (foodPos - transform.position).normalized;
        if (dir != Vector3.zero)
        {
            lastDirection = dir;
            transform.position += dir * currentSpeed * Time.deltaTime;
            RotateTowards(dir);
        }

        // Interrompt la courbe en cours : la nourriture est prioritaire
        onCurve = false;
        hasNextTarget = false;
    }*/

    // --- Mouvement en ligne droite vers currentTarget ---
    private void MoveStraight(float distToTarget)
    {
        // Inertie : accélération progressive
        currentSpeed = Mathf.MoveTowards(currentSpeed, maxSpeed, acceleration * Time.deltaTime);

        Vector3 dir = (currentTarget - transform.position).normalized;
        if (dir != Vector3.zero)
        {
            lastDirection = dir;
            transform.position += dir * currentSpeed * Time.deltaTime;
            RotateTowards(dir);
        }
    }

    // --- Démarre une courbe de Bézier quadratique ---
    private void StartNewCurve()
    {
        curveP0 = transform.position;
        // Point de contrôle : dans la direction actuelle, pour une courbe tangentielle
        curveP1 = curveP0 + lastDirection * controlPointLength;
        curveP2 = GetRandomPoint();

        // Longueur estimée UNE fois par courbe (avant : recalculée à chaque FixedUpdate)
        curveLength = EstimateCurveLength();

        curveT = 0f;
        onCurve = true;
        hasNextTarget = true;
        nextTarget = curveP2;
    }

    // --- Mouvement le long de la courbe de Bézier ---
    private void MoveAlongCurve()
    {
        // Avance le paramètre t selon la vitesse (longueur déjà calculée au départ de la courbe)
        float dt = (currentSpeed * Time.deltaTime) / curveLength;
        curveT += dt;

        if (curveT >= 1f)
        {
            // Courbe terminée : on devient la nouvelle cible
            curveT = 1f;
            onCurve = false;
            hasNextTarget = false;
            currentTarget = curveP2;
            transform.position = curveP2;
            return;
        }

        // Position sur la courbe de Bézier quadratique
        Vector3 pos = QuadraticBezier(curveP0, curveP1, curveP2, curveT);
        transform.position = pos;

        // Tangente de la courbe pour la rotation
        Vector3 tangent = QuadraticBezierTangent(curveP0, curveP1, curveP2, curveT);
        if (tangent != Vector3.zero)
        {
            lastDirection = tangent.normalized;
            RotateTowards(lastDirection);
        }

        // Inertie : accélère en pleine courbe, décélère à la fin
        float targetSpeed = maxSpeed * Mathf.Sin(curveT * Mathf.PI); // 0 -> max -> 0
        targetSpeed = Mathf.Max(targetSpeed, maxSpeed * 0.3f); // vitesse min pour ne pas s'arrêter
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * Time.deltaTime);
    }

    // --- Rotation douce vers une direction ---
    private void RotateTowards(Vector3 direction)
    {
        if (direction == Vector3.zero) return;
        Quaternion targetRot = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
    }

    // --- Courbe de Bézier quadratique ---
    private Vector3 QuadraticBezier(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        float u = 1f - t;
        return u * u * p0 + 2f * u * t * p1 + t * t * p2;
    }

    // --- Tangente de la courbe de Bézier quadratique ---
    private Vector3 QuadraticBezierTangent(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        return 2f * (1f - t) * (p1 - p0) + 2f * t * (p2 - p1);
    }

    // --- Estimation de la longueur de la courbe (approximation par segments) ---
    private float EstimateCurveLength()
    {
        float length = 0f;
        Vector3 prev = curveP0;
        int segments = 10;
        for (int i = 1; i <= segments; i++)
        {
            Vector3 p = QuadraticBezier(curveP0, curveP1, curveP2, (float)i / segments);
            length += Vector3.Distance(prev, p);
            prev = p;
        }
        return Mathf.Max(length, 0.001f);
    }

    private Vector3 GetRandomPoint()
    {
        Vector3 randomDirection = Random.insideUnitSphere * sphereRadius;
        randomDirection += centerPoint.position;
        return randomDirection;
    }

#region Gizmos
    void OnDrawGizmosSelected()
    {
        if (centerPoint != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(centerPoint.position, sphereRadius);
        }

        // Rayon de détection de nourriture
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f); // orange transparent
        Gizmos.DrawWireSphere(transform.position, foodDetectionRadius);

        // // Nourriture visée
        // if (foodTarget != null)
        // {
        //     Gizmos.color = Color.magenta;
        //     Gizmos.DrawLine(transform.position, foodTarget.transform.position);
        //     Gizmos.DrawWireSphere(foodTarget.transform.position, eatDistance);
        // }

        // Cible actuelle
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(currentTarget, 0.15f);

        // Prochaine cible
        if (hasNextTarget)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(nextTarget, 0.15f);
        }

        // Courbe de Bézier en cours
        if (onCurve)
        {
            Gizmos.color = Color.yellow;
            Vector3 prev = curveP0;
            for (int i = 1; i <= 20; i++)
            {
                float t = i / 20f;
                Vector3 p = QuadraticBezier(curveP0, curveP1, curveP2, t);
                Gizmos.DrawLine(prev, p);
                prev = p;
            }
            // Point de contrôle
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(curveP1, 0.1f);
            Gizmos.DrawLine(curveP0, curveP1);
            Gizmos.DrawLine(curveP1, curveP2);
        }
    }
#endregion
}
