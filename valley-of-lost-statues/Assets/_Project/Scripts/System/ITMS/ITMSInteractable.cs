using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// Objeto manipulable dentro del modo ITMS.
// ITMSController lo selecciona, arrastra, rota, resetea y confirma.
// Este script gestiona movimiento, snap, validación de solapamientos,
// feedback visual, outlines, materiales runtime y estado físico.
[RequireComponent(typeof(Collider))]
public class ITMSInteractable : MonoBehaviour
{
    #region Configuration and References

    [Header("Capabilities")]
    public bool canMove = true;
    public bool canRotate = true;
    public bool canSnap = true;

    [Header("Physics")]
    public bool stayKinematicAfterITMS = false;

    [Header("Wall Placement")]
    public bool placeOnWall = false;           // Si este objeto debe previsualizarse en pared
    public LayerMask wallMask;                 // Layer(s) de pared válidas
    public float wallOffset = 0.02f;           // Separación pequeña para que no se meta en la pared

    [Header("Visuals")]
    public Material defaultMaterial;
    public Material highlightMaterial;
    public MeshRenderer[] targetRenderers;

    [Header("ITMS Outline")]
    public Material itmsOutlineMaterial;
    private Material itmsOutlineInstance;
    private bool itmsOutlineActive = false;

    [Header("Snap / Config")]
    public float snapDistance = 0.5f;
    public float rotationSnapThreshold = 10f;
    public string allowedType = "Default";



    #endregion

    #region Runtime State

    [HideInInspector] public Vector3 initialPosition;
    [HideInInspector] public Quaternion initialRotation;
    [HideInInspector] public Rigidbody rb;

    private bool isInsideAnother = false;
    public bool IsInsideAnother => isInsideAnother;

    private bool isSelected = false;
    [HideInInspector] public bool IsSelected => isSelected;

    private Vector3 pendingTargetPosition;
    private bool hasPendingPosition = false;
    private float groundOffset = 0f;
    private Collider selfCollider;

    private bool isSnapped = false;
    public bool IsSnapped => isSnapped;

    private ITMSSnapPoint currentSnap = null;
    private Material instancedMaterial;
    private static ITMSSnapPoint[] cachedSnapPoints;

    private Vector3 storedCenter;
    private Vector3 storedSize;

    private Camera cachedCamera;
    private RigidbodyConstraints originalConstraints;

    // Shader properties
    private string lightColorProperty;
    private string outlineColorProperty;
    private Color originalLightColor = Color.white;
    private Color originalOutlineColor = Color.white;
    private float snappedRotationY = 0f;

    #endregion

    #region Initialization

    // Inicializa renderers, collider, puntos de snap, Rigidbody y propiedades de shader.
    // Deja preparado el objeto para que ITMSController pueda manipularlo correctamente.
    private void Start()
    {
        // El orden importa: primero materiales/renderers y después datos físicos y de shader.
        InitializeRenderer();
        InitializeColliderData();
        // ITMSSnapPoint se cachea para evitar búsquedas constantes durante el arrastre.
        RefreshSnapPointsCache();
        InitializeRigidbody();
        InitializeShaderProperties();
    }

    // Localiza los renderers del objeto y crea instancias propias del material base.
    // Esto evita que los cambios visuales afecten a otros objetos que usen el mismo material.
    private void InitializeRenderer()
    {
        if (targetRenderers == null || targetRenderers.Length == 0)
            targetRenderers = GetComponentsInChildren<MeshRenderer>(true);

        if (defaultMaterial != null && targetRenderers != null)
        {
            foreach (var rend in targetRenderers)
            {
                if (rend == null) continue;

                Material matInstance = new Material(defaultMaterial);
                rend.material = matInstance;

                // guardamos una referencia al primero para el resto de lógica antigua
                if (instancedMaterial == null)
                    instancedMaterial = matInstance;
            }
        }
    }

