using UnityEngine;
using UnityEngine.Rendering;
using System.Runtime.InteropServices;
using System.Collections.Generic;

// Dibuja hierba mediante GPU Instancing a partir de un mesh pintado con vertex colors.
// El canal verde del mesh define dónde aparece la hierba y con qué intensidad se genera.
public class DrawGrass : MonoBehaviour
{
    #region Rendering Settings

    [Header("Rendering")]
    public Mesh mesh; // El mesh de la hierba
    public Material material; // Material que usará el shader instanced
    public float density = 10f; // Hierbas por unidad de área
    public float minGreen = 0f; // Umbral mínimo para generar hierba
    private int instanceCount = 0; // Número de hierbas generadas

    #endregion

    #region Shadow Settings

    [Header("Shadows")]
    [SerializeField] private ShadowCastingMode castShadows = ShadowCastingMode.Off;
    [SerializeField] private bool receiveShadows = true;

    #endregion

    #region Grass Scale Settings

    [Header("Grass Scale")]
    public Vector2 scaleY = new Vector2(2f, 4f); // Altura mínima y máxima
    public Vector2 scaleXZ = new Vector2(0.5f, 0.5f); // Ancho/profundidad mínima y máxima

    #endregion

    #region Painted Mesh Reference

    [Header("Painted Mesh")]
    public MeshFilter paintedMeshFilter;

    #endregion

    #region Grass Position Settings

    [Header("Grass Position")]
    public float verticalOffset = 0.5f; // Offset vertical si el pivot del mesh está centrado

    #endregion

    #region Rendering Runtime Data

    private RenderParams rParams;
    private MaterialPropertyBlock mpb;

    #endregion

    #region Instance Data

    // Datos enviados a la GPU por cada instancia de hierba.
    // El shader debe leer este buffer usando el mismo layout.
    [StructLayout(LayoutKind.Sequential)]
    private struct InstanceData
    {
        public Matrix4x4 matrix;

        public static int Size()
        {
            return sizeof(float) * 16;
        }
    }

    private ComputeBuffer instancesBuffer;

    #endregion

    #region Unity Lifecycle

    void OnEnable()
    {
        SetupRenderParams();
        SetupInstances();
    }

    void OnDisable()
    {
        ReleaseInstancesBuffer();
    }

    void Update()
    {
        if (instanceCount <= 0 || mesh == null || material == null || instancesBuffer == null)
            return;

        // Dibuja todas las instancias usando los datos preparados en el ComputeBuffer.
        Graphics.RenderMeshPrimitives(rParams, mesh, 0, instanceCount);
    }

    #endregion

    #region Render Parameters

    void SetupRenderParams()
    {
        if (mpb == null)
            mpb = new MaterialPropertyBlock();

        Bounds worldBounds = new Bounds(transform.position, Vector3.one * 10f);

        if (paintedMeshFilter != null && paintedMeshFilter.sharedMesh != null)
        {
            Mesh sourceMesh = paintedMeshFilter.sharedMesh;

            // Convierte los bounds locales del mesh pintado a mundo para que Unity no haga culling incorrecto.
            worldBounds = TransformBounds(paintedMeshFilter.transform.localToWorldMatrix, sourceMesh.bounds);

            float maxHeight = Mathf.Max(scaleY.x, scaleY.y) * (1f + Mathf.Abs(verticalOffset));
            worldBounds.Expand(new Vector3(maxHeight, maxHeight, maxHeight));
        }

        rParams = new RenderParams(material)
        {
            worldBounds = worldBounds,
            shadowCastingMode = castShadows,
            receiveShadows = receiveShadows,
            matProps = mpb
        };
    }

    #endregion

    #region Instance Generation

