using UnityEngine;

// Asansör kabini gibi yerlerde titreyen ışık (Blender'daki sürücünün karşılığı).
[RequireComponent(typeof(Light))]
public class FlickerLight : MonoBehaviour
{
    public float baseIntensity = 2f;
    public float dimFactor = 0.15f;
    public Vector2 stableTime = new Vector2(1.5f, 6f);
    public Vector2 flickerTime = new Vector2(0.15f, 0.7f);
    Light l; float timer; bool flickering;

    void Awake() { l = GetComponent<Light>(); if (l.intensity > 0) baseIntensity = l.intensity; timer = Random.Range(stableTime.x, stableTime.y); }
    void Update()
    {
        timer -= Time.deltaTime;
        if (flickering) l.intensity = Random.value > 0.5f ? baseIntensity : baseIntensity * dimFactor;
        if (timer > 0) return;
        flickering = !flickering;
        timer = flickering ? Random.Range(flickerTime.x, flickerTime.y) : Random.Range(stableTime.x, stableTime.y);
        if (!flickering) l.intensity = baseIntensity;
    }
}
