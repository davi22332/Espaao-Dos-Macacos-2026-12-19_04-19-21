using UnityEngine;
using MacacosNoEspaco.Data;

namespace MacacosNoEspaco.Models
{
    /// <summary>Macaco astronauta detalhado (traje, capacete, mochila, bandeira). Pés em y=0, altura ~1.8.</summary>
    public static class MonkeyFactory
    {
        static readonly string[] SuitColors = { "#f2f2f2", "#e8a23a", "#8fb8e8", "#d96a5a" };

        static Matrix4x4 T(float x, float y, float z) => Matrix4x4.Translate(new Vector3(x, y, z));
        static Matrix4x4 TRS(Vector3 p, Vector3 e, Vector3 s) => Matrix4x4.TRS(p, Quaternion.Euler(e), s);

        public static GameObject Build(int look = 0, string country = "eua", bool jet = false, Transform parent = null)
        {
            var b = new MeshBuilder();
            var suit = MaterialKit.Paint(SuitColors[Mathf.Abs(look) % SuitColors.Length], 0.05f, 0.45f);
            var trim = MaterialKit.Paint("#c9ccd2", 0.2f, 0.5f);
            var fur = MaterialKit.Fur;
            var dark = MaterialKit.Dark;

            // tronco
            b.AddCylinder(suit, 0.3f, 0.27f, 0.62f, 32, T(0, 1.0f, 0));
            b.AddTorus(trim, 0.285f, 0.02f, 32, 8, T(0, 0.72f, 0));
            b.AddCylinder(dark, 0.292f, 0.292f, 0.05f, 32, T(0, 0.8f, 0), false);
            b.AddTorus(trim, 0.2f, 0.035f, 24, 8, T(0, 1.33f, 0));
            // painel do peito
            b.AddBox(dark, new Vector3(0.2f, 0.14f, 0.03f), T(0, 1.1f, 0.28f));
            b.AddSphere(MaterialKit.Led("#ff3030"), 0.02f, 8, 6, T(-0.06f, 1.1f, 0.3f));
            b.AddSphere(MaterialKit.Led("#38d66b"), 0.02f, 8, 6, T(0, 1.1f, 0.3f));
            b.AddSphere(MaterialKit.Led("#ffd23a"), 0.02f, 8, 6, T(0.06f, 1.1f, 0.3f));
            // bolsos e costuras
            b.AddBox(trim, new Vector3(0.1f, 0.1f, 0.02f), T(-0.17f, 0.88f, 0.26f));
            b.AddBox(trim, new Vector3(0.1f, 0.1f, 0.02f), T(0.17f, 0.88f, 0.26f));
            // bandeira no ombro
            b.AddQuad(MaterialKit.Textured("flag_" + country, ProceduralTextures.Flag(country)), new Vector2(0.14f, 0.09f), T(0.34f, 1.22f, 0.12f) * Matrix4x4.Rotate(Quaternion.Euler(0, 90, 0)));
            // cabeça
            b.AddSphere(fur, 0.19f, 28, 18, T(0, 1.5f, 0));
            b.AddSphere(MaterialKit.Paint("#c99a63", 0, 0.2f), 0.1f, 20, 12, T(0, 1.46f, 0.14f));
            b.AddSphere(MaterialKit.Paint("#1a1a1a", 0, 0.7f), 0.035f, 10, 8, T(0, 1.47f, 0.235f));
            b.AddSphere(MaterialKit.Paint("#ffffff", 0, 0.8f), 0.04f, 12, 8, T(-0.07f, 1.55f, 0.16f));
            b.AddSphere(MaterialKit.Paint("#ffffff", 0, 0.8f), 0.04f, 12, 8, T(0.07f, 1.55f, 0.16f));
            b.AddSphere(MaterialKit.Paint("#111111", 0, 0.9f), 0.022f, 8, 6, T(-0.07f, 1.55f, 0.195f));
            b.AddSphere(MaterialKit.Paint("#111111", 0, 0.9f), 0.022f, 8, 6, T(0.07f, 1.55f, 0.195f));
            b.AddSphere(fur, 0.06f, 12, 8, T(-0.2f, 1.53f, 0));
            b.AddSphere(fur, 0.06f, 12, 8, T(0.2f, 1.53f, 0));
            // capacete
            b.AddSphere(MaterialKit.Glass, 0.29f, 32, 20, T(0, 1.52f, 0));
            b.AddTorus(MaterialKit.Gold, 0.255f, 0.018f, 32, 8, T(0, 1.34f, 0));
            b.AddCylinder(MaterialKit.Metal("#c8ccd4"), 0.008f, 0.008f, 0.16f, 6, T(0.2f, 1.78f, 0));
            b.AddSphere(MaterialKit.Led("#38d66b"), 0.02f, 8, 6, T(0.2f, 1.87f, 0));
            // mochila
            b.AddBox(trim, new Vector3(0.34f, 0.46f, 0.16f), T(0, 1.05f, -0.28f));
            b.AddCylinder(MaterialKit.Metal("#9aa0aa"), 0.07f, 0.07f, 0.42f, 14, T(-0.1f, 1.05f, -0.4f));
            b.AddCylinder(MaterialKit.Metal("#9aa0aa"), 0.07f, 0.07f, 0.42f, 14, T(0.1f, 1.05f, -0.4f));
            if (jet) b.AddCylinder(MaterialKit.Flame, 0.0f, 0.06f, 0.3f, 12, T(0, 0.7f, -0.4f), false);
            // membros
            Limb(b, suit, trim, -0.36f, 1.2f, 0.5f, 18);
            Limb(b, suit, trim, 0.36f, 1.2f, 0.5f, -18);
            Leg(b, suit, dark, -0.12f);
            Leg(b, suit, dark, 0.12f);
            // rabo
            b.AddTube(fur, new[] { new Vector3(0, 0.85f, -0.3f), new Vector3(0, 0.6f, -0.55f), new Vector3(0, 0.45f, -0.4f), new Vector3(0, 0.55f, -0.25f) }, 0.025f, 6, 8, Matrix4x4.identity);

            var go = b.ToGameObject("Macaco", parent);
            return go;
        }

        static void Limb(MeshBuilder b, Material suit, Material trim, float x, float y, float len, float tiltDeg)
        {
            var xf = TRS(new Vector3(x, y - len / 2f, 0), new Vector3(0, 0, tiltDeg), Vector3.one);
            b.AddCylinder(suit, 0.075f, 0.09f, len, 16, xf);
            b.AddSphere(suit, 0.09f, 12, 8, TRS(new Vector3(x, y, 0), Vector3.zero, Vector3.one));
            var end = new Vector3(x - Mathf.Sin(tiltDeg * Mathf.Deg2Rad) * -len, y - len * Mathf.Cos(tiltDeg * Mathf.Deg2Rad), 0);
            b.AddTorus(trim, 0.08f, 0.018f, 16, 6, TRS(end + Vector3.up * 0.03f, new Vector3(0, 0, tiltDeg), Vector3.one));
            b.AddSphere(MaterialKit.Paint("#d9dde3", 0, 0.4f), 0.075f, 12, 8, T(end.x, end.y - 0.04f, 0));
        }

        static void Leg(MeshBuilder b, Material suit, Material boot, float x)
        {
            b.AddCylinder(suit, 0.1f, 0.09f, 0.52f, 16, T(x, 0.5f, 0));
            b.AddSphere(suit, 0.095f, 12, 8, T(x, 0.5f, 0.03f));
            b.AddBox(boot, new Vector3(0.17f, 0.1f, 0.3f), T(x, 0.05f, 0.05f));
        }
    }
}
