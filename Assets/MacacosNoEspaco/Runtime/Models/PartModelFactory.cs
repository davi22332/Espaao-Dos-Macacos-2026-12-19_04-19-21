using UnityEngine;
using MacacosNoEspaco.Data;

namespace MacacosNoEspaco.Models
{
    /// <summary>
    /// Gera o modelo 3D detalhado de cada peça do catálogo. Origem no centro da peça, altura ao longo de Y.
    /// Peças laterais são centradas na origem; o RocketBuilder as afasta do tronco.
    /// </summary>
    public static class PartModelFactory
    {
        const int Seg = 40;

        static Matrix4x4 T(float x, float y, float z) => Matrix4x4.Translate(new Vector3(x, y, z));
        static Matrix4x4 TR(Vector3 p, Vector3 euler) => Matrix4x4.TRS(p, Quaternion.Euler(euler), Vector3.one);

        public static GameObject Build(PartDef d, Transform parent = null)
        {
            var b = new MeshBuilder();
            switch (d.Id)
            {
                case "probe": Probe(b, d); break;
                case "cap1": Capsule(b, d, 1); break;
                case "cap3": Capsule(b, d, 3); break;
                case "pod": Pod(b, d); break;
                case "chute": Chute(b, d); break;
                case "dec": case "sdec": Decoupler(b, d); break;
                case "legs": Legs(b, d); break;
                case "shield": Shield(b, d); break;
                case "adp": Adapter(b, d); break;
                case "truss": Truss(b, d); break;
                case "dock": case "acopl": Dock(b, d); break;
                case "bat": Battery(b, d); break;
                case "lab": Lab(b, d); break;
                case "ant": case "ant2": case "ant3": Antenna(b, d); break;
                case "solar": case "solar2": Solar(b, d); break;
                case "termo": case "baro": case "grav": case "sismo": Instrument(b, d); break;
                case "fin": Fin(b, d); break;
                default:
                    if (d.Category == PartCategory.Tank) Tank(b, d);
                    else if (d.IsSolid) Booster(b, d, true);
                    else if (d.IsEngine && d.IsSide) Booster(b, d, false);
                    else if (d.IsEngine) Engine(b, d);
                    else Tank(b, d);
                    break;
            }
            var go = b.ToGameObject(d.Id, parent);
            go.name = d.Name;
            return go;
        }

        // ---------- detalhes comuns ----------
        static void Rings(MeshBuilder b, float r, float y, float tube = 0.012f)
            => b.AddTorus(MaterialKit.Rivet, r, tube, Seg, 8, T(0, y, 0));

        static void Rivets(MeshBuilder b, float r, float y, int n, float size = 0.012f)
        {
            for (int i = 0; i < n; i++)
            {
                float a = MeshBuilder.Tau * i / n;
                b.AddSphere(MaterialKit.Rivet, size, 6, 4, T(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r));
            }
        }

        static void Seams(MeshBuilder b, float r, float h, int n, float w = 0.008f)
        {
            for (int i = 0; i < n; i++)
            {
                float a = MeshBuilder.Tau * i / n;
                b.AddBox(MaterialKit.Dark, new Vector3(w, h * 0.98f, w), T(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r) * Matrix4x4.Rotate(Quaternion.Euler(0, a * Mathf.Rad2Deg, 0)));
            }
        }

        static void Decal(MeshBuilder b, float r, float y, float width, float height, Texture2D tex)
        {
            var m = MaterialKit.Textured("decal" + tex.name, tex, true);
            b.AddQuad(m, new Vector2(width, height), T(0, y, r + 0.004f));
        }

