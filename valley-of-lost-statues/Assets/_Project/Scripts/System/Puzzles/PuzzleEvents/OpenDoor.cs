using UnityEngine;

// Controla una puerta o elemento rotatorio que se abre y se cierra suavemente.
// Otros scripts, como puzzles o eventos de la escena, pueden llamar a SetActivated()
// para decidir si debe moverse hacia el ángulo abierto o hacia el ángulo cerrado.
public class OpenDoor : MonoBehaviour
{
    #region Rotation Axis

    // Ejes locales disponibles para rotar la puerta.
    public enum Axis { X, Y, Z }

    [Header("Eje de rotación")]
    public Axis rotationAxis = Axis.Y;

    #endregion

    #region Rotation Settings

    [Header("Rotación")]
    public float raisedAngle = -70f;
    public float loweredAngle = 0f;
    public float speed = 90f;

    #endregion

    #region Runtime State

    private bool isActivated = false;

    #endregion

    #region Activation Control

    // Activa o desactiva la puerta.
    // Normalmente se llama desde un puzzle, un botón, un trigger o un UnityEvent.
    public void SetActivated(bool value)
    {
        isActivated = value;
    }

    #endregion

    #region Unity Lifecycle

    // Mueve la puerta cada frame hacia su ángulo objetivo.
    // Si está activada, rota hacia raisedAngle; si no, vuelve hacia loweredAngle.
    void Update()
    {
        float target = isActivated ? raisedAngle : loweredAngle;

        Vector3 current = transform.localEulerAngles;

        float newAngle;

        // Se rota solo el eje configurado para no alterar los otros ejes locales.
        switch (rotationAxis)
        {
            case Axis.X:
                newAngle = Mathf.MoveTowardsAngle(current.x, target, speed * Time.deltaTime);
                transform.localEulerAngles = new Vector3(newAngle, current.y, current.z);
                break;

            case Axis.Y:
                newAngle = Mathf.MoveTowardsAngle(current.y, target, speed * Time.deltaTime);
                transform.localEulerAngles = new Vector3(current.x, newAngle, current.z);
                break;

            case Axis.Z:
                newAngle = Mathf.MoveTowardsAngle(current.z, target, speed * Time.deltaTime);
                transform.localEulerAngles = new Vector3(current.x, current.y, newAngle);
                break;
        }
    }

    #endregion
}
