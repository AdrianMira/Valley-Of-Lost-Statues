using UnityEngine;

// Controla el proyectil disparado por CombatController.
// Avanza en línea recta hasta su distancia máxima, después cae por gravedad
// y procesa impactos contra enemigos, targets y superficies.
public class Bullet : MonoBehaviour
{
    #region Movement Settings

    [Header("Movement")]
    public float speed = 20f;
    [HideInInspector] public float maxDistance = 5f;

    #endregion

    #region Fall Settings

    [Header("Fall Settings")]
    [SerializeField] private float gravity = 20f;
    [SerializeField] private float maxLifetime = 5f;
    [SerializeField] private bool rotateTowardsVelocity = true;

    #endregion

    #region Collision Settings

    [Header("Collision")]
    [SerializeField] private float collisionRadius = 0.1f;
    [SerializeField] private LayerMask collisionMask = ~0;

    #endregion

    #region Impact VFX

    [Header("Impact VFX")]
    [SerializeField] private GameObject impactVFX;

    #endregion

    #region Runtime State

    [HideInInspector] public bool isLevel3Shot = false;

    private Vector3 startPos;
    private Vector3 currentVelocity;
    private bool isFalling = false;
    private float lifeTimer = 0f;

    #endregion

    #region Unity Lifecycle

    // Guarda la posición inicial del proyectil.
    // CombatController instancia la bala ya orientada, así que la velocidad inicial sale de transform.forward.
    private void Start()
    {
        startPos = transform.position;
        currentVelocity = transform.forward * speed;
    }

    // Actualiza vida, movimiento, caída y detección de colisiones del proyectil.
    // Usa la posición anterior y actual para no saltarse impactos entre frames.
    private void Update()
    {
        float dt = Time.deltaTime;
        lifeTimer += dt;

        // El proyectil se elimina al superar su vida máxima aunque no haya impactado.
        if (lifeTimer >= maxLifetime)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 previousPosition = transform.position;

        // Durante la primera fase mantiene su velocidad inicial y avanza en línea recta.
        if (!isFalling)
        {
            // El proyectil mantiene la dirección y velocidad inicial configuradas por CombatController.
            transform.position += currentVelocity * dt;

            float traveledDistance = Vector3.Distance(startPos, transform.position);
            // Al superar maxDistance (CombatController) empieza la caída.
            if (traveledDistance >= maxDistance)
            {
                isFalling = true;
            }
        }
        else
        {
            // Tras superar la distancia máxima, la gravedad hace caer la bala.
            currentVelocity += Vector3.down * gravity * dt;
            transform.position += currentVelocity * dt;

            if (rotateTowardsVelocity && currentVelocity.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(currentVelocity.normalized);
            }
        }

        CheckCollisionBetween(previousPosition, transform.position);
    }

    #endregion

    #region Collision Detection

    // Comprueba si el proyectil ha golpeado algo entre la posición anterior y la posición nueva.
    // SphereCast evita que proyectiles rápidos atraviesen colliders sin detectar impacto.
    private void CheckCollisionBetween(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        float distance = direction.magnitude;

        if (distance <= 0.0001f)
            return;

        direction /= distance;

        // El SphereCast cubre todo el tramo recorrido durante este frame.
        if (Physics.SphereCast(from, collisionRadius, direction, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
        {
            transform.position = hit.point;
            HandleHit(hit.collider, hit.point, hit.normal);
        }
    }

    // Atiende colisiones físicas normales.
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.contacts.Length > 0)
        {
            ContactPoint contact = collision.contacts[0];
            HandleHit(collision.collider, contact.point, contact.normal);
        }
        else
        {
            HandleHit(collision.collider, transform.position, -transform.forward);
        }
    }

    #endregion

    #region Impact Processing

    // Procesa cualquier impacto del proyectil.
    // Instancia VFX, notifica a enemigos o targets y destruye la bala al terminar.
    private void HandleHit(Collider hitCollider, Vector3 hitPoint, Vector3 hitNormal)
    {
        // Instancia el efecto de impacto alineado con la normal de la superficie alcanzada.
        // El VFX se orienta con la normal del impacto para adaptarse a la superficie golpeada.
        if (impactVFX != null)
        {
            Quaternion rotation = Quaternion.LookRotation(hitNormal);
            GameObject vfx = Instantiate(impactVFX, hitPoint, rotation);
            Destroy(vfx, 3f);
        }

        // Los enemigos reciben el impacto y, si procede, el aturdimiento del disparo de nivel máximo.
        if (hitCollider.CompareTag("Enemy"))
        {
            EnemyController enemy = hitCollider.GetComponentInParent<EnemyController>();

            if (enemy != null)
            {
                // EnemyController gestiona daño, vida, roles y reacciones al impacto.
                enemy.ReceiveHit();

                // CombatController marca isLevel3Shot cuando el disparo sale con carga máxima.
                if (isLevel3Shot)
                    enemy.ReceiveChargeStun();
            }
        }

        // Los elementos interactivos de tipo Target reciben su propia notificación de acierto.
        // Target se usa para puzzles u objetivos que reaccionan a impactos de bala.
        Target target = hitCollider.GetComponentInParent<Target>();
        if (target != null)
        {
            target.Hit();
        }

        Destroy(gameObject);
    }

    #endregion
}
