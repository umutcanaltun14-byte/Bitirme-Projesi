using System;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class BotVisionCone : MonoBehaviour
{
    public BotController bot;
    public int raySegments = 54;
    public float groundHoverOffset = 0.18f;

    public Color patrolColor = new Color(0.12f, 0.92f, 0.52f, 0.25f);
    public Color suspiciousColor = new Color(1.0f, 0.62f, 0.06f, 0.38f);
    public Color alertColor = new Color(1.0f, 0.15f, 0.15f, 0.44f);

    private Mesh coneMesh;
    private MeshRenderer meshRenderer;
    private LineRenderer rimLine;
    private Material coneMaterial;
    private Material rimMaterial;
    private Vector3[] vertices;
    private Vector3[] rimPoints;
    private int[] triangles;
    private Color currentColor;

    void Awake()
    {
        if (bot == null) bot = GetComponentInParent<BotController>();

        MeshFilter mf = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        coneMesh = new Mesh { name = "BotVisionConeMesh" };
        coneMesh.MarkDynamic();
        mf.sharedMesh = coneMesh;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");

        coneMaterial = new Material(shader);
        currentColor = patrolColor;
        coneMaterial.color = currentColor;

        meshRenderer.sharedMaterial = coneMaterial;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;

        // Uzak mesafede bile (26-32m) gorus sinirini parlak lazer cizgisiyle net gosteren dis cerceve
        rimLine = gameObject.GetComponent<LineRenderer>();
        if (rimLine == null) rimLine = gameObject.AddComponent<LineRenderer>();
        rimMaterial = new Material(shader);
        rimLine.sharedMaterial = rimMaterial;
        rimLine.useWorldSpace = false;
        rimLine.loop = true;
        rimLine.startWidth = 0.09f;
        rimLine.endWidth = 0.09f;
        rimLine.shadowCastingMode = ShadowCastingMode.Off;
        rimLine.receiveShadows = false;

        AllocateBuffers();
    }

    void OnDestroy()
    {
        if (coneMesh != null) Destroy(coneMesh);
        if (coneMaterial != null) Destroy(coneMaterial);
        if (rimMaterial != null) Destroy(rimMaterial);
    }

    private void AllocateBuffers()
    {
        int vertCount = raySegments + 2;
        vertices = new Vector3[vertCount];
        rimPoints = new Vector3[vertCount];
        triangles = new int[raySegments * 3];

        for (int i = 0; i < raySegments; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = i + 2;
        }
        if (rimLine != null) rimLine.positionCount = vertCount;
    }

    void LateUpdate()
    {
        if (bot == null) return;

        bool botAlive = bot.ownHealth == null || bot.ownHealth.currentHealth > 0;
        if (!botAlive || !bot.gameObject.activeInHierarchy)
        {
            if (meshRenderer.enabled) meshRenderer.enabled = false;
            if (rimLine != null && rimLine.enabled) rimLine.enabled = false;
            return;
        }
        if (!meshRenderer.enabled) meshRenderer.enabled = true;
        if (rimLine != null && !rimLine.enabled) rimLine.enabled = true;

        UpdateConeColor();
        UpdateConeMesh();
    }

    private void UpdateConeColor()
    {
        Color target = patrolColor;
        if (bot.AlertState == BotAlertState.Suspicious) target = suspiciousColor;
        else if (bot.AlertState == BotAlertState.Alert) target = alertColor;

        currentColor = Color.Lerp(currentColor, target, Time.deltaTime * 10f);
        if (coneMaterial != null) coneMaterial.color = currentColor;

        if (rimMaterial != null)
        {
            Color rimCol = new Color(
                Mathf.Min(1f, currentColor.r * 1.15f),
                Mathf.Min(1f, currentColor.g * 1.15f),
                Mathf.Min(1f, currentColor.b * 1.15f),
                Mathf.Clamp01(currentColor.a * 2.3f)
            );
            rimMaterial.color = rimCol;
        }
    }

    private void UpdateConeMesh()
    {
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        float range = Mathf.Max(2f, bot.visionRange);
        float halfAngle = Mathf.Clamp(bot.visionHalfAngle, 5f, 85f);
        float angleStep = (halfAngle * 2f) / raySegments;

        float originLocalY = -0.80f;
        vertices[0] = new Vector3(0f, originLocalY, 0.15f);
        rimPoints[0] = vertices[0];

        Vector3 rayOrigin = bot.transform.position + Vector3.up * 0.32f;

        for (int i = 0; i <= raySegments; i++)
        {
            float localAngle = -halfAngle + angleStep * i;
            Vector3 localDir = Quaternion.Euler(0f, localAngle, 0f) * Vector3.forward;
            Vector3 worldDir = bot.transform.TransformDirection(localDir);

            float hitDist = CastObstacleDistance(rayOrigin, worldDir, range);
            Vector3 sampleWorld = bot.transform.position + worldDir * hitDist;

            // Merdiven ve kat farklarinda gorus isininin zemine dogal oturmasi icin zemin yuksekligi ornekle
            float sampleLocalY = SampleFloorLocalY(sampleWorld, originLocalY);
            Vector3 localVert = localDir * hitDist;
            localVert.y = sampleLocalY;

            vertices[i + 1] = localVert;
            rimPoints[i + 1] = localVert + Vector3.up * 0.02f;
        }

        coneMesh.Clear();
        coneMesh.vertices = vertices;
        coneMesh.triangles = triangles;
        coneMesh.RecalculateBounds();

        if (rimLine != null)
        {
            rimLine.SetPositions(rimPoints);
        }
    }

    private float SampleFloorLocalY(Vector3 worldXZ, float fallbackLocalY)
    {
        Vector3 probeStart = new Vector3(worldXZ.x, bot.transform.position.y + 1.8f, worldXZ.z);
        RaycastHit[] hits = Physics.RaycastAll(probeStart, Vector3.down, 6.5f, ~0, QueryTriggerInteraction.Ignore);
        if (hits.Length == 0) return fallbackLocalY;

        float bestY = float.MinValue;
        bool found = false;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c == null) continue;
            if (c.GetComponentInParent<HealthComponent>() != null) continue;
            if (c.name.StartsWith("Siper_") || c.name.StartsWith("Cali_") || c.name.StartsWith("Duvar_") || c.name.StartsWith("Ayna_")) continue;

            if (hits[i].point.y > bestY)
            {
                bestY = hits[i].point.y;
                found = true;
            }
        }

        if (!found) return fallbackLocalY;
        float localY = (bestY + groundHoverOffset) - bot.transform.position.y;
        return Mathf.Clamp(localY, -4.5f, 1.4f);
    }

    private float CastObstacleDistance(Vector3 origin, Vector3 worldDir, float maxDist)
    {
        RaycastHit[] hits = Physics.RaycastAll(origin, worldDir, maxDist, ~0, QueryTriggerInteraction.Ignore);
        if (hits.Length == 0) return maxDist;

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null) continue;

            HealthComponent hp = col.GetComponentInParent<HealthComponent>();
            if (hp != null) continue;

            return hits[i].distance;
        }

        return maxDist;
    }
}
