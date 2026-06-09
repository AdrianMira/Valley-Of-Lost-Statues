using UnityEngine;
using System.Collections.Generic;

// Gestiona el resaltado visual de objetivos durante el apuntado.
// Crea clones con material de outline para meshes normales y skinned meshes,
// y permite alternar entre estado apagado, normal y enfocado desde CombatController.
public class AimHighlight : MonoBehaviour
{
    // Estados visuales posibles del resaltado.
    // CombatController usa Normal para objetivos detectados y Focused para el objetivo elegido.
    public enum HighlightState
    {
        Off,
        Normal,
        Focused
    }

    #region Outline Material

    [Header("Outline Material")]
    [SerializeField] private Material outlineMaterialTemplate;

    #endregion

    #region Outline Settings

    [Header("Outline Settings")]
    [SerializeField] private float activeThickness = 0.1f;

    #endregion

    #region Outline Colors

    [Header("Outline Colors")]
    [SerializeField] private Color normalOutlineColor = Color.white;
    [SerializeField] private Color focusedOutlineColor = Color.red;

    #endregion

    #region Transition Settings

    [Header("Transition")]
    [SerializeField] private float thicknessLerpSpeed = 10f;

    #endregion

    #region Shader Properties

    private static readonly int ThicknessID = Shader.PropertyToID("_Thickness");
    private static readonly int OutlineColorID = Shader.PropertyToID("_OutlineColor");

    #endregion

    #region Runtime Collections

    private readonly List<Material> outlineMaterials = new List<Material>();
    private readonly List<GameObject> outlineObjects = new List<GameObject>();

    #endregion

    #region Runtime State

    private float currentThickness = 0f;
    private float targetThickness = 0f;
    private Color currentColor;
    private Color targetColor;

    private bool disabledPermanently = false;

    #endregion

    #region Unity Lifecycle

    // Inicializa el estado visual y crea los clones de outline para todos los renderers válidos.
    // Ignora partículas, trails, líneas y clones ya creados para evitar duplicados.
    private void Awake()
    {
        currentThickness = 0f;
        targetThickness = 0f;
        currentColor = normalOutlineColor;
        targetColor = normalOutlineColor;

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);

