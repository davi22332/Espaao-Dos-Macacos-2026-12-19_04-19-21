using UnityEngine;

/// <summary>Flutuação suave: bob vertical + leve rotação.</summary>
public class Fase1Floater : MonoBehaviour
{
    public float bobAmplitude = 0.25f;
    public float bobSpeed = 0.9f;
    public float rotAmplitude = 6f;
    public float phase = 0f;

    Vector3 startPos;
    Quaternion startRot;

    void Start()
    {
        startPos = transform.localPosition;
        startRot = transform.localRotation;
    }

    void Update()
    {
        float t = Time.time + phase;
        transform.localPosition = startPos + Vector3.up * (Mathf.Sin(t * bobSpeed) * bobAmplitude);
        Quaternion sway = Quaternion.Euler(
            Mathf.Sin(t * 0.7f) * rotAmplitude * 0.6f,
            Mathf.Cos(t * 0.5f) * rotAmplitude,
            Mathf.Sin(t * 0.6f) * rotAmplitude * 0.8f);
        transform.localRotation = startRot * sway;
    }
}
