using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MacacosNoEspaco.Models
{
    /// <summary>
    /// Acumula primitivas (revolução, esfera, toro, caixa, tubo, prisma) em UMA malha com um submesh por material.
    /// Tudo gira em torno do eixo Y (como o LatheGeometry do three.js). A orientação dos triângulos é corrigida
    /// a partir das normais, então a ordem do perfil só precisa ir de baixo para cima para a superfície externa.
    /// </summary>
    public sealed class MeshBuilder
    {
        public const float Tau = Mathf.PI * 2f;

        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<Material> order = new List<Material>();
        readonly Dictionary<Material, List<int>> tris = new Dictionary<Material, List<int>>();

        public int VertexCount => v.Count;

        List<int> Tris(Material m)
        {
            if (!tris.TryGetValue(m, out var l)) { l = new List<int>(); tris[m] = l; order.Add(m); }
            return l;
        }

        // triângulo com orientação corrigida: a face frontal do Unity aponta para cross(b-a, c-a)
        void Tri(List<int> t, int a, int b, int c)
        {
            Vector3 cr = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            Vector3 nn = n[a] + n[b] + n[c];
            if (Vector3.Dot(cr, nn) < 0f) { int x = b; b = c; c = x; }
            t.Add(a); t.Add(b); t.Add(c);
        }

        // quad a,b (aresta 1) e c,d (aresta 2)
        void Quad(List<int> t, int a, int b, int c, int d) { Tri(t, a, b, c); Tri(t, b, d, c); }

        int Add(Vector3 pos, Vector3 nor, Vector2 tex)
        {
            v.Add(pos); n.Add(nor); uv.Add(tex);
            return v.Count - 1;
        }

        // ---------- superfície de revolução ----------
        /// <param name="p">perfil (raio, altura) de baixo para cima</param>
        public void AddLathe(Material m, Vector2[] p, int seg, Matrix4x4 xf, float phi0 = 0f, float phiLen = Tau, float smoothDeg = 45f)
        {
            int count = p.Length;
            if (count < 2 || seg < 3) return;
            Matrix4x4 nrm = xf.inverse.transpose;
            var sn = new Vector2[count - 1];
            for (int i = 0; i < count - 1; i++)
            {
                Vector2 d = p[i + 1] - p[i];
                sn[i] = d.sqrMagnitude < 1e-12f ? Vector2.zero : new Vector2(d.y, -d.x).normalized;
            }
            float cosThr = Mathf.Cos(smoothDeg * Mathf.Deg2Rad);
            var t = Tris(m);
            float vAcc = 0f;

            for (int i = 0; i < count - 1; i++)
            {
                if (sn[i] == Vector2.zero) continue;
                Vector2 n0 = sn[i], n1 = sn[i];
                if (i > 0 && sn[i - 1] != Vector2.zero && Vector2.Dot(sn[i - 1], sn[i]) > cosThr) n0 = (sn[i - 1] + sn[i]).normalized;
                if (i < count - 2 && sn[i + 1] != Vector2.zero && Vector2.Dot(sn[i + 1], sn[i]) > cosThr) n1 = (sn[i] + sn[i + 1]).normalized;
                float len = (p[i + 1] - p[i]).magnitude;
                int baseIdx = v.Count;

                for (int j = 0; j <= seg; j++)
                {
                    float u = (float)j / seg;
                    float phi = phi0 + phiLen * u;
                    float s = Mathf.Sin(phi), c = Mathf.Cos(phi);
                    Add(xf.MultiplyPoint3x4(new Vector3(p[i].x * s, p[i].y, p[i].x * c)),
                        nrm.MultiplyVector(new Vector3(n0.x * s, n0.y, n0.x * c)).normalized, new Vector2(u, vAcc));
                    Add(xf.MultiplyPoint3x4(new Vector3(p[i + 1].x * s, p[i + 1].y, p[i + 1].x * c)),
                        nrm.MultiplyVector(new Vector3(n1.x * s, n1.y, n1.x * c)).normalized, new Vector2(u, vAcc + len));
                }
                for (int j = 0; j < seg; j++)
                {
                    int a = baseIdx + 2 * j, b = a + 1, c2 = a + 2, d = a + 3;
                    Quad(t, a, b, c2, d);
                }
                vAcc += len;
            }
        }

        public void AddCylinder(Material m, float rBottom, float rTop, float h, int seg, Matrix4x4 xf, bool caps = true)
        {
            Vector2[] p = caps
                ? new[] { new Vector2(0, -h / 2), new Vector2(rBottom, -h / 2), new Vector2(rTop, h / 2), new Vector2(0, h / 2) }
                : new[] { new Vector2(rBottom, -h / 2), new Vector2(rTop, h / 2) };
            AddLathe(m, p, seg, xf, 0f, Tau, 50f);
        }

        /// <summary>Esfera (ou calota). theta=0 é o topo (+Y); thetaStart/thetaLen seguem o three.js.</summary>
        public void AddSphere(Material m, float radius, int seg, int rings, Matrix4x4 xf,
            float thetaStart = 0f, float thetaLen = Mathf.PI, float phiStart = 0f, float phiLen = Tau)
        {
            var p = new Vector2[rings + 1];
            for (int k = 0; k <= rings; k++)
            {
                float th = thetaStart + thetaLen - thetaLen * k / rings;   // de baixo para cima
                p[k] = new Vector2(radius * Mathf.Sin(th), radius * Mathf.Cos(th));
            }
            AddLathe(m, p, seg, xf, phiStart, phiLen, 80f);
        }

        /// <summary>Toro com o furo ao longo de Y (anel "deitado").</summary>
        public void AddTorus(Material m, float major, float minor, int segMajor, int segMinor, Matrix4x4 xf, float arc = Tau)
        {
            var p = new Vector2[segMinor + 1];
            for (int k = 0; k <= segMinor; k++)
            {
                float a = Tau * k / segMinor;
                p[k] = new Vector2(major + minor * Mathf.Cos(a), minor * Mathf.Sin(a));
            }
            AddLathe(m, p, segMajor, xf, 0f, arc, 100f);
        }

        // ---------- caixa ----------
        public void AddBox(Material m, Vector3 size, Matrix4x4 xf)
        {
            Matrix4x4 nrm = xf.inverse.transpose;
            Vector3 h = size * 0.5f;
            var t = Tris(m);
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            for (int f = 0; f < 6; f++)
            {
                Vector3 d = dirs[f];
                Vector3 r = Vector3.Cross(d, Mathf.Abs(d.y) > .5f ? Vector3.forward : Vector3.up).normalized;
                Vector3 u = Vector3.Cross(d, r).normalized;
                Vector3 c = Vector3.Scale(d, h);
                Vector3 rr = Vector3.Scale(r, h), uu = Vector3.Scale(u, h);
                Vector3 nn = nrm.MultiplyVector(d).normalized;
                int a = Add(xf.MultiplyPoint3x4(c - rr - uu), nn, new Vector2(0, 0));
                int b = Add(xf.MultiplyPoint3x4(c + rr - uu), nn, new Vector2(1, 0));
                int c2 = Add(xf.MultiplyPoint3x4(c - rr + uu), nn, new Vector2(0, 1));
                int d2 = Add(xf.MultiplyPoint3x4(c + rr + uu), nn, new Vector2(1, 1));
                Quad(t, a, b, c2, d2);
            }
        }

        /// <summary>Retângulo voltado para +Z (decalques, bandeiras), UV 0..1.</summary>
        public void AddQuad(Material m, Vector2 size, Matrix4x4 xf)
        {
            Matrix4x4 nrm = xf.inverse.transpose;
            Vector3 nn = nrm.MultiplyVector(Vector3.forward).normalized;
            float hx = size.x * .5f, hy = size.y * .5f;
            var t = Tris(m);
            int a = Add(xf.MultiplyPoint3x4(new Vector3(-hx, -hy, 0)), nn, new Vector2(1, 0));
            int b = Add(xf.MultiplyPoint3x4(new Vector3(hx, -hy, 0)), nn, new Vector2(0, 0));
            int c = Add(xf.MultiplyPoint3x4(new Vector3(-hx, hy, 0)), nn, new Vector2(1, 1));
            int d = Add(xf.MultiplyPoint3x4(new Vector3(hx, hy, 0)), nn, new Vector2(0, 1));
            Quad(t, a, b, c, d);
        }

        // ---------- tubo ao longo de uma curva Catmull-Rom ----------
        public void AddTube(Material m, IList<Vector3> control, float radius, int samplesPerSpan, int around, Matrix4x4 xf)
        {
            if (control.Count < 2) return;
            var pts = Spline(control, samplesPerSpan);
            int count = pts.Count;
            var t = Tris(m);
            Matrix4x4 nrm = xf.inverse.transpose;

            Vector3 tan0 = (pts[1] - pts[0]).normalized;
            Vector3 normal = Mathf.Abs(Vector3.Dot(tan0, Vector3.up)) < .95f ? Vector3.Cross(tan0, Vector3.up).normalized : Vector3.Cross(tan0, Vector3.right).normalized;
            int baseIdx = v.Count;
            for (int i = 0; i < count; i++)
            {
                Vector3 tan = i == 0 ? (pts[1] - pts[0]) : i == count - 1 ? (pts[i] - pts[i - 1]) : (pts[i + 1] - pts[i - 1]);
                tan.Normalize();
                normal = (normal - Vector3.Dot(normal, tan) * tan).normalized;
                Vector3 bin = Vector3.Cross(tan, normal);
                for (int j = 0; j <= around; j++)
                {
                    float a = Tau * j / around;
                    Vector3 dir = normal * Mathf.Cos(a) + bin * Mathf.Sin(a);
                    Add(xf.MultiplyPoint3x4(pts[i] + dir * radius), nrm.MultiplyVector(dir).normalized, new Vector2((float)j / around, (float)i / (count - 1)));
                }
            }
            int stride = around + 1;
            for (int i = 0; i < count - 1; i++)
                for (int j = 0; j < around; j++)
                {
                    int a = baseIdx + i * stride + j, b = a + 1, c = a + stride, d = c + 1;
                    Quad(t, a, b, c, d);
                }
        }

        static List<Vector3> Spline(IList<Vector3> c, int perSpan)
        {
            var r = new List<Vector3>();
            int cnt = c.Count;
            for (int i = 0; i < cnt - 1; i++)
            {
                Vector3 p0 = c[Mathf.Max(i - 1, 0)], p1 = c[i], p2 = c[i + 1], p3 = c[Mathf.Min(i + 2, cnt - 1)];
                for (int k = 0; k < perSpan; k++) r.Add(CatmullRom(p0, p1, p2, p3, (float)k / perSpan));
            }
            r.Add(c[cnt - 1]);
            return r;
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
            => 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t);

        // ---------- prisma de polígono convexo (aletas) ----------
        public void AddPrism(Material m, IList<Vector2> poly, float depth, Matrix4x4 xf)
        {
            int cnt = poly.Count;
            if (cnt < 3) return;
            Matrix4x4 nrm = xf.inverse.transpose;
            var t = Tris(m);
            float hd = depth * .5f;
            float area = 0f;
            for (int i = 0; i < cnt; i++) { Vector2 a = poly[i], b = poly[(i + 1) % cnt]; area += a.x * b.y - b.x * a.y; }
            bool ccw = area > 0f;

            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? hd : -hd;
                Vector3 nn = nrm.MultiplyVector(new Vector3(0, 0, side == 0 ? 1f : -1f)).normalized;
                int b0 = v.Count;
                for (int i = 0; i < cnt; i++) Add(xf.MultiplyPoint3x4(new Vector3(poly[i].x, poly[i].y, z)), nn, poly[i]);
                for (int i = 1; i < cnt - 1; i++) Tri(t, b0, b0 + i, b0 + i + 1);
            }
            for (int i = 0; i < cnt; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % cnt];
                Vector2 e = (b - a).normalized;
                Vector2 o = ccw ? new Vector2(e.y, -e.x) : new Vector2(-e.y, e.x);
                Vector3 nn = nrm.MultiplyVector(new Vector3(o.x, o.y, 0)).normalized;
                int i0 = Add(xf.MultiplyPoint3x4(new Vector3(a.x, a.y, hd)), nn, Vector2.zero);
                int i1 = Add(xf.MultiplyPoint3x4(new Vector3(b.x, b.y, hd)), nn, Vector2.right);
                int i2 = Add(xf.MultiplyPoint3x4(new Vector3(a.x, a.y, -hd)), nn, Vector2.up);
                int i3 = Add(xf.MultiplyPoint3x4(new Vector3(b.x, b.y, -hd)), nn, Vector2.one);
                Quad(t, i0, i1, i2, i3);
            }
        }

        // ---------- saída ----------
        public Mesh ToMesh(string name, out Material[] materials)
        {
            var mesh = new Mesh { name = name };
            if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = order.Count;
            for (int i = 0; i < order.Count; i++) mesh.SetTriangles(tris[order[i]], i, false);
            mesh.RecalculateBounds();
            materials = order.ToArray();
            return mesh;
        }

        public GameObject ToGameObject(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var mesh = ToMesh(name, out var mats);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            return go;
        }
    }
}
