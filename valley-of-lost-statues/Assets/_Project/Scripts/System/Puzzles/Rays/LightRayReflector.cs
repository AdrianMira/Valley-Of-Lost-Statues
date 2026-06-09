using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LightRayReflector : MonoBehaviour
{
    [Header("Dirección de reflexión")]
    public Vector3 eulerDirection = Vector3.zero; // Dirección hacia donde el rayo se va a reflejar

    // Solo sirve como marcador y dirección del rayo
}