        foreach (Renderer rend in renderers)
        {
            if (rend == null || outlineMaterialTemplate == null)
                continue;

            // Evitar duplicar outlines de outlines
            if (rend.gameObject.name.Contains("_OutlineClone"))
                continue;

            // Ignorar partículas, trails, etc.
            if (rend is ParticleSystemRenderer || rend is TrailRenderer || rend is LineRenderer)
                continue;

            // Los personajes/enemigos animados usan SkinnedMeshRenderer, así que necesitan copiar huesos.
            if (rend is SkinnedMeshRenderer smr)
            {
                CreateSkinnedOutlineClone(smr);
            }
            // Los objetos estáticos usan MeshRenderer + MeshFilter.
            else if (rend is MeshRenderer mr)
            {
                MeshFilter mf = mr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                    CreateMeshOutlineClone(mr, mf);
            }
        }
    }

    // Suaviza grosor y color hacia los valores objetivo y los aplica a todos los materiales de outline.
    private void Update()
    {
        currentThickness = Mathf.Lerp(currentThickness, targetThickness, thicknessLerpSpeed * Time.deltaTime);
        currentColor = Color.Lerp(currentColor, targetColor, thicknessLerpSpeed * Time.deltaTime);

        for (int i = 0; i < outlineMaterials.Count; i++)
        {
            Material mat = outlineMaterials[i];
            if (mat == null) continue;

            mat.SetFloat(ThicknessID, currentThickness);
            mat.SetColor(OutlineColorID, currentColor);
        }
    }

    #endregion

    #region Highlight Control

    // Cambia el estado visual del resaltado.
    // CombatController llama a este método al detectar, enfocar o limpiar objetivos durante el apuntado.
    public void SetHighlightState(HighlightState state)
    {
        if (disabledPermanently)
            return;

        // Off oculta los clones; Normal y Focused los activan.
        bool shouldBeVisible = state != HighlightState.Off;

        for (int i = 0; i < outlineObjects.Count; i++)
        {
            if (outlineObjects[i] != null)
                outlineObjects[i].SetActive(shouldBeVisible);
        }

        switch (state)
        {
            case HighlightState.Off:
                targetThickness = 0f;
                targetColor = normalOutlineColor;
                break;

            case HighlightState.Normal:
                targetThickness = activeThickness;
                targetColor = normalOutlineColor;
                break;

            case HighlightState.Focused:
                targetThickness = activeThickness;
                targetColor = focusedOutlineColor;
                break;
        }
    }

    #endregion

    #region Outline Clone Creation

    // Crea un clon de outline para objetos con SkinnedMeshRenderer.
    // Copia huesos, root bone y bounds para que el outline siga la animación del modelo original.
    private void CreateSkinnedOutlineClone(SkinnedMeshRenderer original)
    {
        GameObject clone = new GameObject(original.gameObject.name + "_OutlineClone");
        clone.transform.SetParent(original.transform, false);
        clone.transform.localPosition = Vector3.zero;
        clone.transform.localRotation = Quaternion.identity;
        clone.transform.localScale = Vector3.one;

        SkinnedMeshRenderer cloneSmr = clone.AddComponent<SkinnedMeshRenderer>();
        cloneSmr.sharedMesh = original.sharedMesh;
        cloneSmr.rootBone = original.rootBone;
        cloneSmr.bones = original.bones;
        cloneSmr.localBounds = original.localBounds;
        cloneSmr.updateWhenOffscreen = true;
        cloneSmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        cloneSmr.receiveShadows = false;
        cloneSmr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        cloneSmr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        cloneSmr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

        // Cada clon usa su propia instancia de material para poder modificar grosor y color sin afectar a otros objetos.
        // Cada clon usa su propia instancia de material para poder modificar grosor y color sin afectar a otros objetos.
        Material outlineMat = new Material(outlineMaterialTemplate);
        outlineMat.SetFloat(ThicknessID, currentThickness);
        outlineMat.SetColor(OutlineColorID, currentColor);

        cloneSmr.sharedMaterial = outlineMat;

        outlineMaterials.Add(outlineMat);
        outlineObjects.Add(clone);

        clone.SetActive(false);
    }

    // Crea un clon de outline para objetos con MeshRenderer y MeshFilter.
    // Usa la misma mesh que el objeto original, pero con material de outline independiente.
    private void CreateMeshOutlineClone(MeshRenderer originalRenderer, MeshFilter originalFilter)
    {
        GameObject clone = new GameObject(originalRenderer.gameObject.name + "_OutlineClone");
        clone.transform.SetParent(originalRenderer.transform, false);
        clone.transform.localPosition = Vector3.zero;
        clone.transform.localRotation = Quaternion.identity;
        clone.transform.localScale = Vector3.one;

        MeshFilter cloneMf = clone.AddComponent<MeshFilter>();
        cloneMf.sharedMesh = originalFilter.sharedMesh;

        MeshRenderer cloneMr = clone.AddComponent<MeshRenderer>();
        cloneMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        cloneMr.receiveShadows = false;
        cloneMr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        cloneMr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

        Material outlineMat = new Material(outlineMaterialTemplate);
        outlineMat.SetFloat(ThicknessID, currentThickness);
        outlineMat.SetColor(OutlineColorID, currentColor);

        cloneMr.sharedMaterial = outlineMat;

        outlineMaterials.Add(outlineMat);
        outlineObjects.Add(clone);

        clone.SetActive(false);
    }

    #endregion

    #region Permanent Disable

    // Desactiva el resaltado de forma permanente.
    // Se usa cuando un objeto ya no debe volver a recibir highlight aunque CombatController lo detecte.
    public void DisablePermanently()
    {
        disabledPermanently = true;

        targetThickness = 0f;
        currentThickness = 0f;

        for (int i = 0; i < outlineMaterials.Count; i++)
        {
            if (outlineMaterials[i] != null)
                outlineMaterials[i].SetFloat(ThicknessID, 0f);
        }

        for (int i = 0; i < outlineObjects.Count; i++)
        {
            if (outlineObjects[i] != null)
                outlineObjects[i].SetActive(false);
        }
    }

    #endregion

    #region Cleanup

    // Destruye materiales y clones creados en runtime para evitar fugas de memoria.
    private void OnDestroy()
    {
        for (int i = 0; i < outlineMaterials.Count; i++)
        {
            if (outlineMaterials[i] != null)
                Destroy(outlineMaterials[i]);
        }

        for (int i = 0; i < outlineObjects.Count; i++)
        {
            if (outlineObjects[i] != null)
                Destroy(outlineObjects[i]);
        }
    }

    #endregion
}