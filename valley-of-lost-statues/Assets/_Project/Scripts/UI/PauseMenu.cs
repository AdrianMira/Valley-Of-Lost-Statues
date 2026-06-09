using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Gestiona el menú de pausa del juego.
// Controla paneles, pestañas de controles, ajustes, confirmaciones,
// pausa real mediante Time.timeScale y bloqueo temporal de ITMS mientras el menú está abierto.
public class PauseMenu : MonoBehaviour
{
    #region Menu Panels

    // Menus
    public GameObject pausePanel;
    public GameObject menuContainer;

    public GameObject controlsPanel;

    public GameObject settingsPanel;

    public GameObject confirmationPanel;
    public TMPro.TextMeshProUGUI confirmationText;


    public GameObject playerControlsList;
    public GameObject itmsControlsList;

    private System.Action confirmAction;

    #endregion

    #region Buttons

    // Buttons
    public Button playerTabButton;
    public Button itmsTabButton;

    public Color normalColor = new Color(0.7f, 0.7f, 0.7f); // grisito

    #endregion

    #region ITMS Reference

    // ITMS Reference
    public ITMSController itmsController;

    #endregion

    #region Runtime State

    private bool isPaused = false;

    #endregion

    #region Unity Lifecycle

    // Inicializa el menú apagando los paneles principales y asegurando que el juego no empieza pausado.
    void Start()
    {
        pausePanel.SetActive(false);
        controlsPanel.SetActive(false);
        settingsPanel.SetActive(false);
        Time.timeScale = 1f;

        ShowPlayerControls();
    }

    // Escucha la tecla Escape para alternar entre pausar y reanudar el juego.
    void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    #endregion

    #region Pause Control

    // Pausa el juego, muestra el menú principal y bloquea las entradas de ITMS desde su controlador.
    public void PauseGame()
    {
        // if (itmsController != null && itmsController.IsInITMS)
        // {
        //     itmsController.ForceExitITMS(0.1f);
        // }

        if (itmsController != null)
            itmsController.isPausedByMenu = true;

        isPaused = true;
        pausePanel.SetActive(true);
        menuContainer.SetActive(true);
        controlsPanel.SetActive(false);
        settingsPanel.SetActive(false);
        confirmationPanel.SetActive(false);

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Reanuda el juego, oculta el menú y devuelve el control normal a ITMS.
    public void ResumeGame()
    {
        if (itmsController != null)
            itmsController.isPausedByMenu = false;

        isPaused = false;
        pausePanel.SetActive(false);
        controlsPanel.SetActive(false);
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    #endregion

    #region Game Exit

    // Cierra el juego en build o detiene el modo Play si se ejecuta desde el editor de Unity.
    public void ExitGame()
    {
        Debug.Log("Saliendo del juego...");

#if UNITY_EDITOR
    UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    #endregion

    #region Controls Menu

    //CONTROLS MENU

    // Muestra el panel de controles y oculta el panel principal de pausa.
    public void ShowControls()
    {
        pausePanel.SetActive(false);
        controlsPanel.SetActive(true);
    }

    // Muestra la lista de controles del jugador y actualiza el aspecto de las pestañas.
    public void ShowPlayerControls()
    {
        playerControlsList.SetActive(true);
        itmsControlsList.SetActive(false);

        UpdateTabVisuals(true);
    }

    // Muestra la lista de controles de ITMS y actualiza el aspecto de las pestañas.
    public void ShowITMSControls()
    {
        playerControlsList.SetActive(false);
        itmsControlsList.SetActive(true);

        UpdateTabVisuals(false);
    }

    #endregion

    #region Restart and Exit Confirmation

    // Abre la confirmación antes de reiniciar la escena actual.
    public void AskRestart()
    {
        ShowConfirmation("Restart level?", RestartLevel);
    }

    // Abre la confirmación antes de salir del juego.
    public void AskExit()
    {
        ShowConfirmation("Exit game?", ExitGame);
    }

    // Reinicia la escena actual y reactiva el tiempo por si el juego estaba pausado.
    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    #endregion

    #region Settings and Navigation

    // Muestra el panel de ajustes y oculta el resto de paneles principales.
    public void ShowSettings()
    {
        pausePanel.SetActive(false);
        controlsPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    // Vuelve al panel principal del menú de pausa.
    public void ShowPauseMenu()
    {
        pausePanel.SetActive(true);
        controlsPanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    #endregion

    #region Confirmation Panel

    // Muestra un panel de confirmación y guarda la acción que se ejecutará si el usuario acepta.
    public void ShowConfirmation(string message, System.Action action)
    {
        menuContainer.SetActive(false);
        controlsPanel.SetActive(false);
        settingsPanel.SetActive(false);

        confirmationPanel.SetActive(true);
        confirmationText.text = message;
        confirmAction = action;
    }

    // Ejecuta la acción confirmada y cierra el panel de confirmación.
    public void ConfirmYes()
    {
        confirmationPanel.SetActive(false);
        confirmAction?.Invoke();
    }

    // Cancela la confirmación y vuelve al contenedor principal del menú.
    public void ConfirmNo()
    {
        confirmationPanel.SetActive(false);
        menuContainer.SetActive(true);
    }

    #endregion

    #region Tab Visuals

    // Update button style
    // Actualiza el color visual de las pestañas para indicar qué lista de controles está activa.
    void UpdateTabVisuals(bool playerActive)
    {
        var playerColors = playerTabButton.colors;
        var itmsColors = itmsTabButton.colors;

        // Empiezan con color normal normales
        playerColors.normalColor = Color.white;
        itmsColors.normalColor = Color.white;

        if (playerActive)
        {
            itmsColors.normalColor = normalColor; // Apagar ITMS
        }
        else
        {
            playerColors.normalColor = normalColor; // Apagar Player
        }

        playerTabButton.colors = playerColors;
        itmsTabButton.colors = itmsColors;
    }

    #endregion
}