        // ---------- tanques ----------
        static void Tank(MeshBuilder b, PartDef d)
        {
            float r = d.Radius, h = d.Height;
            var hull = d.Id == "tkG" || d.Id == "tkX" ? MaterialKit.Paint("#f1f1f4", 0.1f, 0.6f)
                     : d.Id == "tkS" || d.Id == "tkMini" ? MaterialKit.Paint("#ffffff", 0.1f, 0.6f)
                     : MaterialKit.Hull;
            b.AddCylinder(hull, r, r, h, Seg, Matrix4x4.identity, true);
            Rings(b, r, h / 2 - 0.02f);
            Rings(b, r, -h / 2 + 0.02f);
            Rivets(b, r + 0.002f, h / 2 - 0.06f, Mathf.RoundToInt(r * 28));
            Rivets(b, r + 0.002f, -h / 2 + 0.06f, Mathf.RoundToInt(r * 28));
            Seams(b, r + 0.001f, h, 6);
            // faixa laranja
            b.AddCylinder(MaterialKit.Orange, r * 1.004f, r * 1.004f, Mathf.Min(0.12f, h * 0.15f), Seg, T(0, h * 0.28f, 0), false);
            if (h > 2.2f) b.AddCylinder(MaterialKit.Orange, r * 1.004f, r * 1.004f, 0.12f, Seg, T(0, -h * 0.28f, 0), false);
            // tubulação externa
            if (h > 2f)
                b.AddTube(MaterialKit.Metal("#b9bfc9"), new[] { new Vector3(r * 1.03f, -h / 2 + .2f, 0), new Vector3(r * 1.06f, 0, 0), new Vector3(r * 1.03f, h / 2 - .2f, 0) }, 0.025f, 6, 8, Matrix4x4.identity);
            if (d.Id == "tkX" || d.Id == "tkG")
                Decal(b, r, 0, r * 1.4f, r * 0.36f, ProceduralTextures.Text("MACACOS", Color.black, 6));
        }

        // ---------- motores ----------
        static void Bell(MeshBuilder b, float r, float h, float yTop)
        {
            // bocal em sino (perfil de baixo para cima)
            var p = new[]
            {
                new Vector2(r * 0.95f, yTop - h), new Vector2(r * 0.86f, yTop - h * 0.78f), new Vector2(r * 0.66f, yTop - h * 0.5f),
                new Vector2(r * 0.46f, yTop - h * 0.25f), new Vector2(r * 0.36f, yTop),
            };
            var outer = MaterialKit.Metal("#59606b", 0.7f);
            b.AddLathe(outer, p, Seg, Matrix4x4.identity);
            b.AddTorus(MaterialKit.Metal("#c8ccd4", 0.8f), r * 0.95f, 0.018f, Seg, 8, T(0, yTop - h, 0));
            for (int i = 1; i < 4; i++)
                b.AddTorus(MaterialKit.Rivet, Mathf.Lerp(r * 0.46f, r * 0.9f, i / 4f), 0.01f, Seg, 6, T(0, yTop - h * (0.25f + i * 0.2f), 0));
        }

        static void Engine(MeshBuilder b, PartDef d)
        {
            float r = d.Radius, h = d.Height;
            float cyl = h * 0.35f;
            b.AddCylinder(MaterialKit.Dark, r * 0.9f, r * 0.9f, cyl, Seg, T(0, h / 2 - cyl / 2, 0));
            Rings(b, r * 0.9f, h / 2 - cyl);
            // turbobombas
            for (int i = 0; i < 3; i++)
            {
                float a = MeshBuilder.Tau * i / 3f;
                b.AddCylinder(MaterialKit.Metal("#8d95a1"), r * 0.14f, r * 0.14f, cyl * 0.9f, 14, T(Mathf.Sin(a) * r * 0.78f, h / 2 - cyl / 2, Mathf.Cos(a) * r * 0.78f));
            }
            Bell(b, r, h - cyl, h / 2 - cyl);
            // tubos de injeção
            b.AddTube(MaterialKit.Metal("#c9a24a", 0.8f), new[] { new Vector3(r * .55f, h / 2 - cyl, 0), new Vector3(r * .7f, h / 2 - cyl - 0.15f * h, 0), new Vector3(r * .62f, -h / 2 + 0.2f * h, 0) }, 0.014f, 6, 6, Matrix4x4.identity);
        }

