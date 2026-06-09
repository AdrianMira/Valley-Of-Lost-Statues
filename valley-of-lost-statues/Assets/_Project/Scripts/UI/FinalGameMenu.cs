using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System;

// Gestiona el menú final del juego.
// Permite continuar jugando, reiniciar desde el primer nivel o salir,
// usando un panel de confirmación antes de las acciones importantes.
public class FinalGameMenu : MonoBehaviour
{
    #region Panels

    [Header("Panels")]
    public GameObject finalGamePanel;
    public GameObject mainContent;
    public GameObject confirmationPanel;

    #endregion

    #region Text References

    [Header("Text")]
    public TextMeshProUGUI confirmationText;

    #endregion

    #region Scene Settings

    [Header("Scenes")]
    public string firstLevelSceneName = "Tutorial_Scene";

    #endregion

    #region Runtime State

    private Action confirmAction;

    #endregion

    #region Unity Lifecycle

    // Inicializa el menú final apagando el panel principal y el panel de confirmación.
    private void Start()
    {
        finalGamePanel.SetActive(false);
        confirmationPanel.SetActive(false);
    }

    #endregion

    #region Final Menu Control

    // Muestra el menú final, pausa el juego y libera el cursor para poder interactuar con la UI.
    public void ShowFinalGameMenu()
    {
        finalGamePanel.SetActive(true);
        mainContent.SetActive(true);
        confirmationPanel.SetActive(false);

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Cierra el menú final y reanuda el tiempo del juego.
    public void ContinuePlaying()
    {
        finalGamePanel.SetActive(false);
        confirmationPanel.SetActive(false);

        Time.timeScale = 1f;
    }

    #endregion

    #region Confirmation Requests

    // Pide confirmación antes de reiniciar desde el primer nivel configurado.
    public void AskRestartFromFirstLevel()
    {
        ShowConfirmation(
            "Are you sure you want to restart from the first level?",
            RestartFromFirstLevel
        );
    }

    // Pide confirmación antes de salir del juego.
    public void AskExitGame()
    {
        ShowConfirmation(
            "Are you sure you want to exit the game?",
            ExitGame
        );
    }

    #endregion

    #region Confirmation Panel

    // Muestra el panel de confirmación y guarda la acción que se ejecutará al aceptar.
    private void ShowConfirmation(string message, Action action)
    {
        mainContent.SetActive(false);
        confirmationPanel.SetActive(true);

        confirmationText.text = message;
        confirmAction = action;
    }

    // Ejecuta la acción confirmada y oculta el panel de confirmación.
    public void ConfirmYes()
    {
        confirmationPanel.SetActive(false);
        confirmAction?.Invoke();
    }

    // Cancela la confirmación y vuelve al contenido principal del menú final.
    public void ConfirmNo()
    {
        confirmationPanel.SetActive(false);
        mainContent.SetActive(true);
    }

    #endregion

    #region Scene and Exit Actions

    // Reactiva el tiempo y carga la escena configurada como primer nivel.
    private void RestartFromFirstLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(firstLevelSceneName);
    }

    // Cierra el juego en build o detiene el modo Play si se ejecuta desde el editor de Unity.
    private void ExitGame()
    {
        Debug.Log("Saliendo del juego...");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    #endregion
}