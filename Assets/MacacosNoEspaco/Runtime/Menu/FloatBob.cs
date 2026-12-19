using UnityEngine;

namespace MacacosNoEspaco.Menu
{
    /// Flutuação suave (sobe/desce + leve rotação), para os macacos do menu.
    public sealed class FloatBob : MonoBehaviour
    {
        public float amplitude = 0.3f, speed = 0.8f, phase, sway = 8f;
        Vector3 basePos; Quaternion baseRot;

        void Start() { basePos = transform.localPosition; baseRot = transform.localRotation; }

        void Update()
        {
            float t = Time.unscaledTime * speed + phase;
            transform.localPosition = basePos + new Vector3(Mathf.Sin(t * 0.6f) * amplitude * 0.3f, Mathf.Sin(t) * amplitude, 0);
            transform.localRotation = baseRot * Quaternion.Euler(Mathf.Sin(t * 0.7f) * sway * 0.6f, Mathf.Sin(t * 0.5f) * sway, Mathf.Sin(t * 0.9f) * sway);
        }
    }
}
