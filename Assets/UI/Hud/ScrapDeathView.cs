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
        if (screen.TryGetComponent<UnityEngine.UI.Image>(out var backdrop))
            backdrop.color = ScrapUiTheme.Alpha(ScrapUiTheme.Backdrop, .82f);
        LayoutRecovery();
        StyleButton(workshopButton, ScrapUiTheme.Teal);
        StyleButton(menuButton, ScrapUiTheme.Border);
        workshopButton.onClick.AddListener(ReturnToWorkshop);
        menuButton.onClick.AddListener(ReturnToMenu);
        if (integrity) integrity.Died += Show;
        if (integrity && integrity.IsDead) Show();
    }

    private void LayoutRecovery()
    {
        if (!(reason.transform.parent is RectTransform panel)) return;
        panel.sizeDelta = new Vector2(1010, 770);
        var system = panel.Find("SystemLabel");
        if (system) system.gameObject.SetActive(false);
        var redundant = panel.Find("Title");
        if (redundant) redundant.gameObject.SetActive(false);
        if (panel.Find("FailureIcon") is RectTransform icon)
            icon.anchoredPosition = new Vector2(0, 293);
        PlaceLabel(reason, 210, 900, 78, 56);
        PlaceLabel(description, 113, 860, 94, 29);
        LayoutAction(workshopButton, "Volver al taller", 10);
        LayoutAction(menuButton, "Guardar y volver al menú", -110);
        var details = panel.Find("WorkshopExplanation");
        if (details && details.TryGetComponent<TextMeshProUGUI>(out var explanation))
        {
            explanation.text = "En el taller recuperarás energía e integridad.\nPuedes volver a recoger el botín donde caíste.";
            PlaceLabel(explanation, -226, 860, 100, 26);
            explanation.color = ScrapUiTheme.Text;
        }
        var controls = panel.Find("Controls");
        if (controls && controls.TryGetComponent<TextMeshProUGUI>(out var keys))
        {
            keys.text = "↑ ↓  Elegir     ·     Enter  Confirmar";
            PlaceLabel(keys, -323, 820, 42, 23);
        }
    }

    private static void LayoutAction(UnityEngine.UI.Button button, string text, float y)
    {
        var rect = (RectTransform)button.transform;
        rect.anchoredPosition = new Vector2(0, y);
        rect.sizeDelta = new Vector2(840, 90);
        var number = rect.Find("Number");
        if (number) number.gameObject.SetActive(false);
        var label = rect.Find("Label");
        if (!label || !label.TryGetComponent<TextMeshProUGUI>(out var caption)) return;
        caption.text = text;
        PlaceLabel(caption, 0, 740, 76, 34);
    }

    private static void PlaceLabel(TextMeshProUGUI label, float y, float width, float height, float size)
    {
        label.rectTransform.anchoredPosition = new Vector2(0, y);
        label.rectTransform.sizeDelta = new Vector2(width, height);
        label.enableAutoSizing = false;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
    }

    private static void StyleButton(UnityEngine.UI.Button button, Color outline)
    {
        if (button.targetGraphic is ScrapHudGraphic frame)
        {
            frame.color = ScrapUiTheme.Surface;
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
        reason.text = integrity.Cause == ScrapRobotIntegrity.Failure.Battery ? "Batería agotada" : "Robot averiado";
        reason.color = integrity.Cause == ScrapRobotIntegrity.Failure.Battery ? ScrapUiTheme.Amber : ScrapUiTheme.Danger;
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
