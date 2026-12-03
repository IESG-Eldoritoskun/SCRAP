using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class ScrapMainMenu : MonoBehaviour
{
    [SerializeField] private ScrapStudioSplash studioSplash;
    public bool IsPresentingStudio=>studioSplash&&studioSplash.IsPlaying;
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private GameObject creditsPanel;
    [SerializeField] private GameObject quitPanel;
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private CanvasGroup introFade;
    [SerializeField] private UnityEngine.UI.Button playButton;
    [SerializeField] private UnityEngine.UI.Button optionsButton;
    [SerializeField] private UnityEngine.UI.Button creditsButton;
    [SerializeField] private UnityEngine.UI.Button quitButton;
    [SerializeField] private UnityEngine.UI.Button optionsBack;
    [SerializeField] private UnityEngine.UI.Button creditsBack;
    [SerializeField] private UnityEngine.UI.Button quitCancel;
    [SerializeField] private UnityEngine.UI.Button quitConfirm;
    [SerializeField] private UnityEngine.UI.Button loadingBack;
    [SerializeField] private UnityEngine.UI.Button newGameButton,newGameConfirm,newGameCancel;
    [SerializeField] private GameObject newGamePanel;
    [SerializeField] private UnityEngine.UI.Slider volumeSlider;
    [SerializeField] private UnityEngine.UI.Slider sensitivitySlider;
    [SerializeField] private UnityEngine.UI.Toggle fullscreenToggle;
    [SerializeField] private TextMeshProUGUI volumeValue;
    [SerializeField] private TextMeshProUGUI sensitivityValue;
    [SerializeField] private TextMeshProUGUI loadingText;
    [SerializeField] private UnityEngine.UI.Image loadingProgress;
    [SerializeField] private TextMeshProUGUI loadingPercent;
    [SerializeField] private RectTransform loadingSpinner;
    [SerializeField] private string[] gameScenes = {
        "Assets/Scenes/Zone01_Taller.unity", "Assets/Scenes/Zone02_Ensamblaje.unity",
        "Assets/Scenes/Zone03_Reciclaje.unity", "Assets/Scenes/Zone04_NucleoEnergetico.unity",
        "Assets/Scenes/Exterior_Fabrica.unity"
    };
    private bool loading;
    public bool IsLoading=>loading;
    private GameObject currentPanel;
    private const string VolumeKey = "SCRAP.MasterVolume";
    private const string SensitivityKey = "SCRAP.MouseSensitivity";
    private const string FullscreenKey = "SCRAP.Fullscreen";

    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        var inputModule = GetComponentInChildren<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        if (inputModule && inputModule.actionsAsset == null) inputModule.AssignDefaultActions();
        AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, .8f);
        volumeSlider.SetValueWithoutNotify(AudioListener.volume);
        sensitivitySlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(SensitivityKey, .12f) / .12f);
        bool fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;
        fullscreenToggle.SetIsOnWithoutNotify(fullscreen);
        if (!Application.isEditor) Screen.fullScreen = fullscreen;
        UpdateValues();

        playButton.onClick.AddListener(()=>{ScrapSaveSystem.ResumeRequested=true;Play();});
        if(newGameButton)newGameButton.onClick.AddListener(()=>ShowPanel(newGamePanel,newGameConfirm.gameObject));
        if(newGameConfirm)newGameConfirm.onClick.AddListener(()=>{ScrapSaveSystem.ResumeRequested=false;Play();});
        if(newGameCancel)newGameCancel.onClick.AddListener(Back);
        var playLabel=playButton.GetComponentsInChildren<TextMeshProUGUI>(true);foreach(var label in playLabel)if(label.text=="JUGAR"||label.text=="Jugar")label.text=ScrapSaveSystem.HasSave?"Continuar":"Jugar";
        optionsButton.onClick.AddListener(() => ShowPanel(optionsPanel, volumeSlider.gameObject));
        creditsButton.onClick.AddListener(() => ShowPanel(creditsPanel, creditsBack.gameObject));
        quitButton.onClick.AddListener(() => ShowPanel(quitPanel, quitCancel.gameObject));
        optionsBack.onClick.AddListener(Back);
        creditsBack.onClick.AddListener(Back);
        quitCancel.onClick.AddListener(Back);
        quitConfirm.onClick.AddListener(Quit);
        loadingBack.onClick.AddListener(Back);
        volumeSlider.onValueChanged.AddListener(SetVolume);
        sensitivitySlider.onValueChanged.AddListener(SetSensitivity);
        fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        StyleLoadingPanel();
        ShowPanel(mainPanel, playButton.gameObject);
        loadingPanel.SetActive(false);
    }

    private void StyleLoadingPanel()
    {
        var root = (RectTransform)loadingPanel.transform;
        var artwork = Resources.Load<Texture2D>("ScrapStory/Opening/01-aislamiento");
        if (artwork)
        {
            var background = new GameObject("Fábrica al atardecer", typeof(RectTransform), typeof(UnityEngine.UI.RawImage));
            var rect = (RectTransform)background.transform;
            Place(rect, root, 0, 0, 1, 1);
            rect.SetAsFirstSibling();
            var image = background.GetComponent<UnityEngine.UI.RawImage>();
            image.texture = artwork;
            image.color = new Color(.77f, .81f, .86f);
            image.raycastTarget = false;
            var fit = background.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            fit.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)artwork.width / artwork.height;
        }

        var frame = (RectTransform)root.Find("LoadingFrame");
        frame.SetAsLastSibling();
        Place(frame, root, .055f, .244f, .491f, .756f);
        var panel = frame.Find("Frame").GetComponent<ScrapHudGraphic>();
        panel.color = ScrapUiTheme.Hex(0x101B25, .96f);
        panel.outline = ScrapUiTheme.Border;
        panel.accent = ScrapUiTheme.Amber;
        panel.cut = 28f;

        var title = root.Find("Title").GetComponent<TextMeshProUGUI>();
        title.text = "SCRAP";
        title.characterSpacing = 4f;
        StyleLoadingLabel(title, frame, .69f, .89f, 104f, ScrapUiTheme.Text);
        StyleLoadingLabel(root.Find("LoadingHeading").GetComponent<TextMeshProUGUI>(), frame, .88f, .96f, 26f, ScrapUiTheme.Teal);
        StyleLoadingLabel(loadingText, frame, .49f, .67f, 32f, ScrapUiTheme.Text);
        StyleLoadingLabel(loadingPercent, frame, .49f, .60f, 38f, ScrapUiTheme.Teal, TextAlignmentOptions.MidlineRight);
        loadingText.rectTransform.anchorMax = new Vector2(.73f, .67f);
        loadingText.rectTransform.offsetMax = Vector2.zero;
        loadingPercent.rectTransform.anchorMin = new Vector2(.74f, .49f);
        loadingPercent.rectTransform.offsetMin = Vector2.zero;

        var track = (RectTransform)root.Find("ProgressTrack");
        var trackFrame = (RectTransform)root.Find("ProgressFrame");
        Place(trackFrame, frame, .085f, .415f, .915f, .462f);
        Place(track, frame, .096f, .427f, .904f, .450f);
        loadingProgress.color = ScrapUiTheme.Teal;
        var progressBorder = trackFrame.GetComponent<ScrapHudGraphic>();
        progressBorder.color = ScrapUiTheme.Hex(0x203541);
        progressBorder.accent = ScrapUiTheme.Teal;
        progressBorder.details = false;

        var tip = root.Find("Tip").GetComponent<TextMeshProUGUI>();
        tip.text = "Antes de salir, revisa tu batería y elige una ruta.";
        StyleLoadingLabel(tip, frame, .21f, .36f, 26f, ScrapUiTheme.Muted);
        Place((RectTransform)loadingBack.transform, frame, .085f, .065f, .40f, .18f);
        root.Find("LoadingFooter").gameObject.SetActive(false);
        loadingSpinner.gameObject.SetActive(false);
        frame.gameObject.SetActive(true);
    }

    private static void Place(RectTransform rect, RectTransform parent, float left, float bottom, float right, float top)
    {
        if (rect.parent != parent) rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void StyleLoadingLabel(TextMeshProUGUI label, RectTransform parent, float bottom, float top, float fontSize, Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        Place(label.rectTransform, parent, .085f, bottom, .915f, top);
        label.alignment = alignment;
        label.color = color;
        label.enableAutoSizing = true;
        label.fontSizeMin = 15f;
        label.fontSizeMax = fontSize;
    }

    private IEnumerator Start()
    {
        if (studioSplash) yield return studioSplash.Present();
        float elapsed = 0f;
        introFade.blocksRaycasts = true;
        while (elapsed < .6f)
        {
            elapsed += Time.unscaledDeltaTime;
            introFade.alpha = 1f - Mathf.Clamp01(elapsed / .6f);
            yield return null;
        }
        introFade.alpha = 0;
        introFade.blocksRaycasts = false;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(playButton.gameObject);
    }

    private void Update()
    {
        if (IsPresentingStudio) return;
        if (loading || Keyboard.current == null) return;
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (currentPanel == mainPanel) ShowPanel(quitPanel, quitCancel.gameObject);
            else Back();
        }
        if (currentPanel != mainPanel || !EventSystem.current) return;
        int direction = Keyboard.current.sKey.wasPressedThisFrame ? 1 :
            Keyboard.current.wKey.wasPressedThisFrame ? -1 : 0;
        if (direction == 0) return;
        var buttons = newGameButton?new[] { playButton, newGameButton, optionsButton, creditsButton, quitButton }:new[] { playButton, optionsButton, creditsButton, quitButton };
        int index = Array.FindIndex(buttons, b => b.gameObject == EventSystem.current.currentSelectedGameObject);
        index = (index + direction + buttons.Length) % buttons.Length;
        EventSystem.current.SetSelectedGameObject(buttons[index].gameObject);
    }

    private void ShowPanel(GameObject panel, GameObject selection)
    {
        mainPanel.SetActive(panel == mainPanel);
        optionsPanel.SetActive(panel == optionsPanel);
        creditsPanel.SetActive(panel == creditsPanel);
        quitPanel.SetActive(panel == quitPanel);
        currentPanel = panel;
        if(newGamePanel)newGamePanel.SetActive(panel==newGamePanel);
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(selection);
    }

    private void Back()
    {
        loadingPanel.SetActive(false);
        PlayerPrefs.Save();
        ShowPanel(mainPanel, playButton.gameObject);
    }

    private void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
        UpdateValues();
    }

    private void SetSensitivity(float value)
    {
        PlayerPrefs.SetFloat(SensitivityKey, value * .12f);
        UpdateValues();
    }

    private void SetFullscreen(bool value)
    {
        PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
        if (!Application.isEditor) Screen.fullScreen = value;
    }

    private void UpdateValues()
    {
        volumeValue.text = Mathf.RoundToInt(volumeSlider.value * 100f) + "%";
        sensitivityValue.text = sensitivitySlider.value.ToString("0.0") + "×";
    }

    private void Play()
    {
        if (IsPresentingStudio) return;
        if (loading) return;
        foreach (string scene in gameScenes)
        {
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                loadingPanel.SetActive(true);
                loadingText.text = "No se pudo encontrar una zona. Vuelve al menú e inténtalo de nuevo.";
                loadingBack.gameObject.SetActive(true);
                if (EventSystem.current) EventSystem.current.SetSelectedGameObject(loadingBack.gameObject);
                return;
            }
        }
        PlayerPrefs.Save();
        loading = true;
        DontDestroyOnLoad(gameObject);
        mainPanel.SetActive(false);
        optionsPanel.SetActive(false);
        creditsPanel.SetActive(false);
        quitPanel.SetActive(false);
        if(newGamePanel)newGamePanel.SetActive(false);
        loadingPanel.SetActive(true);
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        SetLoadingProgress(0f);
        loadingBack.gameObject.SetActive(false);
        StartCoroutine(LoadGame());
    }

    private IEnumerator LoadGame()
    {
        // Present the complete overlay before scene loading starts work on the main thread.
        yield return null;
        yield return new WaitForEndOfFrame();
        ScrapFirstPersonPlayer player = null;
        string[] zoneNames = { "EL TALLER", "ENSAMBLAJE", "RECICLAJE", "NÚCLEO ENERGÉTICO", "EXTERIOR Y CAMINOS" };
        for (int i = 0; i < gameScenes.Length; i++)
        {
            loadingText.text = "PREPARANDO " + (i < zoneNames.Length ? zoneNames[i] : "LA FÁBRICA");
            var operation = SceneManager.LoadSceneAsync(gameScenes[i], i == 0 ? LoadSceneMode.Single : LoadSceneMode.Additive);
            while (!operation.isDone)
            {
                SetLoadingProgress((i + Mathf.Clamp01(operation.progress / .9f)) / gameScenes.Length);
                yield return null;
            }
            SetLoadingProgress((i + 1f) / gameScenes.Length);
            if (i == 0)
            {
                player = FindAnyObjectByType<ScrapFirstPersonPlayer>();
                if (player) player.enabled = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
        SceneManager.SetActiveScene(SceneManager.GetSceneByPath(gameScenes[0]));
        if (player)
        {
            var playerCamera = player.GetComponentInChildren<Camera>();
            foreach (var camera in FindObjectsByType<Camera>())
                if (camera != playerCamera && camera.targetTexture == null) camera.enabled = false;
            foreach (var listener in FindObjectsByType<AudioListener>())
                listener.enabled = playerCamera && listener.gameObject == playerCamera.gameObject;
        }
        if(player)player.GetComponent<ScrapSaveSystem>()?.BeginSession();
        SetLoadingProgress(1f);
        loadingText.text = "TODO LISTO";
        yield return new WaitForSecondsRealtime(.35f);
        if (player) player.enabled = true;
        Destroy(gameObject);
    }

    private void SetLoadingProgress(float progress)
    {
        loadingProgress.fillAmount = Mathf.Clamp01(progress);
        if (loadingPercent) loadingPercent.text = Mathf.RoundToInt(progress * 100f) + "%";
    }

    private void Quit()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnApplicationQuit() => PlayerPrefs.Save();
}
