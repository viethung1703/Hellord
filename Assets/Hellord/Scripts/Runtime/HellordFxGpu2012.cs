using System.Collections.Generic;
using HellordRollFxPort;
using UnityEngine;

// t2012 (VH approved Dec 4 2026: "move the CPU-drawn FX to real GPU shaders"): Hellord FX's own shaders (Resources/HellordShaders:
// EnemyTellFX_Ground, EnemyTellFX_Sprite (t1975 tells), ThrownFX_Patch (t2002 thrown / ground patches), RollFX_Ground, RollFX_Ghost, RollFX_Dust
// (t2009 roll FX)) drawn on a unit quad per FX piece by a MeshRenderer, with every live value in a MaterialPropertyBlock. The CPU ports
// (HellordEnemyWire1975, HellordFxWire2002, HellordRollFx2009) stay as the fallback: switch HellordTuning.fxGpu2012 off, or the shader is missing /
// not supported in this build -> the CPU port draws that piece as before.
// Untested on a GPU: the Nov 25 Linux test player was built before these shaders existed.
namespace Hellord
{
    public sealed class FxGpuPiece2012
    {
        public MeshRenderer a, b; public MaterialPropertyBlock mpb; public Transform root;
        public void Hide() { if (a) a.enabled = false; if (b) b.enabled = false; }
    }

    public static class FxGpu2012
    {
        static readonly Dictionary<string, Shader> _sh = new Dictionary<string, Shader>();
        static readonly Dictionary<string, Material[]> _mat = new Dictionary<string, Material[]>();
        static Mesh _quad; static readonly List<string> _logged = new List<string>();
        public static readonly List<string> Log = new List<string>();
        /// <summary>The material is alpha-blended (sprite FX base), 2x multiply (ground / patch body) or additive (glow twin).</summary>
        public enum Blend2012 { Alpha, Mul, Add }

        public static Shader Load(string res, string find)
        {
            if (_sh.TryGetValue(res, out var s)) return s;
            s = Resources.Load<Shader>("HellordShaders/" + res); if (s == null) s = Shader.Find(find);
            _sh[res] = s;
            if (s == null && !_logged.Contains(res)) { _logged.Add(res); Log.Add("shader " + res + " not in this build: CPU port"); Debug.LogWarning("[t2012] shader HellordShaders/" + res + " not in this build: CPU port"); }
            return s;
        }
        public static bool On { get { var T = HellordTuning.I; return T == null || T.fxGpu2012; } }

        /// <summary>Body (layer 0) + glow twin (layer 1) material pair for a material key; null when the shader is missing / unsupported.</summary>
        public static Material[] Pair(string key, string res, string find, Blend2012 body)
        {
            if (_mat.TryGetValue(key, out var p)) return p;
            var sh = Load(res, find);
            if (sh == null || !sh.isSupported) { _mat[key] = null; return null; }
            var a = new Material(sh) { name = key + "_gpu" }; var b = new Material(sh) { name = key + "_gpu_glow" };
            a.SetFloat("_Layer", 0f); b.SetFloat("_Layer", 1f);
            if (body == Blend2012.Alpha) { a.SetFloat("_SrcBlend", 5f); a.SetFloat("_DstBlend", 10f); } else { a.SetFloat("_SrcBlend", 2f); a.SetFloat("_DstBlend", 3f); }
            b.SetFloat("_SrcBlend", 1f); b.SetFloat("_DstBlend", 1f);
            p = new[] { a, b }; _mat[key] = p; return p;
        }
        /// <summary>t2014: set a JSON value with the shader's own property type (Vector/Color vs Float/Range/Int), so a key such as _Tint or _Origin never hits Unity's "already exists with a different type" error.</summary>
        public static void SetAny2014(Material mt, string k, Vector4 v)
        {
            var sh = mt.shader; int i = sh != null ? sh.FindPropertyIndex(k) : -1;
            if (i >= 0)
            {
                var t = sh.GetPropertyType(i);
                if (t == UnityEngine.Rendering.ShaderPropertyType.Color) { mt.SetColor(k, new Color(v.x, v.y, v.z, v.w)); return; }
                if (t == UnityEngine.Rendering.ShaderPropertyType.Vector) { mt.SetVector(k, v); return; }
                if (t == UnityEngine.Rendering.ShaderPropertyType.Texture) return;
            }
            mt.SetFloat(k, v.x);
        }
        /// <summary>Set every material float / vector (the CPU port reads the same dictionaries, so the live overrides land the same way).</summary>
        public static void SetMat(Material[] p, EtfMat1975 m)
        {
            foreach (var kv in m.f)
            {
                string k = kv.Key; if (!p[0].HasProperty(k)) continue; var v = kv.Value;
                SetAny2014(p[0], k, v); SetAny2014(p[1], k, v);
            }
            foreach (var kv in m.c) { if (p[0].HasProperty(kv.Key)) { p[0].SetColor(kv.Key, kv.Value); p[1].SetColor(kv.Key, kv.Value); } }
            if (m.atlasTex != null && p[0].HasProperty("_MainTex")) { p[0].SetTexture("_MainTex", m.atlasTex); p[1].SetTexture("_MainTex", m.atlasTex); }
            if (m.matTex != null && p[0].HasProperty("_MatTex")) { p[0].SetTexture("_MatTex", m.matTex); p[1].SetTexture("_MatTex", m.matTex); }
        }

