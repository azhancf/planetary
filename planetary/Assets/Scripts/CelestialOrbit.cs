using UnityEngine;

[RequireComponent(typeof(WorldEntity))]
public class CelestialOrbit : MonoBehaviour
{
    [Header("Parent Body")]
    [Tooltip("The star or parent planet this body orbits (leave null if orbiting absolute 0,0,0).")]
    public WorldEntity ParentBody;

    [Header("Orbital Parameters (Meters & Seconds)")]
    [Tooltip("Average orbital radius (semi-major axis) in meters.")]
    public double SemiMajorAxis = 149600000000.0;

    [Tooltip("0 = circular orbit, 0.01–0.9 = elliptical orbit.")]
    [Range(0f, 0.95f)]
    public double Eccentricity = 0.0;

    [Tooltip("Orbital tilt in degrees.")]
    public double InclinationDegrees = 0.0;

    [Tooltip("Starting angle along the orbit in degrees.")]
    public double InitialPhaseDegrees = 0.0;

    [Tooltip("Full orbital period in seconds.")]
    public double OrbitalPeriodSeconds = 3600.0;

    private WorldEntity entity;

    void Awake()
    {
        entity = GetComponent<WorldEntity>();
    }

    void FixedUpdate()
    {
        // Use 64-bit simulation time so frame-rate fluctuations never accumulate error
        double simTime = SimulationClock.ElapsedSeconds;
        entity.WorldPosition = EvaluatePositionAtTime(simTime);
        entity.SyncTransformToOrigin();
    }

    public Vector3d EvaluatePositionAtTime(double timeSeconds)
    {
        Vector3d center = ParentBody != null ? ParentBody.WorldPosition : Vector3d.zero;

        if (OrbitalPeriodSeconds <= 0.0 || SemiMajorAxis <= 0.0)
            return center;

        // 1. Mean anomaly M(t) in radians
        double twoPi = System.Math.PI * 2.0;
        double initialRad = InitialPhaseDegrees * (System.Math.PI / 180.0);
        double meanAnomaly = (initialRad + twoPi * (timeSeconds / OrbitalPeriodSeconds)) % twoPi;

        // 2. Solve Kepler's Equation: M = E - e * sin(E) via Newton-Raphson in double precision
        double E = meanAnomaly;
        for (int i = 0; i < 6; i++)
        {
            double f = E - Eccentricity * System.Math.Sin(E) - meanAnomaly;
            double fPrime = 1.0 - Eccentricity * System.Math.Cos(E);
            E -= f / fPrime;
        }

        // 3. Position in the orbital plane
        double semiMinorAxis = SemiMajorAxis * System.Math.Sqrt(1.0 - Eccentricity * Eccentricity);
        double xOrbital = SemiMajorAxis * (System.Math.Cos(E) - Eccentricity);
        double zOrbital = semiMinorAxis * System.Math.Sin(E);

        // 4. Apply orbital inclination tilt
        double incRad = InclinationDegrees * (System.Math.PI / 180.0);
        double yTilted = zOrbital * System.Math.Sin(incRad);
        double zTilted = zOrbital * System.Math.Cos(incRad);

        return new Vector3d(center.x + xOrbital, center.y + yTilted, center.z + zTilted);
    }
}