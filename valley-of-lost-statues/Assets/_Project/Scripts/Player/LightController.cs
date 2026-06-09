using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class LightController : MonoBehaviour
{
    public Material characterMaterial;   // Material
    public float influenceRadius = 5f;   // Radio de detección de luces
    public float margin = 0.1f;
    public int maxLights = 3;            // Máximo de luces
    public float smoothSpeed = 10f;

    private Dictionary<Light, int> lightToIndex = new Dictionary<Light, int>();

    private Vector3[] prevDirs;
    private Color[] prevColors;

    void Start()
    {
        prevDirs = new Vector3[maxLights];
        prevColors = new Color[maxLights];
        for (int i = 0; i < maxLights; i++)
        {
            prevDirs[i] = Vector3.zero;
            prevColors[i] = Color.black;
        }
    }

    void Update()
    {
        UpdateLights();
    }

    void UpdateLights()
    {
        // Obtener todas las luces de la escena
        // Light[] allLights = GameObject.FindObjectsOfType<Light>();
        Light[] allLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);

        // Luces dentro del radio + margen para evitar parpadeos
        var lightsInRange = allLights
            .Where(l => l.type != LightType.Directional)
            .Where(l => Vector3.Distance(l.transform.position, transform.position) <= influenceRadius + margin)
            .ToList();

        // Limpiar luces fuera de rango
        var keys = lightToIndex.Keys.ToList();
        foreach (var light in keys)
        {
            if (!lightsInRange.Contains(light))
            {
                lightToIndex.Remove(light);
            }
        }

        // Asignar id a nuevas luces
        foreach (var light in lightsInRange)
        {
            if (!lightToIndex.ContainsKey(light))
            {
                int freeIndex = -1;
                for (int i = 0; i < maxLights; i++)
                {
                    if (!lightToIndex.ContainsValue(i))
                    {
                        freeIndex = i;
                        break;
                    }
                }
                if (freeIndex != -1)
                    lightToIndex.Add(light, freeIndex);
            }
        }

        // Actualizar todos los índices para el shader
        for (int i = 0; i < maxLights; i++)
        {
            Light lightAtIndex = null;
            foreach (var kvp in lightToIndex)
            {
                if (kvp.Value == i)
                {
                    lightAtIndex = kvp.Key;
                    break;
                }
            }

            if (lightAtIndex != null)
            {
                // Se activa la luz
                Vector3 targetDir = (lightAtIndex.transform.position - transform.position).normalized;
                Color targetCol = lightAtIndex.color * lightAtIndex.intensity;

                prevDirs[i] = Vector3.Lerp(prevDirs[i], targetDir, Time.deltaTime * smoothSpeed);
                prevColors[i] = Color.Lerp(prevColors[i], targetCol, Time.deltaTime * smoothSpeed);
            }
            else
            {
                //Se elimina la luz
                prevDirs[i] = Vector3.Lerp(prevDirs[i], Vector3.zero, Time.deltaTime * smoothSpeed);
                prevColors[i] = Color.Lerp(prevColors[i], Color.black, Time.deltaTime * smoothSpeed);
            }

            // Pasar al shader
            characterMaterial.SetVector("_ExtraLightDir" + i, prevDirs[i]);
            characterMaterial.SetColor("_ExtraLightColor" + i, prevColors[i]);
        }
    }

    void OnDrawGizmos()
    {
        // Rango de activación de luces
        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, influenceRadius);
    }
}
