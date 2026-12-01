using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public sealed class ScrapDeathView : MonoBehaviour
{
    [SerializeField] private ScrapRobotIntegrity integrity;
    [SerializeField] private GameObject screen;
    [SerializeField] private TextMeshProUGUI reason;
    [SerializeField] private TextMeshProUGUI description;
    [SerializeField] private UnityEngine.UI.Button workshopButton;
    [SerializeField] private UnityEngine.UI.Button menuButton;
    private float previousTimeScale = 1f, openedAt;
    private bool paused, leaving;
    private GameObject createdInput;

    private void Start()
    {
        screen.SetActive(false);
        StyleButton(workshopButton, ScrapUiTheme.Hex(0x264247), ScrapUiTheme.Teal);
        StyleButton(menuButton, ScrapUiTheme.Hex(0x253445), ScrapUiTheme.Border);
        workshopButton.onClick.AddListener(ReturnToWorkshop);
        menuButton.onClick.AddListener(ReturnToMenu);
        if (integrity) integrity.Died += Show;
        if (integrity && integrity.IsDead) Show();
    }

    private static void StyleButton(UnityEngine.UI.Button button, Color fill, Color outline)
    {
        if (button.targetGraphic is ScrapHudGraphic frame)
        {
            frame.color = fill;
            frame.outline = outline;
            frame.SetVerticesDirty();
        }
    }

    private void Show()
    {
        if (paused) return;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        paused = true;
        leaving = false;
        openedAt = Time.unscaledTime;
        reason.text = integrity.Cause == ScrapRobotIntegrity.Failure.Battery ? "BATERÍA AGOTADA" : "INTEGRIDAD AGOTADA";
        description.text = integrity.Cause == ScrapRobotIntegrity.Failure.Battery ?
            "El robot se quedó sin energía para continuar." : "La estructura del robot sufrió daños críticos.";
        if (integrity.DroppedQuantity > 0) description.text += "\n" + integrity.DroppedQuantity + " objetos quedaron en el lugar del fallo.";
        screen.SetActive(true);
        workshopButton.interactable = menuButton.interactable = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        EnsureInput();
    }

    private void EnsureInput()
    {
        if (EventSystem.current) return;
        createdInput = new GameObject("SCRAP · Entrada pantalla de muerte", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        createdInput.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
        if (workshopButton.interactable) workshopButton.Select();
    }

    private void Update()
    {
        if (paused) EnsureInput();
        if (!paused || leaving || Time.unscaledTime - openedAt < .35f || workshopButton.interactable) return;
        workshopButton.interactable = menuButton.interactable = true;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(workshopButton.gameObject);
    }

    public void ReturnToWorkshop()
    {
        if (!paused || leaving || Time.unscaledTime - openedAt < .35f) return;
        leaving = true;
        integrity.RespawnAtWorkshop();
        screen.SetActive(false);
        ResumeTime();
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (createdInput) Destroy(createdInput);
    }

    public void ReturnToMenu()
    {
        if (!paused || leaving || Time.unscaledTime - openedAt < .35f) return;
        leaving = true;
        workshopButton.interactable = menuButton.interactable = false;
        ScrapSaveSystem.Active?.SaveNow();
        description.text = "Volviendo al menú principal…";
        StartCoroutine(LoadMenu());
    }

    private IEnumerator LoadMenu()
    {
        // Keep the death screen covering the world until Single unloads the session.
        var operation = SceneManager.LoadSceneAsync("Assets/Scenes/MainMenu.unity", LoadSceneMode.Single);
        while (operation != null && !operation.isDone) yield return null;
    }

    private void ResumeTime()
    {
        if (!paused) return;
        Time.timeScale = previousTimeScale;
        paused = false;
    }

    private void OnDestroy()
    {
        if (integrity) integrity.Died -= Show;
        ResumeTime();
        if (createdInput) Destroy(createdInput);
    }
}