        public static Mesh Quad()
        {
            if (_quad == null)
            {
                _quad = new Mesh { name = "fxgpu2012_quad" };
                _quad.vertices = new[] { new Vector3(0, 0), new Vector3(1, 0), new Vector3(0, 1), new Vector3(1, 1) };
                _quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
                _quad.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            }
            return _quad;
        }
        public static MeshRenderer MR(Transform root, string n)
        {
            var g = new GameObject(n); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = Quad();
            var r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.enabled = false; return r;
        }
        public static void Ensure(FxGpuPiece2012 P, Transform root)
        {
            if (P.a != null) return;
            P.root = root; P.a = MR(root, "fxgpu2012_a"); P.b = MR(root, "fxgpu2012_b"); P.mpb = new MaterialPropertyBlock();
        }
        /// <summary>Place the quad over the pixel box [x0,x1) x [y0,y1) around the origin pixel (ox, oy): the pixel (kx, ky) covers [kx, kx+1), the same grid as the CPU raster.</summary>
        public static void Place(Renderer r, int ox, int oy, int x0, int y0, int x1, int y1, int order)
        {
            float ppu = HArt.PPU;
            r.transform.position = new Vector3((ox + x0) / ppu, (oy + y0) / ppu, 0f);
            r.transform.localScale = new Vector3((x1 - x0) / ppu, (y1 - y0) / ppu, 1f);
            r.sortingOrder = order; r.enabled = true;
        }
    }

    /// <summary>t2012: every uniform of Hellord/EnemyTell/Ground from the live EtfGP1975 the CPU port rastered (hooks + t2003 table override these per call).</summary>
    public static class FxGpuVals2012
    {
        public static void Ground(MaterialPropertyBlock mp, EtfGP1975 P)
        {
            mp.SetFloat("_Shape", P.Shape); mp.SetFloat("_Radius", P.Radius); mp.SetFloat("_HalfAng", P.HalfAng); mp.SetFloat("_Length", P.Length); mp.SetFloat("_HalfW", P.HalfW); mp.SetFloat("_RingHalf", P.RingHalf);
            mp.SetFloat("_PtStep", P.PtStep); mp.SetFloat("_PtN", P.PtN); mp.SetFloat("_PtR", P.PtR); mp.SetFloat("_Fold", P.Fold); mp.SetFloat("_SqY", P.SqY);
            mp.SetFloat("_Spokes", P.Spokes); mp.SetFloat("_SpokeStep", P.SpokeStep); mp.SetFloat("_SpokeK", P.SpokeK); mp.SetFloat("_SpokeGlow", P.SpokeGlow); mp.SetFloat("_SpokeIn", P.SpokeIn); mp.SetFloat("_Inner", P.Inner);
            mp.SetFloat("_CommitS", P.CommitS); mp.SetFloat("_SnapS", P.SnapS); mp.SetFloat("_OutS", P.OutS); mp.SetFloat("_Wash", P.Wash); mp.SetFloat("_WashArmed", P.WashArmed); mp.SetFloat("_EdgeK", P.EdgeK); mp.SetFloat("_OutLine", P.OutLine);
            mp.SetFloat("_K", P.K); mp.SetColor("_Shade", P.Shade); mp.SetColor("_Rim", P.Rim); mp.SetFloat("_RimPre", P.RimPre); mp.SetFloat("_RimC", P.RimC); mp.SetFloat("_Front", P.Front); mp.SetFloat("_FillC", P.FillC);
            mp.SetFloat("_GlowGain", P.GlowGain); mp.SetFloat("_GlowCap", P.GlowCap); mp.SetFloat("_Fade", P.Fade); mp.SetFloat("_Seed", P.Seed);
            mp.SetFloat("_MatDark", P.MatDark); mp.SetFloat("_MatLift", P.MatLift); mp.SetFloat("_MatGlowPre", P.MatGlowPre); mp.SetFloat("_MatGlowC", P.MatGlowC); mp.SetFloat("_MatRim", P.MatRim);
            mp.SetVector("_MatSize", P.MatSize); mp.SetVector("_MatPulse", P.MatPulse); mp.SetColor("_MatGlow", P.MatGlow);
            mp.SetVector("_MatAuth", P.MatAuth); mp.SetVector("_MatBreath", P.MatBreath); mp.SetFloat("_MatClock", P.MatClock); mp.SetFloat("_MatSteady", P.MatSteady);
        }
        public static void Patch(MaterialPropertyBlock mp, PatchP2002 P)
        {
            mp.SetFloat("_Radius", P.Radius); mp.SetFloat("_MatR", P.MatR); mp.SetFloat("_SqY", P.SqY); mp.SetFloat("_K", P.K); mp.SetFloat("_TintK", P.TintK);
            mp.SetFloat("_MatDark", P.MatDark); mp.SetFloat("_MatDarkIn", P.MatDarkIn); mp.SetFloat("_MatLift", P.MatLift); mp.SetFloat("_InS", P.InS); mp.SetFloat("_OutS", P.OutS); mp.SetFloat("_OutSteps", P.OutSteps);
            mp.SetFloat("_GlowIdle", P.GlowIdle); mp.SetFloat("_GlowEnd", P.GlowEnd); mp.SetFloat("_GlowHit", P.GlowHit); mp.SetFloat("_GlowHitS", P.GlowHitS); mp.SetFloat("_GlowGain", P.GlowGain); mp.SetFloat("_GlowCap", P.GlowCap); mp.SetFloat("_Fade", P.Fade);
            mp.SetVector("_MatSize", P.MatSize); mp.SetVector("_Breath", P.Breath); mp.SetColor("_Shade", P.Shade); mp.SetColor("_Tint", P.Tint); mp.SetColor("_MatGlow", P.MatGlow); mp.SetColor("_MatGlowHi", P.MatGlowHi);
        }
    }

