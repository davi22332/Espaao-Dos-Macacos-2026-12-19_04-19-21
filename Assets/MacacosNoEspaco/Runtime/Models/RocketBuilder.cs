using System.Collections.Generic;
using UnityEngine;
using MacacosNoEspaco.Data;

namespace MacacosNoEspaco.Models
{
    /// <summary>Monta um foguete completo (pilha + peças laterais) a partir de um RocketDesign. Base do foguete em y=0.</summary>
    public sealed class RocketModel
    {
        public GameObject Root;
        public float Height;
        public float MaxRadius;
        public readonly List<GameObject> Parts = new List<GameObject>();
    }

    public static class RocketBuilder
    {
        public static RocketModel Build(RocketDesign design, Transform parent = null)
        {
            var model = new RocketModel { Root = new GameObject(design.Name) };
            if (parent != null) model.Root.transform.SetParent(parent, false);

            var defs = new List<PartDef>();
            float total = 0f;
            foreach (var id in design.Stack) { var d = GameCatalog.Part(id); defs.Add(d); total += d.Height; }
            model.Height = total;

            var centers = new float[defs.Count];
            float cursor = total;
            for (int i = 0; i < defs.Count; i++)
            {
                centers[i] = cursor - defs[i].Height / 2f;
                cursor -= defs[i].Height;
                var go = PartModelFactory.Build(defs[i], model.Root.transform);
                go.transform.localPosition = new Vector3(0, centers[i], 0);
                model.Parts.Add(go);
                model.MaxRadius = Mathf.Max(model.MaxRadius, defs[i].Radius);
            }

            if (design.Sides != null)
                foreach (var s in design.Sides)
                {
                    int at = Mathf.Clamp(s.At, 0, defs.Count - 1);
                    var host = defs[at];
                    var sd = GameCatalog.Part(s.Id);
                    for (int k = 0; k < s.Count; k++)
                    {
                        float a = Mathf.PI * 2f * k / Mathf.Max(1, s.Count) + s.Rotation;
                        float rad = host.Radius + (s.Id == "fin" ? 0f : sd.Width / 2f) + s.Offset;
                        var go = PartModelFactory.Build(sd, model.Root.transform);
                        go.transform.localPosition = new Vector3(Mathf.Sin(a) * rad, centers[at] - (sd.IsSide && sd.Height > 2f ? 0f : 0f), Mathf.Cos(a) * rad);
                        go.transform.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg - 90f, 0);
                        model.Parts.Add(go);
                        model.MaxRadius = Mathf.Max(model.MaxRadius, rad + sd.Width / 2f);
                    }
                }
            return model;
        }
    }
}
