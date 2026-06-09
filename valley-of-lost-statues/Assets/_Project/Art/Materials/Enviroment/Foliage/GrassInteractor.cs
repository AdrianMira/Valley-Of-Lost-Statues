using UnityEngine;

public class GrassInteractor : MonoBehaviour
{
    [SerializeField] private Material grassMaterial;
    [SerializeField] private float interactionDistance = 2f;
    [SerializeField] private float bendStrength = 1f;

    void Update()
    {
        if (grassMaterial == null) return;

        grassMaterial.SetVector("_PlayerPosition", transform.position);
        grassMaterial.SetFloat("_InteractionDistance", interactionDistance);
        grassMaterial.SetFloat("_BendStrength", bendStrength);
    }
}