    /// <summary>t2012: every uniform of Hellord/Roll/Ground, /Ghost, /Dust from the live roll piece params.</summary>
    public static class FxGpuRoll2012
    {
        public static void Ground(MaterialPropertyBlock mp, RollGroundP P)
        {
            mp.SetFloat("_Shape", P.Shape); mp.SetFloat("_Radius", P.Radius); mp.SetFloat("_MatR", P.MatR); mp.SetFloat("_Length", P.Length); mp.SetFloat("_HalfW", P.HalfW);
            mp.SetFloat("_LenExp", P.LenExp); mp.SetFloat("_EndK", P.EndK); mp.SetFloat("_CapPx", P.CapPx); mp.SetFloat("_TailK", P.TailK); mp.SetFloat("_SqY", P.SqY); mp.SetFloat("_K", P.K);
            mp.SetVector("_MatSize", P.MatSize); mp.SetColor("_Shade", P.Shade); mp.SetColor("_MatGlow", P.MatGlow); mp.SetColor("_MatGlowHi", P.MatGlowHi);
            mp.SetFloat("_MatDark", P.MatDark); mp.SetFloat("_MatLift", P.MatLift); mp.SetFloat("_InS", P.InS); mp.SetFloat("_OutS", P.OutS); mp.SetFloat("_OutSteps", P.OutSteps);
            mp.SetFloat("_GlowIdle", P.GlowIdle); mp.SetFloat("_GlowHit", P.GlowHit); mp.SetFloat("_GlowHitS", P.GlowHitS); mp.SetFloat("_GlowGain", P.GlowGain); mp.SetFloat("_GlowCap", P.GlowCap); mp.SetFloat("_Fade", P.Fade);
        }
        public static void Ghost(MaterialPropertyBlock mp, RollGhostP P)
        {
            mp.SetVector("_Frame", P.Frame); mp.SetVector("_Pivot", new Vector4(P.Pivot.x, P.Pivot.y, 0, 0)); mp.SetVector("_RotC", new Vector4(P.RotC.x, P.RotC.y, 0, 0)); mp.SetVector("_Lum", new Vector4(P.Lum.x, P.Lum.y, 0, 0));
            mp.SetFloat("_Rot", P.Rot); mp.SetFloat("_Steps", P.Steps); mp.SetFloat("_Cover", P.Cover); mp.SetFloat("_HoldS", P.HoldS); mp.SetFloat("_Seed", P.Seed); mp.SetFloat("_Fade", P.Fade);
            mp.SetVector("_TexSize", new Vector4(P.SW, P.SH, 0, 0));
            mp.SetColor("_C0", P.C0); mp.SetColor("_C1", P.C1); mp.SetColor("_C2", P.C2); mp.SetColor("_C3", P.C3);
        }
        public static void Dust(MaterialPropertyBlock mp, RollDustP P)
        {
            mp.SetFloat("_Spread", P.Spread); mp.SetFloat("_N", P.N); mp.SetFloat("_Speed", P.Speed); mp.SetFloat("_SpeedJit", P.SpeedJit); mp.SetFloat("_FlightS", P.FlightS); mp.SetFloat("_Lift", P.Lift);
            mp.SetFloat("_M", P.M); mp.SetFloat("_PuffSpread", P.PuffSpread); mp.SetFloat("_PuffDist", P.PuffDist); mp.SetFloat("_PuffRise", P.PuffRise); mp.SetFloat("_PuffLife", P.PuffLife);
            mp.SetFloat("_SqY", P.SqY); mp.SetFloat("_Ember", P.Ember); mp.SetFloat("_GlowGain", P.GlowGain); mp.SetFloat("_GlowCap", P.GlowCap); mp.SetFloat("_Seed", P.Seed); mp.SetFloat("_Fade", P.Fade);
            mp.SetColor("_C0", P.C0); mp.SetColor("_C1", P.C1); mp.SetColor("_C2", P.C2); mp.SetColor("_C3", P.C3); mp.SetColor("_MatGlow", P.MatGlow);
        }
    }
}
