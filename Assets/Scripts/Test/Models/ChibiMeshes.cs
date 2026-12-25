using System.Collections.Generic;
using UnityEngine;

namespace Test
{
  // ちびキャラ用のメッシュ・マテリアル供給元（すべて実行時生成、アセット不要）
  public static class ChibiMeshes
  {
    private static readonly Dictionary<PrimitiveType, Mesh> primitives = new Dictionary<PrimitiveType, Mesh>();
    private static Mesh hemisphere;
    private static Mesh bat;
    private static Material matte;
    private static Material glossy;

    public static Mesh Primitive(PrimitiveType type)
    {
      if (primitives.TryGetValue(type, out var m) && m) return m;
      // 組み込みプリミティブからメッシュだけ借りる（コライダーごと即破棄）
      var go = GameObject.CreatePrimitive(type);
      m = go.GetComponent<MeshFilter>().sharedMesh;
      Object.DestroyImmediate(go);
      primitives[type] = m;
      return m;
    }

    // 上半球（半径0.5、y>=0）。帽子・ヘルメット用
    public static Mesh Hemisphere
    {
      get
      {
        if (hemisphere) return hemisphere;
        const int lon = 24, lat = 8;
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var tris = new List<int>();
        for (var y = 0; y <= lat; y++)
        {
          // 少しだけ赤道より下まで伸ばして頭との隙間を隠す
          var phi = Mathf.Lerp(-0.08f, Mathf.PI * 0.5f, y / (float)lat);
          for (var x = 0; x <= lon; x++)
          {
            var th = x / (float)lon * Mathf.PI * 2f;
            var n = new Vector3(Mathf.Cos(th) * Mathf.Cos(phi), Mathf.Sin(phi), Mathf.Sin(th) * Mathf.Cos(phi));
            verts.Add(n * 0.5f);
            norms.Add(n);
          }
        }
        for (var y = 0; y < lat; y++)
        {
          for (var x = 0; x < lon; x++)
          {
            var a = y * (lon + 1) + x;
            var b = a + lon + 1;
            tris.Add(a); tris.Add(b); tris.Add(a + 1);
            tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
          }
        }
        hemisphere = Build("ChibiHemisphere", verts, norms, tris);
        return hemisphere;
      }
    }

    // バット（ノブ=原点、+Z方向に長さ1、半径は絶対値）。Rigで長さ方向だけスケールする
    public static Mesh Bat
    {
      get
      {
        if (bat) return bat;
        float[] s = { 0f, 0.03f, 0.06f, 0.32f, 0.8f, 0.97f, 1f };
        float[] r = { 0.05f, 0.05f, 0.035f, 0.036f, 0.12f, 0.12f, 0.07f };
        const int seg = 16;
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var tris = new List<int>();
        for (var i = 0; i < s.Length; i++)
        {
          for (var k = 0; k <= seg; k++)
          {
            var th = k / (float)seg * Mathf.PI * 2f;
            var dir = new Vector3(Mathf.Cos(th), Mathf.Sin(th), 0f);
            verts.Add(dir * r[i] + Vector3.forward * s[i]);
            norms.Add(dir);
          }
        }
        for (var i = 0; i < s.Length - 1; i++)
        {
          for (var k = 0; k < seg; k++)
          {
            var a = i * (seg + 1) + k;
            var b = a + seg + 1;
            tris.Add(a); tris.Add(a + 1); tris.Add(b);
            tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
          }
        }
        // 両端キャップ
        AddCap(verts, norms, tris, 0, seg, Vector3.back, 0f, true);
        AddCap(verts, norms, tris, (s.Length - 1) * (seg + 1), seg, Vector3.forward, 1f, false);
        bat = Build("ChibiBat", verts, norms, tris);
        return bat;
      }
    }

    private static void AddCap(List<Vector3> verts, List<Vector3> norms, List<int> tris, int ringStart, int seg, Vector3 normal, float z, bool flip)
    {
      var center = verts.Count;
      verts.Add(new Vector3(0f, 0f, z));
      norms.Add(normal);
      var first = verts.Count;
      for (var k = 0; k <= seg; k++)
      {
        verts.Add(verts[ringStart + k]);
        norms.Add(normal);
      }
      for (var k = 0; k < seg; k++)
      {
        if (flip) { tris.Add(center); tris.Add(first + k + 1); tris.Add(first + k); }
        else { tris.Add(center); tris.Add(first + k); tris.Add(first + k + 1); }
      }
    }

    private static Mesh Build(string name, List<Vector3> v, List<Vector3> n, List<int> t)
    {
      var mesh = new Mesh { name = name };
      mesh.SetVertices(v);
      mesh.SetNormals(n);
      mesh.SetTriangles(t, 0);
      mesh.RecalculateBounds();
      return mesh;
    }

    public static Material Matte
    {
      get { return matte ? matte : matte = CreateMaterial("ChibiMatte", 0.15f); }
    }

    public static Material Glossy
    {
      get { return glossy ? glossy : glossy = CreateMaterial("ChibiGlossy", 0.75f); }
    }

    private static Material CreateMaterial(string name, float smoothness)
    {
      // Built-in RP の Standard を優先。無ければ URP / Legacy にフォールバック
      var shader = Shader.Find("Standard");
      if (!shader) shader = Shader.Find("Universal Render Pipeline/Lit");
      if (!shader) shader = Shader.Find("Legacy Shaders/Diffuse");
      var mat = new Material(shader) { name = name };
      if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
      if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
      return mat;
    }

    private static MaterialPropertyBlock block;

    // 共有マテリアルのまま色だけ変える（マテリアルを複製しない）
    public static void SetColor(Renderer renderer, Color color)
    {
      if (block == null) block = new MaterialPropertyBlock();
      renderer.GetPropertyBlock(block);
      block.SetColor("_Color", color);
      block.SetColor("_BaseColor", color);
      renderer.SetPropertyBlock(block);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
      primitives.Clear();
      hemisphere = null;
      bat = null;
      matte = null;
      glossy = null;
      block = null;
    }
  }
}