        static void Booster(MeshBuilder b, PartDef d, bool solid)
        {
            float r = d.Radius, h = d.Height;
            var body = solid ? MaterialKit.Paint("#f2f2f2", 0.1f, 0.55f) : MaterialKit.Paint("#d9dde3", 0.2f, 0.6f);
            float nose = r * 1.6f, bodyH = h - nose - r * 0.7f;
            b.AddCylinder(body, r, r, bodyH, Seg, T(0, h / 2 - nose - bodyH / 2, 0));
            // ogiva
            var np = new Vector2[8];
            for (int i = 0; i < 8; i++) { float t = i / 7f; np[i] = new Vector2(r * Mathf.Cos(t * Mathf.PI / 2), h / 2 - nose + nose * Mathf.Sin(t * Mathf.PI / 2) * 0.98f); }
            b.AddLathe(solid ? MaterialKit.Orange : body, np, Seg, Matrix4x4.identity);
            Rings(b, r, h / 2 - nose, 0.01f);
            for (int i = 0; i < 3; i++) b.AddCylinder(MaterialKit.Dark, r * 1.005f, r * 1.005f, 0.04f, Seg, T(0, h / 2 - nose - bodyH * (0.2f + i * 0.3f), 0), false);
            // bocal
            Bell(b, r * 0.85f, r * 0.9f, -h / 2 + r * 0.9f);
            b.AddCylinder(MaterialKit.Metal("#59606b"), r * 0.95f, r * 0.95f, r * 0.12f, Seg, T(0, -h / 2 + r * 0.9f, 0));
            // suporte de fixação
            b.AddBox(MaterialKit.Metal("#9aa0aa"), new Vector3(0.1f, 0.12f, r * 0.7f), T(-r * 1.0f, h * 0.25f, 0));
            b.AddBox(MaterialKit.Metal("#9aa0aa"), new Vector3(0.1f, 0.12f, r * 0.7f), T(-r * 1.0f, -h * 0.25f, 0));
        }

        // ---------- comando ----------
        static void Capsule(MeshBuilder b, PartDef d, int crew)
        {
            float r = d.Radius, h = d.Height;
            // casco cônico (perfil de baixo para cima)
            var p = new[] { new Vector2(r, -h / 2), new Vector2(r * 0.98f, -h * 0.28f), new Vector2(r * 0.72f, h * 0.1f), new Vector2(r * 0.42f, h * 0.38f), new Vector2(r * 0.14f, h * 0.5f), new Vector2(0, h * 0.5f + 0.001f) };
            b.AddLathe(MaterialKit.Paint("#e9eaee", 0.2f, 0.6f), p, Seg, Matrix4x4.identity);
            // base escura (escudo)
            b.AddCylinder(MaterialKit.Get("ablative", MaterialKit.Hex("#2a2420"), 0f, 0.15f), r * 1.01f, r * 1.01f, 0.08f, Seg, T(0, -h / 2 + 0.04f, 0));
            Rings(b, r * 0.99f, -h * 0.3f);
            // janelas
            for (int i = 0; i < crew; i++)
            {
                float a = (i - (crew - 1) / 2f) * 0.8f;
                var xf = Matrix4x4.Rotate(Quaternion.Euler(0, a * Mathf.Rad2Deg, 0)) * T(0, h * 0.1f, r * 0.62f) * Matrix4x4.Rotate(Quaternion.Euler(-28, 0, 0));
                b.AddCylinder(MaterialKit.Metal("#c8ccd4"), r * 0.17f, r * 0.17f, 0.03f, 20, xf * Matrix4x4.Rotate(Quaternion.Euler(90, 0, 0)));
                b.AddSphere(MaterialKit.Glass, r * 0.14f, 14, 8, xf, 0, Mathf.PI / 2f);
            }
            // escotilha e antena
            b.AddTorus(MaterialKit.Rivet, r * 0.2f, 0.012f, 20, 6, T(0, h * 0.5f - 0.02f, 0));
            b.AddCylinder(MaterialKit.Metal("#c8ccd4"), 0.012f, 0.012f, 0.25f, 8, T(0, h * 0.5f + 0.1f, 0));
            b.AddSphere(MaterialKit.Led("#ff3030"), 0.025f, 8, 6, T(0, h * 0.5f + 0.23f, 0));
            // bandeira/decalque
            Decal(b, r * 0.9f, -h * 0.12f, r * 0.9f, r * 0.2f, ProceduralTextures.Text("MACACOS", Color.black, 5));
            var fl = MaterialKit.Textured("flag_eua", ProceduralTextures.Flag("eua"));
            b.AddQuad(fl, new Vector2(r * .3f, r * .19f), T(r * .55f, -h * .25f, r * .85f));
        }

