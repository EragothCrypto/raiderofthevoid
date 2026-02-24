using UnityEngine;

[RequireComponent(typeof(Light))]
public class LightFlicker : MonoBehaviour
{
    [Header("Intensity Range")]
    [SerializeField] private float minIntensity = 0.5f;
    [SerializeField] private float maxIntensity = 1.5f;

    [Header("PSG1 Flicker")]
    [SerializeField] private float flickerSpeed = 4f;
    [SerializeField] private float noiseOffset = 100f;

    private Light _lightComponent;

    private void Awake()
    {
        _lightComponent = GetComponent<Light>();
    }

    private void Update()
    {
        if (_lightComponent == null) return;

        float t = Mathf.PerlinNoise(Time.time * flickerSpeed, noiseOffset);
        _lightComponent.intensity = Mathf.Lerp(minIntensity, maxIntensity, t);
    }
}
