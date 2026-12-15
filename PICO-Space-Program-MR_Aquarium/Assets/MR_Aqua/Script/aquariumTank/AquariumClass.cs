using System;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Main logic of one aquarium tank. Holds all the data related to the water
/// (temperature, O2, pH, cleanliness, glass clean %) and simulates how these
/// values drift over time. Other systems (UI, fish, cleaning mini-games)
/// read and call into this class.
/// </summary>
public class AquariumClass : MonoBehaviour
{
    /// <summary>Overall state of the water, derived from the parameters below.</summary>
    public enum WaterState { Clean, SlightlyCloudy, Cloudy, Dirty, Critical }

    [Header("Identity")]
    public int id;
    [FormerlySerializedAs("name")]
    public string aquariumName;
    public string type; // ex: "Freshwater", "Saltwater"

    [Header("Water parameters")]
    [Tooltip("Current water temperature in °C")]
    [Range(-10f, 50f)]
    public float temperature = 24f;
    public float minTemperature = 22f;
    public float maxTemperature = 28f;

    [Tooltip("Current pH of the water")]
    [Range(0f, 14f)]
    public float ph = 7f;
    public float minPH = 6.5f;
    public float maxPH = 8.5f;

    [Header("Oxygen (O2)")]
    [Tooltip("Dissolved oxygen saturation in %")]
    [Range(0f, 100f)]
    public float o2Saturation = 90f;
    [Tooltip("Below this % the fish start suffocating")]
    public float minO2 = 60f;

    [Header("Cleanliness")]
    [Tooltip("How clean the water is, in % (drops as fish eat / waste accumulates)")]
    [Range(0f, 100f)]
    public float waterCleanliness = 100f;
    [Tooltip("How clean the glass is, in % (drops over time)")]
    [Range(0f, 100f)]
    public float glassCleanliness = 100f;

    [Header("Simulation (drift per minute)")]
    public float cleanlinessDecayPerMinute = 1f;
    public float glassDecayPerMinute = 0.5f;
    public float o2DecayPerMinute = 0.8f;
    [Tooltip("Room temperature the water slowly drifts toward")]
    public float ambientTemperature = 24f;
    public float temperatureDriftPerMinute = 0.2f;

    // --- Runtime state ---
    private WaterState currentWaterState = WaterState.Clean;

    /// <summary>Raised whenever the derived WaterState changes.</summary>
    public event Action<WaterState> OnWaterStateChanged;

    /// <summary>Raised when any parameter leaves its safe range (fish at risk).</summary>
    public event Action OnWaterUnhealthy;

    private bool wasUnhealthy = false;

    void Update()
    {
        Simulate(Time.deltaTime);
    }

    // --- Simulation : the water slowly degrades / drifts toward ambient temp ---
    public void Simulate(float deltaTimeSeconds)
    {
        float minutes = deltaTimeSeconds / 60f;

        waterCleanliness = Clamp01(waterCleanliness - cleanlinessDecayPerMinute * minutes);
        glassCleanliness = Clamp01(glassCleanliness - glassDecayPerMinute * minutes);
        o2Saturation = Clamp01(o2Saturation - o2DecayPerMinute * minutes);

        // Temperature drifts toward the ambient room temperature
        float drift = ambientTemperature - temperature;
        temperature += Mathf.Clamp(drift, -temperatureDriftPerMinute * minutes, temperatureDriftPerMinute * minutes);

        RefreshState();
    }

    // --- Derived state ---
    public WaterState GetWaterState()
    {
        return currentWaterState;
    }

    /// <summary>Overall health score of the aquarium, 0 (dead) to 100 (perfect).</summary>
    public float GetOverallHealth()
    {
        float tempScore = RangeScore(temperature, minTemperature, maxTemperature, 4f);
        float phScore = RangeScore(ph, minPH, maxPH, 1f);
        float o2Score = Mathf.Clamp01((o2Saturation - minO2) / Mathf.Max(100f - minO2, 0.01f)) * 100f;

        return Mathf.Clamp01((tempScore * 0.2f + phScore * 0.2f + o2Score * 0.2f +
                              waterCleanliness * 0.25f + glassCleanliness * 0.15f) / 100f) * 100f;
    }

    public bool IsTemperatureOk() { return temperature >= minTemperature && temperature <= maxTemperature; }
    public bool IsPHOk() { return ph >= minPH && ph <= maxPH; }
    public bool IsO2Ok() { return o2Saturation >= minO2; }
    public bool IsWaterHealthy() { return IsTemperatureOk() && IsPHOk() && IsO2Ok() && waterCleanliness >= 30f; }

    // --- Player / system actions ---

    /// <summary>Clean the water (water change). amount in % of cleanliness restored, 100 = full change.</summary>
    public void CleanWater(float amount = 100f)
    {
        waterCleanliness = Mathf.Clamp(waterCleanliness + Mathf.Clamp(amount, 0f, 100f), 0f, 100f);
        RefreshState();
    }

    /// <summary>Clean the glass. amount in % of glass cleanliness restored, 100 = spotless.</summary>
    public void CleanGlass(float amount = 100f)
    {
        glassCleanliness = Mathf.Clamp(glassCleanliness + Mathf.Clamp(amount, 0f, 100f), 0f, 100f);
        RefreshState();
    }

    /// <summary>Aerate the tank (air pump). Restores O2 saturation by the given %.</summary>
    public void Aerate(float amount = 30f)
    {
        o2Saturation = Mathf.Clamp(o2Saturation + Mathf.Clamp(amount, 0f, 100f), 0f, 100f);
        RefreshState();
    }

    /// <summary>Set the heater/cooler target and instantly brings the water to it.</summary>
    public void SetTemperature(float target)
    {
        temperature = Mathf.Clamp(target, -10f, 50f);
        RefreshState();
    }

    /// <summary>Adjust the pH (e.g. adding buffer products). positive = more basic.</summary>
    public void AdjustPH(float delta)
    {
        ph = Mathf.Clamp(ph + delta, 0f, 14f);
        RefreshState();
    }

    // --- Internals ---
    private void RefreshState()
    {
        WaterState newState;
        if (!IsWaterHealthy() || waterCleanliness < 15f)
            newState = WaterState.Critical;
        else if (waterCleanliness < 35f || !IsO2Ok())
            newState = WaterState.Dirty;
        else if (waterCleanliness < 60f || !IsPHOk() || !IsTemperatureOk())
            newState = WaterState.Cloudy;
        else if (waterCleanliness < 85f)
            newState = WaterState.SlightlyCloudy;
        else
            newState = WaterState.Clean;

        if (newState != currentWaterState)
        {
            currentWaterState = newState;
            OnWaterStateChanged?.Invoke(currentWaterState);
        }

        bool unhealthy = !IsWaterHealthy();
        if (unhealthy && !wasUnhealthy)
            OnWaterUnhealthy?.Invoke();
        wasUnhealthy = unhealthy;
    }

    private static float Clamp01(float v) { return Mathf.Clamp(v, 0f, 100f); }

    // Score 0..100 for a value inside [min,max]; falls off linearly outside, 'width' = tolerance band.
    private static float RangeScore(float value, float min, float max, float width)
    {
        if (value >= min && value <= max) return 100f;
        float dist = value < min ? min - value : value - max;
        return Mathf.Clamp(100f - dist * 100f / Mathf.Max(width, 0.01f), 0f, 100f);
    }
}