        static void Pod(MeshBuilder b, PartDef d)
        {
            float r = d.Radius, h = d.Height;
            b.AddCylinder(MaterialKit.Paint("#d9dde3", 0.2f, 0.55f), r, r * 0.8f, h, Seg, Matrix4x4.identity);
            b.AddSphere(MaterialKit.Glass, r * 0.72f, 24, 12, T(0, h * 0.42f, 0), 0, Mathf.PI / 2f);
            b.AddBox(MaterialKit.Dark, new Vector3(r * 1.1f, 0.2f, r * 0.7f), T(0, h * 0.1f, r * 0.35f));
            b.AddBox(MaterialKit.Led("#38d66b"), new Vector3(r * .6f, .03f, .03f), T(0, h * .16f, r * .72f));
            b.AddBox(MaterialKit.Orange, new Vector3(r * 1.5f, 0.04f, r * 0.02f), T(0, -h * .3f, r));
            Rings(b, r, -h / 2 + 0.02f);
        }

        static void Probe(MeshBuilder b, PartDef d)
        {
            float r = d.Radius, h = d.Height;
            b.AddCylinder(MaterialKit.Gold, r * 0.9f, r, h * 0.7f, 24, T(0, -h * 0.1f, 0));
            b.AddSphere(MaterialKit.Metal("#c8ccd4"), r * 0.55f, 20, 12, T(0, h * 0.25f, 0), 0, Mathf.PI / 2f);
            b.AddBox(MaterialKit.Dark, new Vector3(r * .8f, .08f, .02f), T(0, -h * .1f, r * .96f));
            for (int i = 0; i < 4; i++)
            {
                float a = MeshBuilder.Tau * i / 4f;
                b.AddCylinder(MaterialKit.Metal("#e8ebef"), 0.01f, 0.01f, r * 1.8f, 6, TR(new Vector3(Mathf.Sin(a) * r * 0.9f, h * 0.25f, Mathf.Cos(a) * r * 0.9f), new Vector3(Mathf.Cos(a) * 50, 0, -Mathf.Sin(a) * 50)));
            }
            b.AddCylinder(MaterialKit.Metal("#c8ccd4"), 0.012f, 0.012f, 0.35f, 8, T(0, h * 0.5f + 0.1f, 0));
            b.AddSphere(MaterialKit.Led("#ffd23a"), 0.03f, 8, 6, T(0, h * 0.5f + 0.28f, 0));
            Rings(b, r * 0.95f, -h * 0.45f);
        }

        // ---------- utilitários ----------
        static void Chute(MeshBuilder b, PartDef d)
        {
            float r = d.Radius, h = d.Height;
            b.AddCylinder(MaterialKit.Paint("#d9dde3"), r, r, h * 0.6f, Seg, T(0, -h * 0.2f, 0));
            var p = new[] { new Vector2(r, 0), new Vector2(r * 0.8f, h * 0.18f), new Vector2(r * 0.4f, h * 0.35f), new Vector2(0.001f, h * 0.4f) };
            b.AddLathe(MaterialKit.Orange, p, Seg, T(0, h * 0.1f, 0));
            Rings(b, r, -h * 0.5f + 0.02f);
            Rivets(b, r + 0.002f, -h * 0.1f, 14);
        }

        static void Decoupler(MeshBuilder b, PartDef d)
        {
            float r = d.Radius, h = d.Height;
            b.AddCylinder(MaterialKit.Get("dec", MaterialKit.Hex("#242830"), 0.7f, 0.45f), r, r, h, Seg, Matrix4x4.identity);
            b.AddTorus(MaterialKit.Orange, r, 0.016f, Seg, 6, T(0, 0, 0));
            for (int i = 0; i < 8; i++)
            {
                float a = MeshBuilder.Tau * i / 8f;
                b.AddBox(MaterialKit.Metal("#9aa0aa"), new Vector3(0.05f, h * 0.7f, 0.05f), T(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r));
            }
        }

