using UnityEngine;

public class FrameRateManager : MonoBehaviour
{
    public int targetFrameRate = 60;

    private void Awake()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = targetFrameRate;
    }
}