    // Guarda cámara, collider, posición/rotación inicial y datos del volumen del objeto.
    // Estos datos se usan después para mover, resetear y comprobar solapamientos.
    private void InitializeColliderData()
    {
        cachedCamera = Camera.main;
        selfCollider = GetComponent<Collider>();

        initialPosition = transform.position;
        initialRotation = transform.rotation;

        if (selfCollider != null)
            groundOffset = selfCollider.bounds.extents.y;

        if (selfCollider is BoxCollider box)
        {
            storedCenter = box.center;
            storedSize = box.size;
        }
        else
        {
            storedCenter = Vector3.zero;
            storedSize = Vector3.one;
        }
    }

    // Obtiene o crea el Rigidbody y configura su física inicial.
    // ITMSController cambiará su estado kinematic al entrar o salir del modo ITMS.
    private void InitializeRigidbody()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody>();

        rb.mass = 10f;
        rb.linearDamping = .5f;
        rb.angularDamping = .1f;
        // Algunos objetos deben quedarse quietos fuera de ITMS, otros recuperan gravedad normal.
        rb.useGravity = !stayKinematicAfterITMS;
        rb.isKinematic = stayKinematicAfterITMS;

        originalConstraints = rb.constraints;
    }

    // Resuelve los nombres reales de propiedades de color en los materiales.
    // Guarda colores originales para restaurarlos al validar o deseleccionar.
    private void InitializeShaderProperties()
    {
        if (instancedMaterial != null)
        {
            lightColorProperty = ResolveColorProperty(instancedMaterial, "LightColor");
            if (!string.IsNullOrEmpty(lightColorProperty))
                originalLightColor = instancedMaterial.GetColor(lightColorProperty);
        }

        if (itmsOutlineMaterial != null)
        {
            outlineColorProperty = ResolveColorProperty(itmsOutlineMaterial, "OutlineColor");
            if (!string.IsNullOrEmpty(outlineColorProperty))
                originalOutlineColor = itmsOutlineMaterial.GetColor(outlineColorProperty);
        }
    }

    #endregion

    #region Main Update Flow

    // Actualiza movimiento pendiente, outline, colliders de snap, encaje y colores de validación.
    // Solo algunas acciones se procesan si el objeto está seleccionado por ITMSController.
    private void Update()
    {
        // ITMSController solo calcula la intención de movimiento; este script aplica la posición final.
        HandlePendingPosition();
        HandleITMSOutline();
        UpdateSnapColliders();

        if (ShouldProcessSnap())
            ProcessSnap();

        HandleRotationSnapRelease();
        UpdateOutlineColor();
    }

    // Indica si este objeto debe buscar puntos de snap en el frame actual.
    private bool ShouldProcessSnap()
    {
        return isSelected && canSnap;
    }

    // Gestiona el proceso completo de snap mientras el objeto está seleccionado.
    // Puede conservar el snap actual, liberarlo o buscar uno nuevo compatible.
    private void ProcessSnap()
    {
        if (!TryGetMouseWorldPoint(out Vector3 mouseWorldPoint))
            return;

        if (isSnapped && currentSnap != null)
        {
            float dist = Vector3.Distance(mouseWorldPoint, currentSnap.transform.position);

            if (dist > currentSnap.snapRadius)
                ReleaseSnap();
            else
                return;
        }

        ITMSSnapPoint bestSnap = DetectBestSnapCandidateFromPoint(mouseWorldPoint);
        ITMSSnapPoint mouseSnap = DetectSnapByMouse();

        if (mouseSnap != null)
            bestSnap = mouseSnap;

        if (bestSnap != null)
            ApplySnap(bestSnap);
    }

    // Busca el ITMSSnapPoint compatible más cercano a una posición del mundo.
    // También valida la rotación requerida por el punto de snap.
    private ITMSSnapPoint DetectBestSnapCandidateFromPoint(Vector3 cursorWorldPos)
    {
        ITMSSnapPoint bestSnap = null;
        float closestDist = Mathf.Infinity;
        float bestMatchedRotation = 0f;

        foreach (var sp in cachedSnapPoints)
        {
            if (sp == null) continue;
            // ITMSSnapPoint decide compatibilidad por tipo y descarta puntos ya ocupados.
            if (!sp.IsCompatible(this) || sp.isOccupied) continue;

            float dist = Vector3.Distance(cursorWorldPos, sp.transform.position);
            if (dist > sp.snapRadius) continue;

            if (!sp.TryGetMatchingRotation(
                NormalizeAngle(transform.eulerAngles.y),
                rotationSnapThreshold,
                out float matchedRotation))
                continue;

            if (dist < closestDist)
            {
                bestSnap = sp;
                closestDist = dist;
                bestMatchedRotation = matchedRotation;
            }
        }

        if (bestSnap != null)
            snappedRotationY = bestMatchedRotation;

        return bestSnap;
    }

    #endregion

    #region General Helpers

    // Actualiza la caché compartida de ITMSSnapPoint presentes en la escena.
    public void RefreshSnapPointsCache()
    {
        // La caché incluye todos los puntos de snap disponibles actualmente en escena.
        cachedSnapPoints = FindObjectsByType<ITMSSnapPoint>(FindObjectsSortMode.None);
    }

    // Devuelve la cámara activa usada para raycasts de ratón, recuperándola si es necesario.
    private Camera GetActiveCamera()
    {
        if (cachedCamera == null)
            cachedCamera = Camera.main;

        return cachedCamera;
    }

    // Localiza una propiedad de color tanto con nombre directo como con prefijo de shader.
    private string ResolveColorProperty(Material material, string baseName)
    {
        if (material == null) return null;
        if (material.HasProperty(baseName)) return baseName;
        if (material.HasProperty("_" + baseName)) return "_" + baseName;
        return null;
    }

    // Cambia el color de iluminación del material instanciado cuando la propiedad existe.
    private void SetLightColor(Color color)
    {
        if (instancedMaterial == null || string.IsNullOrEmpty(lightColorProperty)) return;
        instancedMaterial.SetColor(lightColorProperty, color);
    }

    // Restaura el color de iluminación original del material del objeto.
    private void ResetLightColor()
    {
        SetLightColor(originalLightColor);
    }

    // Aplica un color al material de outline específico de ITMS.
    private void SetOutlineColor(Color color)
    {
        if (itmsOutlineInstance == null || string.IsNullOrEmpty(outlineColorProperty)) return;
        itmsOutlineInstance.SetColor(outlineColorProperty, color);
    }

    // Devuelve el outline al color original configurado.
    private void ResetOutlineColor()
    {
        SetOutlineColor(originalOutlineColor);
    }

    // Intenta construir un rayo desde la cámara activa hasta la posición actual del cursor.
    private bool TryGetMouseRay(out Ray ray)
    {
        Camera cam = GetActiveCamera();
        if (cam == null || Mouse.current == null)
        {
            ray = default;
            return false;
        }

        ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        return true;
    }

    // Busca la superficie alcanzada por el cursor ignorando capas que no deben participar.
    private bool TryGetMouseHit(out RaycastHit hit, float distance = 200f)
    {
        hit = default;
        if (!TryGetMouseRay(out Ray ray)) return false;

        return Physics.Raycast(
            ray,
            out hit,
            distance,
            ~LayerMask.GetMask("Ignore Raycast", "Player", "Checkpoint")
        );
    }

    // Convierte la posición del cursor en un punto del mundo usando raycast.
    private bool TryGetMouseWorldPoint(out Vector3 worldPoint)
    {
        worldPoint = transform.position;

        if (!TryGetMouseHit(out RaycastHit hit))
            return false;

        worldPoint = hit.point;
        return true;
    }

    // Calcula una posición válida sobre pared para objetos configurados con placeOnWall.
    private bool TryGetWallPlacementPoint(out Vector3 wallPosition)
    {
        wallPosition = transform.position;

        if (!placeOnWall)
            return false;

        if (!TryGetMouseRay(out Ray ray))
            return false;

        if (Physics.Raycast(ray, out RaycastHit hit, 200f, wallMask))
        {
            // El offset separa ligeramente el objeto de la pared para evitar clipping.
            wallPosition = hit.point + hit.normal * wallOffset;
            return true;
        }

        return false;
    }

    #endregion

    #region Pending Movement and Snap Release

    // Aplica la posición pendiente calculada durante el arrastre.
    // No mueve el objeto si está fijado a un snap o si no puede moverse.
    private void HandlePendingPosition()
    {
        // Si está snapped, el punto de snap controla la posición y no se aplica movimiento libre.
        if (!hasPendingPosition || !isSelected || !canMove || isSnapped) return;

        transform.position = pendingTargetPosition;
        hasPendingPosition = false;
    }

    // Libera el snap si la rotación del objeto deja de coincidir con la rotación encajada.
    private void HandleRotationSnapRelease()
    {
        if (!isSnapped || currentSnap == null) return;

        float currentY = NormalizeAngle(transform.eulerAngles.y);
        float requiredY = NormalizeAngle(snappedRotationY);

        // Si se rota fuera del margen permitido, el objeto deja de estar encajado.
        if (Mathf.Abs(Mathf.DeltaAngle(currentY, requiredY)) > rotationSnapThreshold)
            ReleaseSnap();
    }

    #endregion

    #region ITMS Outline

    // Añade el material de outline ITMS a los renderers objetivo.
    // ITMSController lo activa al entrar en modo ITMS para marcar objetos manipulables.
    public void EnableITMSOutline()
    {
        if (itmsOutlineMaterial == null || targetRenderers == null || targetRenderers.Length == 0)
            return;

        // Si ya existe, no volver a añadir
        if (itmsOutlineInstance != null)
        {
            itmsOutlineActive = true;
            return;
        }

        // Se crea una instancia propia para animar grosor y color sin modificar el material base.
        itmsOutlineInstance = new Material(itmsOutlineMaterial);
        itmsOutlineInstance.SetFloat("_Thickness", 0f);

        if (string.IsNullOrEmpty(outlineColorProperty))
            outlineColorProperty = ResolveColorProperty(itmsOutlineInstance, "OutlineColor");

        if (!string.IsNullOrEmpty(outlineColorProperty))
            originalOutlineColor = itmsOutlineInstance.GetColor(outlineColorProperty);

        foreach (var rend in targetRenderers)
        {
            if (rend == null) continue;

            var mats = new List<Material>(rend.sharedMaterials);

            if (!mats.Contains(itmsOutlineInstance))
                mats.Add(itmsOutlineInstance);

            rend.sharedMaterials = mats.ToArray();
        }

        itmsOutlineActive = true;
    }

    // Destruye la instancia de material de outline al eliminarse el objeto.
    private void OnDestroy()
    {
        if (itmsOutlineInstance != null)
        {
            if (Application.isPlaying)
                Destroy(itmsOutlineInstance);
            else
                DestroyImmediate(itmsOutlineInstance);

            itmsOutlineInstance = null;
        }
    }

    // Retira el material de outline de los renderers y destruye su instancia temporal.
    // ITMSController lo llama al salir de modo ITMS.
    public void DisableITMSOutline()
    {
        itmsOutlineActive = false;

        if (itmsOutlineInstance == null || targetRenderers == null)
            return;

        foreach (var rend in targetRenderers)
        {
            if (rend == null) continue;

            var mats = new List<Material>(rend.sharedMaterials);
            mats.Remove(itmsOutlineInstance);
            rend.sharedMaterials = mats.ToArray();
        }

        if (Application.isPlaying)
            Destroy(itmsOutlineInstance);
        else
            DestroyImmediate(itmsOutlineInstance);

        itmsOutlineInstance = null;
    }

    // Suaviza el grosor del outline hacia su valor visible u oculto.
    private void HandleITMSOutline()
    {
        if (itmsOutlineInstance == null) return;

        float current = itmsOutlineInstance.GetFloat("_Thickness");
        float target = itmsOutlineActive ? 0.05f : 0f;
        float newValue = Mathf.MoveTowards(current, target, Time.deltaTime * 0.25f);

        itmsOutlineInstance.SetFloat("_Thickness", newValue);
    }

    #endregion

    #region Selection and Highlight

    // Cambia el material de hover mientras el objeto no está seleccionado.
    // ITMSController lo usa al pasar el cursor por encima en modo ITMS.
    public void Highlight(bool on)
    {
        if (isSelected) return;

        // El hover cambia material solo si el objeto no está seleccionado.
        ApplyMaterial(on ? highlightMaterial : defaultMaterial);
    }

    // Marca el objeto como seleccionado y prepara su estado para el arrastre.
    // ITMSController lo llama cuando el jugador selecciona este objeto.
    public void OnSelected()
    {
        isSelected = true;
        ApplyMaterial(highlightMaterial);

        // Durante el arrastre se desactiva el collider propio para evitar autocolisiones en raycasts/validaciones.
        if (selfCollider != null)
            selfCollider.enabled = false;

        SnapRotationToStep(45f);
    }

    // Intenta finalizar el arrastre y restaurar el estado visual/físico del objeto.
    // Si hay una colocación inválida, mantiene la selección activa.
    public void OnDeselected()
    {
        if (isInsideAnother)
        {
            // ITMSController mantendrá el objeto seleccionado porque la posición no es válida.
            Debug.Log("No puedes soltar aquí el objeto: Existe colisión con otros objetos de la escena.");
            ApplyMaterial(highlightMaterial);

            if (currentSnap != null)
            {
                // Al liberar snap, el punto vuelve a estar disponible para otros objetos.
        currentSnap.isOccupied = false;
                currentSnap = null;
            }

            return;
        }

        isSelected = false;
        hasPendingPosition = false;

        ApplyMaterial(defaultMaterial);
        ResetLightColor();

        if (selfCollider != null)
            selfCollider.enabled = true;

        if (currentSnap != null && !isSnapped)
            ReleaseSnap();

        // ConfirmCurrentPosition();
    }

    // Redondea la rotación vertical al múltiplo indicado y elimina inclinaciones.
    private void SnapRotationToStep(float degrees)
    {
        Vector3 euler = transform.eulerAngles;
        euler.y = Mathf.Round(euler.y / degrees) * degrees;
        euler.x = 0f;
        euler.z = 0f;
        transform.eulerAngles = euler;
    }

    #endregion

    #region Position and Reset

    // Calcula la próxima posición del objeto arrastrado.
    // ITMSController lo llama continuamente mientras el objeto está en estado Dragging.
    public void SetTargetPosition()
    {
        if (!canMove) return;

        Vector3 finalPos = transform.position;

        // CASO 1: objeto de pared
        if (placeOnWall && TryGetWallPlacementPoint(out Vector3 wallPos))
        {
            finalPos = wallPos;
        }
        // CASO 2: objeto normal (suelo / superficies generales)
        else
        {
            Vector3 candidatePoint = transform.position;
            if (TryGetMouseWorldPoint(out Vector3 mousePoint))
                candidatePoint = mousePoint;

            Ray downRay = new Ray(candidatePoint + Vector3.up * 5f, Vector3.down);

            if (Physics.Raycast(downRay, out RaycastHit downHit, 100f, ~LayerMask.GetMask("Ignore Raycast", "Player")))
                finalPos = downHit.point + Vector3.up * groundOffset;
            else
                finalPos = new Vector3(candidatePoint.x, transform.position.y, candidatePoint.z);
        }

        pendingTargetPosition = finalPos;
        hasPendingPosition = true;

        if (isSnapped && currentSnap != null)
        {
            isInsideAnother = false;
            ResetLightColor();
            return;
        }

        if (!isSnapped)
        {
            // Se valida la posición propuesta antes de permitir soltar el objeto.
            bool insideAnother = IsInsideAnotherObject(finalPos);
            isInsideAnother = insideAnother;

            if (insideAnother)
                SetLightColor(Color.red);
            else
                ResetLightColor();
        }
    }

    // Confirma la posición alcanzada al salir de ITMS.
    // ITMSController lo llama al liberar la física de los interactuables.
    public void ConfirmCurrentPosition()
    {
        if (currentSnap != null)
        {
            // ITMSSnapPoint define la posición exacta final al confirmar el objeto.
            transform.position = currentSnap.GetSnapWorldPosition();

            if (currentSnap.lockRotationOnSnap)
                transform.rotation = currentSnap.GetSnapWorldRotation(snappedRotationY);
        }

        initialPosition = transform.position;
        initialRotation = transform.rotation;

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            if (currentSnap != null)
            {
                rb.constraints = RigidbodyConstraints.FreezeAll;
                rb.isKinematic = true;
                rb.useGravity = false;
            }
            else
            {
                rb.constraints = originalConstraints;
                rb.isKinematic = stayKinematicAfterITMS;
                rb.useGravity = !stayKinematicAfterITMS;
            }
        }
    }

    // Devuelve el objeto a su posición y rotación iniciales confirmadas.
    // ITMSController lo usa cuando el jugador pulsa reset durante el arrastre.
    public void ResetToInitial()
    {
        transform.position = initialPosition;
        transform.rotation = initialRotation;

        isInsideAnother = false;
        pendingTargetPosition = transform.position;
        hasPendingPosition = false;

        ResetLightColor();
    }

    #endregion

    #region Snap System

    // Actualiza los colliders de todos los puntos de snap para este objeto.
    private void UpdateSnapColliders()
    {
        if (cachedSnapPoints == null) return;

        foreach (var sp in cachedSnapPoints)
        {
            if (sp == null) continue;
            // Cada ITMSSnapPoint activa su collider solo si este objeto es compatible y tiene rotación válida.
            sp.UpdateColliderForObject(this);
        }
    }

    // Busca el punto de snap compatible más cercano usando el cursor o la posición actual.
    private ITMSSnapPoint DetectBestSnapCandidate()
    {
        Vector3 cursorWorldPos = transform.position;
        if (TryGetMouseWorldPoint(out Vector3 mousePoint))
            cursorWorldPos = mousePoint;

        ITMSSnapPoint bestSnap = null;
        float closestDist = Mathf.Infinity;
        float bestMatchedRotation = 0f;

        foreach (var sp in cachedSnapPoints)
        {
            if (sp == null) continue;
            if (!sp.IsCompatible(this) || sp.isOccupied) continue;

            float dist = Vector3.Distance(cursorWorldPos, sp.transform.position);
            if (dist > sp.snapRadius) continue;

            if (!sp.TryGetMatchingRotation(
                NormalizeAngle(transform.eulerAngles.y),
                rotationSnapThreshold,
                out float matchedRotation))
                continue;

            if (dist < closestDist)
            {
                bestSnap = sp;
                closestDist = dist;
                bestMatchedRotation = matchedRotation;
            }
        }

        if (bestSnap != null)
            snappedRotationY = bestMatchedRotation;

        return bestSnap;
    }

    // Detecta directamente un punto de snap bajo el cursor y valida compatibilidad/rotación.
    private ITMSSnapPoint DetectSnapByMouse()
    {
        if (!TryGetMouseRay(out Ray ray))
            return null;

        if (Physics.Raycast(ray, out RaycastHit hit, 200f))
        {
            ITMSSnapPoint sp = hit.collider.GetComponent<ITMSSnapPoint>();
            if (sp != null && sp.IsCompatible(this) && !sp.isOccupied)
            {
                if (sp.TryGetMatchingRotation(
                    NormalizeAngle(transform.eulerAngles.y),
                    rotationSnapThreshold,
                    out float matchedRotation))
                {
                    snappedRotationY = matchedRotation;
                    return sp;
                }
            }
        }

        return null;
    }

    // Fija el objeto al ITMSSnapPoint seleccionado y marca ese punto como ocupado.
    private void ApplySnap(ITMSSnapPoint snap)
    {
        if (currentSnap != null && currentSnap != snap)
            currentSnap.isOccupied = false;

        currentSnap = snap;

        // El objeto se mueve exactamente al punto de encaje definido por ITMSSnapPoint.
        transform.position = snap.GetSnapWorldPosition();

        if (snap.lockRotationOnSnap)
            transform.rotation = snap.GetSnapWorldRotation(snappedRotationY);

        isSnapped = true;
        // El punto queda ocupado para impedir que otro interactuable se encaje ahí.
        snap.isOccupied = true;
        isInsideAnother = false;

        if (rb != null)
            rb.constraints = RigidbodyConstraints.FreezeAll;

        ResetLightColor();
    }

    // Libera el punto de snap actual y restaura restricciones físicas originales.
    private void ReleaseSnap()
    {
        if (currentSnap == null) return;

        currentSnap.isOccupied = false;
        currentSnap = null;
        isSnapped = false;

        if (rb != null)
            rb.constraints = originalConstraints;
    }

    #endregion

    #region Utilities and Gizmos

    // Convierte un ángulo al rango entre 0 y 360 grados.
    private static float NormalizeAngle(float angle)
    {
        angle %= 360f;
        return angle < 0f ? angle + 360f : angle;
    }

    // Instancia y aplica un material a los renderers objetivo.
    // Guarda la primera instancia para poder modificar su color posteriormente.
    private void ApplyMaterial(Material sourceMat)
    {
        if (targetRenderers == null || sourceMat == null) return;

        instancedMaterial = null;

        foreach (var rend in targetRenderers)
        {
            if (rend == null) continue;

            Material matInstance = new Material(sourceMat);
            rend.material = matInstance;

            if (instancedMaterial == null)
                instancedMaterial = matInstance;
        }

        if (instancedMaterial != null)
        {
            lightColorProperty = ResolveColorProperty(instancedMaterial, "LightColor");
            if (!string.IsNullOrEmpty(lightColorProperty))
                originalLightColor = instancedMaterial.GetColor(lightColorProperty);
        }
    }

    // Colorea el outline según el estado de validación.
    // Rojo para solapamiento, amarillo para snap y color original para estado libre.
    private void UpdateOutlineColor()
    {
        if (itmsOutlineInstance == null) return;

        if (isInsideAnother)
        {
            SetOutlineColor(Color.red);
        }
        else if (isSnapped)
        {
            SetOutlineColor(Color.yellow);
        }
        else
        {
            ResetOutlineColor();
        }
    }

    // Dibuja en escena el volumen usado para comprobar colocación y solapamientos.
    private void OnDrawGizmos()
    {
        if (storedSize == Vector3.zero) return;

        Vector3 pos = (Application.isPlaying && hasPendingPosition) ? pendingTargetPosition : transform.position;
        Quaternion rot = transform.rotation;
        Vector3 scaledSize = Vector3.Scale(storedSize, transform.lossyScale);

        Gizmos.matrix = Matrix4x4.TRS(pos, rot, Vector3.one);
        Gizmos.color = Color.white;
        Gizmos.DrawWireCube(storedCenter, scaledSize);
    }

    // Comprueba si una posición propuesta invade colliders externos del escenario.
    private bool IsInsideAnotherObject(Vector3 testPosition)
    {
        // Un objeto encajado se considera válido y no necesita comprobación de solapamiento.
        if (isSnapped) return false;

        Quaternion rot = transform.rotation;
        Vector3 scaledSize = Vector3.Scale(storedSize, transform.lossyScale) * 0.98f;

        Collider[] hits = Physics.OverlapBox(
            testPosition + rot * storedCenter,
            scaledSize * 0.5f,
            rot,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        Collider[] ownColliders = GetComponentsInChildren<Collider>();

        foreach (var h in hits)
        {
            bool isOwn = false;

            foreach (var c in ownColliders)
            {
                if (h == c)
                {
                    isOwn = true;
                    break;
                }
            }

            if (isOwn) continue;
            if (!h.enabled) continue;

            return true;
        }

        return false;
    }

    #endregion
}