        static void Legs(MeshBuilder b, PartDef d)
        {
            float r = d.Radius, h = d.Height;
            b.AddCylinder(MaterialKit.Metal("#59606b"), r, r, h * 0.28f, Seg, T(0, h * 0.36f, 0));
            for (int i = 0; i < 4; i++)
            {
                float a = MeshBuilder.Tau * i / 4f + Mathf.PI / 4f;
                var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                var cp = new[] { dir * r * 0.9f + Vector3.up * h * 0.3f, dir * r * 1.5f + Vector3.up * -h * 0.1f, dir * r * 2.1f + Vector3.up * -h * 0.5f };
                b.AddTube(MaterialKit.Metal("#9aa0aa"), cp, 0.035f, 6, 8, Matrix4x4.identity);
                b.AddCylinder(MaterialKit.Dark, 0.12f, 0.12f, 0.04f, 14, T(cp[2].x, cp[2].y - 0.02f, cp[2].z));
                b.AddTube(MaterialKit.Metal("#c8ccd4"), new[] { dir * r * 0.9f + Vector3.up * -h * 0.1f, dir * r * 1.7f + Vector3.up * -h * 0.2f }, 0.018f, 3, 6, Matrix4x4.identity);
            }
        }

        static void Shield(MeshBuilder b, PartDef d)
        {
            float r = d.Radius, h = d.Height;
            var p = new[] { new Vector2(0.001f, -h / 2), new Vector2(r * 0.7f, -h / 2 + 0.01f), new Vector2(r, -h * 0.1f), new Vector2(r * 0.95f, h / 2) };
            b.AddLathe(MaterialKit.Get("ablative", MaterialKit.Hex("#2a2420"), 0f, 0.15f), p, Seg, Matrix4x4.identity);
            Rings(b, r * 0.95f, h / 2);
        }

        static void Adapter(MeshBuilder b, PartDef d)
        {
            float r = d.Radius, h = d.Height, r2 = 0.625f;
            var p = new[] { new Vector2(r, -h / 2), new Vector2(r, -h / 2 + 0.04f), new Vector2(r2, h / 2 - 0.04f), new Vector2(r2, h / 2) };
            b.AddLathe(MaterialKit.Hull, p, Seg, Matrix4x4.identity);
            Rings(b, r, -h / 2 + 0.02f);
            Rings(b, r2, h / 2 - 0.02f);
        }

        static void Truss(MeshBuilder b, PartDef d)
        {
            float r = d.Radius, h = d.Height;
            for (int i = 0; i < 4; i++)
            {
                float a = MeshBuilder.Tau * i / 4f + Mathf.PI / 4f;
                var pos = new Vector3(Mathf.Sin(a) * r * 0.75f, 0, Mathf.Cos(a) * r * 0.75f);
                b.AddCylinder(MaterialKit.Metal("#b9bfc9"), 0.03f, 0.03f, h, 8, T(pos.x, pos.y, pos.z));
            }
            for (int k = 0; k < 4; k++)
            {
                float y0 = -h / 2 + h * k / 4f, y1 = y0 + h / 4f;
                for (int i = 0; i < 4; i++)
                {
                    float a0 = MeshBuilder.Tau * i / 4f + Mathf.PI / 4f, a1 = MeshBuilder.Tau * (i + 1) / 4f + Mathf.PI / 4f;
                    var A = new Vector3(Mathf.Sin(a0) * r * 0.75f, y0, Mathf.Cos(a0) * r * 0.75f);
                    var B = new Vector3(Mathf.Sin(a1) * r * 0.75f, y1, Mathf.Cos(a1) * r * 0.75f);
                    b.AddTube(MaterialKit.Metal("#9aa0aa"), new[] { A, B }, 0.015f, 2, 6, Matrix4x4.identity);
                }
            }
            b.AddCylinder(MaterialKit.Metal("#59606b"), r * 0.8f, r * 0.8f, 0.04f, 24, T(0, h / 2, 0));
            b.AddCylinder(MaterialKit.Metal("#59606b"), r * 0.8f, r * 0.8f, 0.04f, 24, T(0, -h / 2, 0));
        }

