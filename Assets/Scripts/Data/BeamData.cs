using UnityEngine;

[CreateAssetMenu(fileName = "BeamData", menuName = "Last Lighthouse/Data/Beam Data")]
public class BeamData : ScriptableObject
{
    [Header("Beam Stats")]
    public float beamRange = 14f;
    public float beamAngle = 35f;
    public float burnDPS = 2f;
    public float slowFactor = 0.6f;

    [Header("Targeting")]
    [Tooltip("How fast the beam rotates toward its target (degrees/sec).")]
    public float rotationSpeed = 60f;
    [Tooltip("How long the beam locks onto a target before re-evaluating (seconds).")]
    public float targetLockDuration = 2f;
    [Tooltip("Priority bonus for enemies close to the captain (multiplied by 1/distance).")]
    public float captainProximityWeight = 5f;
    [Tooltip("Priority bonus for enemies close to the lighthouse.")]
    public float lighthouseProximityWeight = 3f;
    [Tooltip("Priority bonus per enemy type. Brutes/Wraiths are more threatening.")]
    public float crawlerPriority = 1f;
    public float spitterPriority = 2f;
    public float brutePriority = 4f;
    public float wraithPriority = 5f;
    [Tooltip("Bonus for enemies already near current aim direction — prevents wild swings.")]
    public float momentumWeight = 3f;

    [Header("Fuel")]
    public float fuelPerSecond = 0.2f;

    [Header("Positioning")]
    [Tooltip("Local Y offset for the beam pivot on the lighthouse.")]
    public float beamPivotY = 3.5f;

    [Header("Spotlight")]
    public bool useSpotlight = true;
    public Color spotlightColor = new(1f, 0.95f, 0.75f);
    public float spotlightIntensity = 40f;
    public float spotlightRange = 35f;

    [Header("Volumetric Cone")]
    [Tooltip("Show a visible light cone in the air.")]
    public bool useVolumetricCone = true;
    public Color coneBaseColor = new(1f, 0.9f, 0.5f, 0.12f);
    public Color coneTipColor = new(1f, 0.85f, 0.3f, 0.02f);
    public int coneSegments = 24;

    [Header("Interior Glow")]
    [Tooltip("Point light inside the lantern room for a warm glow through the glass.")]
    public bool useInteriorGlow = true;
    public Color glowColor = new(1f, 0.85f, 0.4f);
    public float glowIntensity = 12f;
    public float glowRange = 6f;
    [Tooltip("Subtle pulsing amount (0 = steady, 1 = full flicker).")]
    public float glowPulseAmount = 0.15f;
}
