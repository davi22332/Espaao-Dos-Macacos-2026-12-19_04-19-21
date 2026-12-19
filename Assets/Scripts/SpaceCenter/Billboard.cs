using UnityEngine;

/// <summary>Mantém o objeto sempre virado para a câmera principal.</summary>
[ExecuteAlways]
public class Billboard : MonoBehaviour
{
    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        transform.rotation = cam.transform.rotation;
    }
}
