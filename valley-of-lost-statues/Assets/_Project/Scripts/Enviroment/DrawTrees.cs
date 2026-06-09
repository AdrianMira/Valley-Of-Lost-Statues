using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Runtime.InteropServices;

// Dibuja árboles usando GPU Instancing sobre una malla de área.
// Genera posiciones aleatorias por triángulo, respeta una distancia mínima entre árboles
// y renderiza tronco y hojas usando los submeshes del mismo mesh.
public class DrawTrees : MonoBehaviour
{
    #region Tree Mesh

    [Header("Tree Mesh")]
    public Mesh treeMesh;

    #endregion

    #region Materials

    [Header("Materials")]
    public Material leavesMaterial;   // Submesh 0
    public Material trunkMaterial;    // Submesh 1

    #endregion

    #region Distribution Settings

    [Header("Distribution")]
    public MeshFilter areaMeshFilter; // Malla pintada / área donde spawnear
    public float density = 1f;        // Árboles por unidad de área

    #endregion

    #region Random Scale Settings

    [Header("Random Scale")]
    public Vector2 scaleRange = new Vector2(0.8f, 1.2f);

    #endregion

    #region Shadow Settings

    [Header("Shadows")]
    [SerializeField] private ShadowCastingMode castShadows = ShadowCastingMode.On;
    [SerializeField] private bool receiveShadows = true;

    #endregion

    #region Spacing Settings

    [Header("Spacing")]
    public float minDistance = 2f;    // Distancia mínima entre árboles

    #endregion

    #region Buffer and Render State

    private ComputeBuffer instancesBuffer;
    private int instanceCount = 0;

    private RenderParams rParamsTrunk;
    private RenderParams rParamsLeaves;
    private MaterialPropertyBlock mpb;

    #endregion

    #region Instance Data

    // Datos enviados a la GPU para cada árbol.
    // El shader instanced debe leer este buffer con el mismo nombre y estructura.
    [StructLayout(LayoutKind.Sequential)]
    private struct InstanceData
    {
        public Matrix4x4 matrix;

        public static int Size()
        {
            return sizeof(float) * 16;
        }
    }

    #endregion

    #region Unity Lifecycle

    private void OnEnable()
    {
        SetupInstances();
        SetupRenderParams();
    }

    private void OnDisable()
    {
        ReleaseInstancesBuffer();
    }

    private void Update()
    {
        if (instanceCount <= 0 || treeMesh == null || trunkMaterial == null || leavesMaterial == null || instancesBuffer == null)
            return;

        // Submesh 0
        Graphics.RenderMeshPrimitives(rParamsTrunk, treeMesh, 0, instanceCount);

        // Submesh 1
        Graphics.RenderMeshPrimitives(rParamsLeaves, treeMesh, 1, instanceCount);
    }

    #endregion

    #region Render Parameters

    private void SetupRenderParams()
    {
        if (mpb == null)
            mpb = new MaterialPropertyBlock();

        Bounds worldBounds = new Bounds(transform.position, Vector3.one * 10f);

        if (areaMeshFilter != null && areaMeshFilter.sharedMesh != null)
        {
            Mesh sourceMesh = areaMeshFilter.sharedMesh;

            // Bounds del área donde se colocan los árboles, convertidos a mundo para evitar culling incorrecto.
            worldBounds = TransformBounds(areaMeshFilter.transform.localToWorldMatrix, sourceMesh.bounds);

            float maxScale = Mathf.Max(scaleRange.x, scaleRange.y);

            // Se expande el área de render usando el tamaño máximo posible del árbol.
            Bounds treeBounds = treeMesh != null
                ? TransformBounds(Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * maxScale), treeMesh.bounds)
                : new Bounds(Vector3.zero, Vector3.one * maxScale);

            worldBounds.Expand(treeBounds.size);
        }

        rParamsTrunk = new RenderParams(trunkMaterial)
        {
            worldBounds = worldBounds,
            shadowCastingMode = castShadows,
            receiveShadows = receiveShadows,
            matProps = mpb
        };