        static void Dock(MeshBuilder b, PartDef d)
        {
            float r = d.Radius, h = d.Height;
            b.AddCylinder(MaterialKit.Metal("#c8ccd4"), r, r, h, Seg, Matrix4x4.identity);
            b.AddTorus(MaterialKit.Get("dockring", MaterialKit.Hex("#d9a43a"), 0.8f, 0.6f), r * 0.7f, 0.04f, Seg, 10, T(0, h / 2, 0));
            for (int i = 0; i < 3; i++)
            {
                float a = MeshBuilder.Tau * i / 3f;
                b.AddBox(MaterialKit.Led("#38d66b"), new Vector3(0.04f, 0.03f, 0.04f), T(Mathf.Sin(a) * r * .88f, h / 2, Mathf.Cos(a) * r * .88f));
            }
        }

        static void Battery(MeshBuilder b, PartDef d)
        {
            float r = d.Radius, h = d.Height;
            b.AddCylinder(MaterialKit.Paint("#2d4c8c", 0.3f, 0.5f), r, r, h, Seg, Matrix4x4.identity);
            b.AddCylinder(MaterialKit.Led("#38d66b"), r * 1.01f, r * 1.01f, 0.05f, Seg, T(0, h * 0.2f, 0), false);
            Rings(b, r, h / 2 - 0.02f);
            Rings(b, r, -h / 2 + 0.02f);
        }

        static void Lab(MeshBuilder b, PartDef d)
        {
            float r = d.Radius, h = d.Height;
            b.AddCylinder(MaterialKit.Paint("#eef0f3", 0.15f, 0.6f), r, r, h, Seg, Matrix4x4.identity);
            Rings(b, r, h / 2 - 0.02f); Rings(b, r, -h / 2 + 0.02f);
            for (int i = 0; i < 6; i++)
            {
                float a = MeshBuilder.Tau * i / 6f;
                var xf = Matrix4x4.Rotate(Quaternion.Euler(0, a * Mathf.Rad2Deg, 0)) * T(0, h * 0.1f, r);
                b.AddSphere(MaterialKit.Glass, 0.12f, 12, 8, xf * Matrix4x4.Rotate(Quaternion.Euler(90, 0, 0)), 0, Mathf.PI / 2f);
                b.AddTorus(MaterialKit.Metal("#c8ccd4"), 0.12f, 0.012f, 16, 6, xf * Matrix4x4.Rotate(Quaternion.Euler(90, 0, 0)));
            }
            Seams(b, r + 0.001f, h, 8);
            b.AddCylinder(MaterialKit.Orange, r * 1.004f, r * 1.004f, 0.1f, Seg, T(0, -h * 0.3f, 0), false);
            Decal(b, r, -h * 0.05f, r * 1.2f, r * 0.3f, ProceduralTextures.Text("LAB", Color.black, 6));
        }

        static void Antenna(MeshBuilder b, PartDef d)
        {
            float h = d.Height, w = d.Width;
            b.AddCylinder(MaterialKit.Metal("#9aa0aa"), 0.04f, 0.05f, 0.1f, 12, T(0, -h / 2 + 0.05f, 0));
            b.AddCylinder(MaterialKit.Metal("#c8ccd4"), 0.015f, 0.015f, h * 0.7f, 8, T(0, 0, 0));
            if (d.Id == "ant")
            {
                b.AddSphere(MaterialKit.Led("#ffd23a"), 0.03f, 8, 6, T(0, h / 2, 0));
                return;
            }
            // prato parabólico
            float dr = w * 0.5f;
            var p = new[] { new Vector2(0.001f, 0), new Vector2(dr * 0.4f, 0.015f), new Vector2(dr * 0.75f, 0.06f), new Vector2(dr, 0.14f) };
            var xf = T(0, h * 0.3f, 0) * Matrix4x4.Rotate(Quaternion.Euler(-40, 0, 0));
            b.AddLathe(MaterialKit.Paint("#f4f4f4", 0.2f, 0.5f), p, 28, xf);
            b.AddCylinder(MaterialKit.Metal("#c8ccd4"), 0.01f, 0.01f, dr * 0.9f, 6, xf * T(0, 0.12f, 0));
            b.AddSphere(MaterialKit.Led("#ff3030"), 0.025f, 8, 6, xf * T(0, 0.24f, 0));
        }

