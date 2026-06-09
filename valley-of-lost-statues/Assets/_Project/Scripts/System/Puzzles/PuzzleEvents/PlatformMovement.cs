using UnityEngine;

// Controla el movimiento vertical de una plataforma.
// Otros scripts, como puzzles, botones, triggers o UnityEvents, pueden llamar a SetActivated()
// para moverla hacia su altura elevada o devolverla a su altura baja.
public class PlatformMovement : MonoBehaviour
{
    #region Height Settings

    [Header("Movimiento vertical")]
    public float raisedHeight = 3f;
    public float loweredHeight = 0f;

    #endregion

    #region Movement Settings

    [Header("Velocidad")]
    public float moveDuration = 1.5f;

    [Tooltip("Curva de movimiento: X = progreso, Y = suavizado")]
    public AnimationCurve movementCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    #endregion

    #region Runtime State

    private bool isActivated = false;
    private Vector3 startPosition;

    private float currentProgress = 0f;
    private float targetProgress = 0f;

    #endregion

    #region Unity Lifecycle

    // Guarda la posición inicial de la plataforma.
    // Las alturas configuradas se aplican como offset vertical desde esta posición.
    private void Start()
    {
        startPosition = transform.position;
    }

    #endregion

    #region Activation Control

    // Activa o desactiva la plataforma.
    // Normalmente se llama desde un puzzle, botón, trigger o evento de la escena.
    public void SetActivated(bool value)
    {
        isActivated = value;
        targetProgress = isActivated ? 1f : 0f;
    }

    #endregion

    #region Movement Update

    // Actualiza progresivamente la posición vertical de la plataforma.
    // Usa targetProgress para decidir si debe subir o bajar.
    private void Update()
    {
        currentProgress = Mathf.MoveTowards(
            currentProgress,
            targetProgress,
            Time.deltaTime / moveDuration
        );

        // La curva permite suavizar o personalizar la forma del movimiento.
        float curvedProgress = movementCurve.Evaluate(currentProgress);

        float newY = Mathf.Lerp(
            startPosition.y + loweredHeight,
            startPosition.y + raisedHeight,
            curvedProgress
        );

        transform.position = new Vector3(
            transform.position.x,
            newY,
            transform.position.z
        );
    }

    #endregion
}