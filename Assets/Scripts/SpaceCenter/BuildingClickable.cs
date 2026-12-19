using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Prédio clicável: abre a tela (cena) correspondente.</summary>
public class BuildingClickable : MonoBehaviour
{
    public string buildingName = "Prédio";
    public string targetScene = "";

    Renderer[] rends;
    MaterialPropertyBlock mpb;

    void Awake()
    {
        rends = GetComponentsInChildren<Renderer>();
        mpb = new MaterialPropertyBlock();
    }

    public void SetHover(bool on)
    {
        if (rends == null) return;
        foreach (var r in rends)
        {
            if (r.GetComponent<TextMesh>() != null) continue;
            var mat = r.sharedMaterial;
            if (mat == null) continue;
            string prop = mat.HasProperty("_BaseColor") ? "_BaseColor" : (mat.HasProperty("_Color") ? "_Color" : null);
            if (prop == null) continue;
            r.GetPropertyBlock(mpb);
            if (on) mpb.SetColor(prop, Color.Lerp(mat.GetColor(prop), Color.white, 0.2f));
            else mpb.Clear();
            r.SetPropertyBlock(mpb);
        }
    }

    public void Open()
    {
        if (!string.IsNullOrEmpty(targetScene) && Application.CanStreamedLevelBeLoaded(targetScene))
            SceneManager.LoadScene(targetScene);
        else
            Debug.LogWarning("[SpaceCenter] Tela '" + targetScene + "' (" + buildingName + ") não está nas Build Settings.");
    }
}
