using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// Reacciona al avance de la purificación según la distancia al Interactor.
// Puede hacer aparecer, desaparecer, destruir o cambiar el color de este objeto.
public class PurifyByRadius : MonoBehaviour
{
    #region References

    public Interactor interactor;
    public CrystalPurification crystal;

    #endregion

    #region Reaction Type

    public enum ReactionType
    {
        Appear,
        Disappear,
        Destroy,
        ChangeColor
    }

    public ReactionType reaction;

    #endregion

    #region Color Change Settings

    [Header("Color Change")]
    public string mainColorProperty = "_mainColor";
    public string shoreColorProperty = "_shoreColor";

    public Color targetMainColor = new Color32(42, 191, 255, 255);
    public Color targetShoreColor = new Color32(0, 0, 147, 255);

    public float colorLerpDuration = 1.5f;

    #endregion

    #region Runtime State

    private bool triggered = false;
    private bool destroyedAtEnd = false;
    private bool colorTriggered = false;

    private Renderer[] objectRenderers;
    private Collider[] objectColliders;

    private readonly List<Material> runtimeMaterials = new List<Material>();
    private readonly List<Color> originalMainColors = new List<Color>();
    private readonly List<Color> originalShoreColors = new List<Color>();

    private float distanceToInteractor;

    #endregion

    #region Unity Lifecycle

    void Start()
    {
        objectRenderers = GetComponentsInChildren<Renderer>(true);
        objectColliders = GetComponentsInChildren<Collider>(true);

        if (reaction == ReactionType.Appear)
        {
            // Los objetos que deben aparecer empiezan con sus colliders desactivados.
            foreach (var c in objectColliders)
                c.enabled = false;
        }

        if (reaction == ReactionType.ChangeColor)
        {
            // Prepara instancias de materiales para poder interpolar colores sin tocar materiales base.
            SetupRuntimeMaterials();
        }

        if (interactor != null)
        {
            // Esta distancia marca cuándo la onda de purificación alcanza al objeto.
            distanceToInteractor = Vector3.Distance(transform.position, interactor.transform.position);
        }
    }

    void Update()
    {
        if (crystal == null || interactor == null) return;
        if (!crystal.isPurified) return;

        if (reaction != ReactionType.ChangeColor && !triggered)
        {
            triggered = true;
            ReactOnPurificationStart();
        }

        if (reaction == ReactionType.Destroy && triggered && !destroyedAtEnd)
        {
            // El objeto se destruye solo cuando la expansión visual del Interactor llega al radio máximo.
            if (interactor.CurrentRadius >= interactor.maxRadius)
            {
                destroyedAtEnd = true;
                Destroy(gameObject);
            }
        }

        if (reaction == ReactionType.ChangeColor && !colorTriggered)
        {
            // El cambio de color empieza cuando el radio de purificación alcanza la distancia de este objeto.
            if (interactor.CurrentRadius >= distanceToInteractor)
            {
                colorTriggered = true;
                StartCoroutine(LerpColors());
            }
        }
    }

    #endregion

    #region Purification Reactions

    void ReactOnPurificationStart()
    {
        switch (reaction)
        {
            case ReactionType.Appear:
                foreach (var c in objectColliders)
                    c.enabled = true;
                break;

            case ReactionType.Disappear:
                foreach (var c in objectColliders)
                    c.enabled = false;
                break;

            case ReactionType.Destroy:
                foreach (var c in objectColliders)
                    c.enabled = false;
                break;
        }
    }

    #endregion

    #region Material Setup

    void SetupRuntimeMaterials()
    {
        runtimeMaterials.Clear();
        originalMainColors.Clear();
        originalShoreColors.Clear();

        foreach (var rend in objectRenderers)
        {
            if (rend == null) continue;

            foreach (var mat in rend.materials)
            {
                if (mat == null) continue;

                bool hasMain = mat.HasProperty(mainColorProperty);
                bool hasShore = mat.HasProperty(shoreColorProperty);

                if (!hasMain && !hasShore) continue;

                // Se guarda el material y sus colores originales para interpolar desde su estado actual.
                runtimeMaterials.Add(mat);
                if (hasMain)
                {
                    originalMainColors.Add(mat.GetColor(mainColorProperty));
                }
                else
                {
                    originalMainColors.Add(Color.black);
                }

                if (hasShore)
                {
                    originalShoreColors.Add(mat.GetColor(shoreColorProperty));
                }
                else
                {
                    originalShoreColors.Add(Color.black);
                }
            }
        }
    }

    #endregion

    #region Color Transition

    IEnumerator LerpColors()
    {
        if (runtimeMaterials.Count == 0)
            yield break;

        float t = 0f;

        while (t < colorLerpDuration)
        {
            float k = Mathf.Clamp(t / colorLerpDuration, 0f, 1f);

            for (int i = 0; i < runtimeMaterials.Count; i++)
            {
                Material mat = runtimeMaterials[i];
                if (mat == null) continue;

                if (mat.HasProperty(mainColorProperty))
                {
                    mat.SetColor(
                        mainColorProperty,
                        Color.Lerp(originalMainColors[i], targetMainColor, k)
                    );
                }

                if (mat.HasProperty(shoreColorProperty))
                {
                    mat.SetColor(
                        shoreColorProperty,
                        Color.Lerp(originalShoreColors[i], targetShoreColor, k)
                    );
                }
            }

            t += Time.deltaTime;
            yield return null;
        }

        for (int i = 0; i < runtimeMaterials.Count; i++)
        {
            Material mat = runtimeMaterials[i];
            if (mat == null) continue;

            // Al terminar la interpolación se fuerzan los colores finales exactos.
            if (mat.HasProperty(mainColorProperty))
                mat.SetColor(mainColorProperty, targetMainColor);

            if (mat.HasProperty(shoreColorProperty))
                mat.SetColor(shoreColorProperty, targetShoreColor);
        }
    }

    #endregion
}