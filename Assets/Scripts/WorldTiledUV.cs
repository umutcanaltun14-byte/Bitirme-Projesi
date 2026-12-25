using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kutu (Cube) tabanli zemin, duvar ve basamaklarda oyun basladiginda gercek dunya
/// metre olceginde gerilmesiz (stretching olmayan) kesintisiz PBR doku UV haritalamasi uygular.
/// Ayni boyuttaki tum bloklar tek bir paylasimli Mesh'i (VRAM) kullanir -> minimum bellek & maksimum FPS!
/// </summary>
[RequireComponent(typeof(MeshFilter))]
public class WorldTiledUV : MonoBehaviour
{
    public float metersPerTile = 3.2f;

    private static Mesh cachedBuiltinCube;
    private static readonly Dictionary<long, Mesh> sharedUvMeshes = new Dictionary<long, Mesh>(128);

    void Awake()
    {
        if (Application.isPlaying)
        {
            RebuildUVs();
        }
    }

    private static Mesh GetFallbackCubeMesh()
    {
        if (cachedBuiltinCube == null)
        {
            GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            MeshFilter tmf = tmp.GetComponent<MeshFilter>();
            if (tmf != null) cachedBuiltinCube = tmf.sharedMesh;
            Destroy(tmp);
        }
        return cachedBuiltinCube;
    }

    private static long ComputeMeshKey(Vector3 scale, float tile)
    {
        int qx = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(scale.x) * 20f), 1, 8191);
        int qy = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(scale.y) * 20f), 1, 8191);
        int qz = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(scale.z) * 20f), 1, 8191);
        int qt = Mathf.Clamp(Mathf.RoundToInt(tile * 10f), 1, 255);
        return ((long)qx << 36) | ((long)qy << 22) | ((long)qz << 8) | (long)qt;
    }

    public void RebuildUVs()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf == null) return;

        Vector3 s = transform.lossyScale;
        float tile = Mathf.Max(0.4f, metersPerTile);
        long key = ComputeMeshKey(s, tile);

        if (sharedUvMeshes.TryGetValue(key, out Mesh existing) && existing != null)
        {
            mf.sharedMesh = existing;
            return;
        }

        Mesh source = mf.sharedMesh;
        if (source == null || !source.isReadable)
        {
            source = GetFallbackCubeMesh();
        }
        if (source == null) return;

        Mesh mesh = Instantiate(source);
        mesh.name = "Box_WorldUV_Shared";

        Vector3[] verts = mesh.vertices;
        Vector3[] norms = mesh.normals;
        Vector2[] uvs = new Vector2[verts.Length];

        float sx = Mathf.Abs(s.x) / tile;
        float sy = Mathf.Abs(s.y) / tile;
        float sz = Mathf.Abs(s.z) / tile;

        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 v = verts[i];
            Vector3 n = i < norms.Length ? norms[i] : Vector3.up;
            float ax = Mathf.Abs(n.x);
            float ay = Mathf.Abs(n.y);
            float az = Mathf.Abs(n.z);

            if (ay >= ax && ay >= az)
            {
                uvs[i] = new Vector2((v.x + 0.5f) * sx, (v.z + 0.5f) * sz);
            }
            else if (az >= ax)
            {
                uvs[i] = new Vector2((v.x + 0.5f) * sx, (v.y + 0.5f) * sy);
            }
            else
            {
                uvs[i] = new Vector2((v.z + 0.5f) * sz, (v.y + 0.5f) * sy);
            }
        }

        mesh.uv = uvs;
        mesh.UploadMeshData(true); // GPU'ya gonderip CPU kopyasini serbest birak (RAM tasarrufu!)
        sharedUvMeshes[key] = mesh;
        mf.sharedMesh = mesh;
    }
}