        static void Solar(MeshBuilder b, PartDef d)
        {
            float w = d.Width, panels = d.Id == "solar2" ? 4 : 2;
            b.AddCylinder(MaterialKit.Metal("#9aa0aa"), 0.04f, 0.04f, 0.18f, 12, T(0, 0, 0));
            var cell = MaterialKit.Get("solarcell", MaterialKit.Hex("#16295e"), 0.6f, 0.8f, MaterialKit.Hex("#08122e"));
            var frame = MaterialKit.Metal("#c8ccd4");
            float pw = w * 1.35f, ph = w * 0.9f;
            for (int i = 0; i < panels; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float tier = Mathf.Floor(i / 2f);
                float x = side * (0.12f + pw * 0.5f + tier * (pw + 0.04f));
                b.AddBox(frame, new Vector3(pw, 0.015f, ph), T(x, 0, 0));
                b.AddBox(cell, new Vector3(pw - 0.03f, 0.02f, ph - 0.03f), T(x, 0.004f, 0));
                for (int g = 1; g < 4; g++) b.AddBox(frame, new Vector3(0.006f, 0.022f, ph - 0.03f), T(x - pw / 2 + pw * g / 4f, 0.005f, 0));
            }
            b.AddBox(MaterialKit.Metal("#9aa0aa"), new Vector3(pw * panels * 0.5f + 0.1f, 0.012f, 0.02f), T(0, -0.012f, 0));
        }

        static void Instrument(MeshBuilder b, PartDef d)
        {
            float w = d.Width, h = d.Height;
            b.AddBox(MaterialKit.Paint("#d9dde3", 0.3f, 0.5f), new Vector3(w * 0.6f, h * 0.6f, w * 0.6f), Matrix4x4.identity);
            b.AddCylinder(MaterialKit.Metal("#9aa0aa"), 0.025f, 0.025f, 0.12f, 8, T(-w * 0.34f, 0, 0) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, 90)));
            switch (d.Id)
            {
                case "termo": b.AddCylinder(MaterialKit.Metal("#c8ccd4"), 0.01f, 0.01f, 0.28f, 6, T(w * 0.4f, 0, 0) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, 90))); b.AddSphere(MaterialKit.Led("#ff3030"), 0.03f, 8, 6, T(w * 0.55f, 0, 0)); break;
                case "baro": b.AddSphere(MaterialKit.Metal("#c8ccd4"), 0.1f, 14, 8, T(w * 0.45f, 0, 0)); b.AddTorus(MaterialKit.Dark, 0.1f, 0.01f, 16, 6, T(w * 0.45f, 0, 0)); break;
                case "grav": b.AddCylinder(MaterialKit.Metal("#c8ccd4"), 0.1f, 0.1f, 0.05f, 16, T(w * 0.45f, 0, 0) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, 90))); b.AddSphere(MaterialKit.Led("#38d66b"), 0.04f, 8, 6, T(w * 0.45f, 0, 0)); break;
                default: b.AddCylinder(MaterialKit.Dark, 0.08f, 0.08f, 0.1f, 14, T(w * 0.45f, 0, 0) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, 90))); b.AddBox(MaterialKit.Metal("#c8ccd4"), new Vector3(0.02f, 0.2f, 0.2f), T(w * 0.55f, 0, 0)); break;
            }
        }

        static void Fin(MeshBuilder b, PartDef d)
        {
            float h = d.Height;
            var poly = new[] { new Vector2(0, -h / 2), new Vector2(0.55f, -h / 2), new Vector2(0.55f, -h / 2 + 0.1f), new Vector2(0.05f, h / 2), new Vector2(0, h / 2) };
            b.AddPrism(MaterialKit.Paint("#c9ccd2", 0.3f, 0.5f), poly, 0.03f, T(0.04f, 0, 0));
            b.AddPrism(MaterialKit.Orange, new[] { new Vector2(0.4f, -h / 2), new Vector2(0.55f, -h / 2), new Vector2(0.55f, -h / 2 + 0.1f), new Vector2(0.43f, -h / 2 + .3f) }, 0.034f, T(0.04f, 0, 0));
        }
    }
}
