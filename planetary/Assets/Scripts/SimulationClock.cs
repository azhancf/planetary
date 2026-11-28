using UnityEngine;

public class SimulationClock : MonoBehaviour
{
    public static double ElapsedSeconds { get; private set; }

    void FixedUpdate()
    {
        ElapsedSeconds += (double)Time.fixedDeltaTime;
    }
}