        rParamsLeaves = new RenderParams(leavesMaterial)
        {
            worldBounds = worldBounds,
            shadowCastingMode = castShadows,
            receiveShadows = receiveShadows,
            matProps = mpb
        };
    }

    #endregion

    #region Instance Generation

    private void SetupInstances()
    {
        ReleaseInstancesBuffer();

        if (areaMeshFilter == null)
        {
            Debug.LogWarning("No hay MeshFilter asignado para árboles.", this);
            return;
        }

        Mesh sourceMesh = areaMeshFilter.sharedMesh;

        if (sourceMesh == null)
        {
            Debug.LogWarning("El MeshFilter del área no tiene mesh.", this);
            return;
        }

        Vector3[] vertices = sourceMesh.vertices;
        int[] triangles = sourceMesh.triangles;

        if (vertices == null || vertices.Length == 0 || triangles == null || triangles.Length < 3)
        {
            Debug.LogWarning("La malla del área no es válida.", this);
            return;
        }

        List<InstanceData> instanceList = new List<InstanceData>();

        Matrix4x4 sourceLocalToWorld = areaMeshFilter.transform.localToWorldMatrix;
        Matrix4x4 worldToTreesLocal = transform.worldToLocalMatrix;

        float[] triAreas = new float[triangles.Length / 3];
        float totalArea = 0f;

        for (int t = 0; t < triangles.Length; t += 3)
        {
            int i0 = triangles[t];
            int i1 = triangles[t + 1];
            int i2 = triangles[t + 2];

            Vector3 w0 = sourceLocalToWorld.MultiplyPoint3x4(vertices[i0]);
            Vector3 w1 = sourceLocalToWorld.MultiplyPoint3x4(vertices[i1]);
            Vector3 w2 = sourceLocalToWorld.MultiplyPoint3x4(vertices[i2]);

            // Se calcula el área de cada triángulo para repartir árboles proporcionalmente.
            float area = Vector3.Cross(w1 - w0, w2 - w0).magnitude * 0.5f;
            triAreas[t / 3] = area;
            totalArea += area;
        }

        if (totalArea <= 0.0001f)
        {
            Debug.LogWarning("El área total de la malla es 0.", this);
            return;
        }

        int totalTrees = Mathf.CeilToInt(totalArea * density);

        float cellSize = Mathf.Max(0.01f, minDistance);
        Dictionary<Vector2Int, List<Vector3>> grid = new Dictionary<Vector2Int, List<Vector3>>();

        for (int t = 0; t < triangles.Length; t += 3)
        {
            int triIndex = t / 3;

            int i0 = triangles[t];
            int i1 = triangles[t + 1];
            int i2 = triangles[t + 2];

            Vector3 v0 = vertices[i0];
            Vector3 v1 = vertices[i1];
            Vector3 v2 = vertices[i2];

            int spawnCount = Mathf.RoundToInt((triAreas[triIndex] / totalArea) * totalTrees);

            int placed = 0;
            int attempts = 0;
            int maxAttempts = Mathf.Max(1, spawnCount * 8);

            while (placed < spawnCount && attempts < maxAttempts)
            {
                attempts++;

                float r1 = Random.value;
                float r2 = Random.value;

                // Ajuste estándar para repartir puntos aleatorios de forma uniforme dentro del triángulo.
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

                Vector2Int cell = new Vector2Int(
                    Mathf.FloorToInt(worldPos.x / cellSize),
                    Mathf.FloorToInt(worldPos.z / cellSize)
                );

                bool tooClose = false;

                // Grid espacial para comprobar distancia mínima sin comparar contra todos los árboles existentes.
                for (int x = -1; x <= 1 && !tooClose; x++)
                {
                    for (int y = -1; y <= 1 && !tooClose; y++)
                    {
                        Vector2Int neighbor = cell + new Vector2Int(x, y);

                        if (!grid.TryGetValue(neighbor, out List<Vector3> positions))
                            continue;

                        for (int p = 0; p < positions.Count; p++)
                        {
                            Vector3 existingPos = positions[p];
                            Vector2 delta = new Vector2(existingPos.x - worldPos.x, existingPos.z - worldPos.z);

                            if (delta.sqrMagnitude < minDistance * minDistance)
                            {
                                tooClose = true;
                                break;
                            }
                        }
                    }
                }

                if (tooClose)
                    continue;

                if (!grid.TryGetValue(cell, out List<Vector3> cellPositions))
                {
                    cellPositions = new List<Vector3>();
                    grid.Add(cell, cellPositions);
                }

                cellPositions.Add(worldPos);

                Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                float uniformScale = Random.Range(scaleRange.x, scaleRange.y);
                Vector3 scale = Vector3.one * uniformScale;

                Vector3 treesLocalPos = worldToTreesLocal.MultiplyPoint3x4(worldPos);

                instanceList.Add(new InstanceData
                {
                    matrix = Matrix4x4.TRS(treesLocalPos, rotation, scale)
                });

                placed++;
            }
        }

        instanceCount = instanceList.Count;

        if (instanceCount == 0)
        {
            Debug.LogWarning("No se generaron árboles.", this);

            if (mpb != null)
                mpb.Clear();

            return;
        }

        // El buffer contiene la matriz de transformación de cada árbol y se comparte con los dos materiales.
        instancesBuffer = new ComputeBuffer(instanceCount, InstanceData.Size());
        instancesBuffer.SetData(instanceList);

        if (mpb == null)
            mpb = new MaterialPropertyBlock();

        mpb.Clear();
        mpb.SetBuffer("_PerInstanceData", instancesBuffer);

        Debug.Log("Árboles generados: " + instanceCount, this);
    }

    #endregion

    #region Buffer Cleanup

    private void ReleaseInstancesBuffer()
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

    private static Bounds TransformBounds(Matrix4x4 matrix, Bounds localBounds)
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

    #region Editor Gizmos

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        Bounds bounds = new Bounds(transform.position, Vector3.one * 10f);

        if (areaMeshFilter != null && areaMeshFilter.sharedMesh != null)
        {
            bounds = TransformBounds(areaMeshFilter.transform.localToWorldMatrix, areaMeshFilter.sharedMesh.bounds);

            float maxScale = Mathf.Max(scaleRange.x, scaleRange.y);

            Bounds treeBounds = treeMesh != null
                ? TransformBounds(Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * maxScale), treeMesh.bounds)
                : new Bounds(Vector3.zero, Vector3.one * maxScale);

            bounds.Expand(treeBounds.size);
        }

        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.DrawWireCube(bounds.center, bounds.size);
    }

    #endregion
}