    void SetupInstances()
    {
        ReleaseInstancesBuffer();

        if (paintedMeshFilter == null)
        {
            Debug.LogWarning("No hay MeshFilter asignado", this);
            return;
        }

        Mesh sourceMesh = paintedMeshFilter.sharedMesh;

        if (sourceMesh == null)
        {
            Debug.LogWarning("El MeshFilter no tiene mesh", this);
            return;
        }

        Vector3[] vertices = sourceMesh.vertices;
        Color[] colors = sourceMesh.colors;
        int[] triangles = sourceMesh.triangles;

        if (colors == null || colors.Length != vertices.Length)
        {
            Debug.LogWarning("Error en vertex colors", this);
            return;
        }

        List<InstanceData> instanceList = new List<InstanceData>();

        Matrix4x4 sourceLocalToWorld = paintedMeshFilter.transform.localToWorldMatrix;
        Matrix4x4 worldToGrassLocal = transform.worldToLocalMatrix;

        for (int t = 0; t < triangles.Length; t += 3)
        {
            int i0 = triangles[t];
            int i1 = triangles[t + 1];
            int i2 = triangles[t + 2];

            float g0 = colors[i0].g;
            float g1 = colors[i1].g;
            float g2 = colors[i2].g;

            // El verde medio del triángulo decide si se genera hierba y con qué intensidad.
            float avgGreen = (g0 + g1 + g2) / 3f;
            if (avgGreen < minGreen)
                continue;

            float greenFactor = (avgGreen - minGreen) / Mathf.Max(0.0001f, 1f - minGreen);

            Vector3 v0 = vertices[i0];
            Vector3 v1 = vertices[i1];
            Vector3 v2 = vertices[i2];

            Vector3 w0 = sourceLocalToWorld.MultiplyPoint3x4(v0);
            Vector3 w1 = sourceLocalToWorld.MultiplyPoint3x4(v1);
            Vector3 w2 = sourceLocalToWorld.MultiplyPoint3x4(v2);

            // El área del triángulo y la densidad determinan cuántas instancias se generan.
            float area = Vector3.Cross(w1 - w0, w2 - w0).magnitude * 0.5f;
            int spawnCount = Mathf.CeilToInt(area * density * greenFactor);

            for (int s = 0; s < spawnCount; s++)
            {
                float r1 = Random.value;
                float r2 = Random.value;

                // Ajusta las coordenadas aleatorias para conseguir una distribución uniforme dentro del triángulo.
                if (r1 + r2 > 1f)
                {
                    r1 = 1f - r1;
                    r2 = 1f - r2;
                }

                float a = 1f - r1 - r2;
                float b = r1;
                float c = r2;

                Vector3 sourceLocalPos = v0 * a + v1 * b + v2 * c;
                Vector3 worldPos = sourceLocalToWorld.MultiplyPoint3x4(sourceLocalPos);
                Vector3 grassLocalPos = worldToGrassLocal.MultiplyPoint3x4(worldPos);

                Quaternion rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);

                float height = Mathf.Lerp(scaleY.x, scaleY.y, greenFactor);
                Vector3 scale = new Vector3(
                    Random.Range(scaleXZ.x, scaleXZ.y),
                    height,
                    Random.Range(scaleXZ.x, scaleXZ.y)
                );

                grassLocalPos.y += scale.y * verticalOffset;

                instanceList.Add(new InstanceData
                {
                    matrix = Matrix4x4.TRS(grassLocalPos, rotation, scale)
                });
            }
        }

        instanceCount = instanceList.Count;

        if (instanceCount == 0)
        {
            Debug.LogWarning("No hay vértices verdes para generar hierba", this);
            mpb.Clear();
            return;
        }

        // El buffer contiene una matriz por instancia y se asigna al shader con el nombre esperado.
        instancesBuffer = new ComputeBuffer(instanceCount, InstanceData.Size());
        instancesBuffer.SetData(instanceList);

        mpb.Clear();
        mpb.SetBuffer("_PerInstanceData", instancesBuffer);

        Debug.Log("Instancias generadas: " + instanceCount, this);
    }

    #endregion

    #region Buffer Cleanup

    void ReleaseInstancesBuffer()
    {
        if (instancesBuffer != null)
        {
            instancesBuffer.Release();
            instancesBuffer = null;
        }

        instanceCount = 0;

        if (mpb != null)
            mpb.Clear();
    }

    #endregion

    #region Bounds Utilities

    static Bounds TransformBounds(Matrix4x4 matrix, Bounds localBounds)
    {
        Vector3 center = matrix.MultiplyPoint3x4(localBounds.center);
        Vector3 extents = localBounds.extents;

        Vector3 axisX = matrix.MultiplyVector(new Vector3(extents.x, 0f, 0f));
        Vector3 axisY = matrix.MultiplyVector(new Vector3(0f, extents.y, 0f));
        Vector3 axisZ = matrix.MultiplyVector(new Vector3(0f, 0f, extents.z));

        Vector3 worldExtents = new Vector3(
            Mathf.Abs(axisX.x) + Mathf.Abs(axisY.x) + Mathf.Abs(axisZ.x),
            Mathf.Abs(axisX.y) + Mathf.Abs(axisY.y) + Mathf.Abs(axisZ.y),
            Mathf.Abs(axisX.z) + Mathf.Abs(axisY.z) + Mathf.Abs(axisZ.z)
        );

        return new Bounds(center, worldExtents * 2f);
    }

    #endregion
}