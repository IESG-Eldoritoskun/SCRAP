using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

public sealed class ScrapStoryView : MonoBehaviour
{
    private const float CaptionHeight = 260f;
    private const float DialogueBodyTop = 75f;
    private const float DialogueFooterHeight = 84f;
    public bool IsOpen => window && window.activeSelf;
    private GameObject window, dialoguePanel, archivePanel, createdInput, previousSelection;
    private TextMeshProUGUI speaker, dialogue, counter, recordTitle, recordAuthor, recordBody, archiveStatus;
    private UnityEngine.UI.Button next, dismiss, replay;
    private ScrapStoryContent.Conversation archiveChapter;
    private UnityEngine.UI.ScrollRect recordScroll;
    private GameObject illustrationBackground;
    private UnityEngine.UI.RawImage illustration;
    private UnityEngine.UI.AspectRatioFitter illustrationFit;
    private TextMeshProUGUI captionSpeaker, captionText;
    private UnityEngine.UI.Button captionNext;
    private float illustrationFade, revealDelay;
    private Canvas hud;
    private bool hudWasEnabled;
    private readonly List<UnityEngine.UI.Button> recordButtons = new List<UnityEngine.UI.Button>();
    private ScrapStoryContent.Conversation conversation;
    private Action finished;
    private int line, openedFrame, advancedFrame = -1;
    private float characters, previousScale;
    private CursorLockMode previousLock;
    private bool previousCursor;

    private AudioSource speech;
    private AudioClip[] speechClips;
    private int voiceProfile, speechLetters, speechNote;
    private float nextSpeech;

    private void PrepareVoice(ScrapStoryContent.Line entry, bool illustrated)
    {
        if (!speech)
        {
            var host = transform.Find("SCRAP · Voz de diálogo");
            if (!host) { host = new GameObject("SCRAP · Voz de diálogo").transform; host.SetParent(transform, false); }
            speech = host.GetComponent<AudioSource>();
            if (!speech) speech = host.gameObject.AddComponent<AudioSource>();
            speech.playOnAwake = false; speech.spatialBlend = 0; speech.ignoreListenerPause = true;
            speech.dopplerLevel = 0; speech.priority = 48;
        }
        if (speechClips == null || !speechClips[0])
        {
            speechClips = new AudioClip[3];
            for (int profile = 0; profile < speechClips.Length; profile++)
            {
                const int sampleRate = 22050;
                var samples = new float[1103]; // 50 ms, with soft edges to avoid clicks.
                float frequency = profile == 0 ? 245 : profile == 1 ? 390 : 175;
                for (int i = 0; i < samples.Length; i++)
                {
                    float t = i / (float)sampleRate;
                    float envelope = Mathf.Clamp01(t / .005f) * Mathf.Clamp01((.05f - t) / .008f) * Mathf.Exp(-t * 24);
                    float phase = 2 * Mathf.PI * frequency * t + .18f * Mathf.Sin(2 * Mathf.PI * 37 * t);
                    float tone = Mathf.Sin(phase) + .22f * Mathf.Sin(phase * 2) + (profile == 2 ? .12f * Mathf.Sin(phase * 5) : 0);
                    samples[i] = tone * envelope * .45f;
                }
                var clip = AudioClip.Create("SCRAP · Voz " + profile, samples.Length, 1, sampleRate, false);
                clip.SetData(samples, 0); speechClips[profile] = clip;
            }
        }
        string name = entry.speaker ?? "";
        voiceProfile = illustrated ? 1 : name.IndexOf("LUMA", StringComparison.OrdinalIgnoreCase) >= 0 ? 0 :
            name.IndexOf("SEÑAL", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("TRANSMISIÓN", StringComparison.OrdinalIgnoreCase) >= 0 ? 2 : 1;
        speech.Stop(); speechLetters = speechNote = 0; nextSpeech = 0;
    }

    private void SpeakCharacters(TMP_Text text, int from, int to)
    {
        if (!speech || from >= to) return;
        bool letter = false;
        for (int i = from; i < to; i++)
            if (char.IsLetterOrDigit(text.textInfo.characterInfo[i].character)) { speechLetters++; letter = true; }
        if (!Application.isFocused || ScrapInterfaceAudio.InterfaceGain <= 0) { speech.Stop(); return; }
        // Never queue a burst after a slow frame, nor sound spaces, punctuation or markup.
        if (!letter || speechLetters < 2 || Time.unscaledTime < nextSpeech) return;
        speechLetters = 0; nextSpeech = Time.unscaledTime + .065f;
        bool illustrated = illustrationBackground.activeSelf;
        speech.volume = (illustrated ? .14f : .085f) * Mathf.Clamp01(ScrapInterfaceAudio.InterfaceGain);
        float pitch = illustrated ? conversation.lines[line].voicePitch : 1f;
        speech.pitch = pitch * (1f + Mathf.Sin(++speechNote * 2.17f) * .045f);
        speech.clip = speechClips[voiceProfile]; speech.Play();
    }

    private RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    {
        var node = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)node.transform; rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(w, h); return rect;
    }
    private TextMeshProUGUI Text(string name, Transform parent, float x, float y, float w, float h, float size)
    {
        var text = Rect(name, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = ScrapUiTheme.Body; text.fontSize = size; text.color = ScrapUiTheme.Text;
        text.raycastTarget = false; text.alignment = TextAlignmentOptions.TopLeft; text.lineSpacing = 6;
        return text;
    }
    private UnityEngine.UI.Button Button(string title, Transform parent, float x, float y, float w, UnityEngine.Events.UnityAction callback, float height = 58)
    {
        var rect = Rect(title, parent, x, y, w, height);
        var graphic = rect.gameObject.AddComponent<ScrapHudGraphic>(); graphic.shape = ScrapHudGraphic.Shape.Key;
        graphic.color = ScrapUiTheme.Surface; graphic.outline = ScrapUiTheme.Border; graphic.accent = ScrapUiTheme.Leaf;
        var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = graphic;
        button.onClick.AddListener(callback);
        var label = Text("Texto", rect, 0, 0, w - 24, height - 6, 26); label.alignment = TextAlignmentOptions.Center; label.text = title;
        return button;
    }
    private GameObject Panel(string name, float y, float w, float h)
    {
        var rect = Rect(name, window.transform, 0, y, w, h);
        var frame = rect.gameObject.AddComponent<ScrapHudGraphic>(); frame.shape = ScrapHudGraphic.Shape.Frame;
        frame.color = ScrapUiTheme.Alpha(ScrapUiTheme.Panel, .96f); frame.outline = ScrapUiTheme.Border; frame.accent = ScrapUiTheme.Amber;
        return rect.gameObject;
    }
    private void Build()
    {
        window = new GameObject("SCRAP · Conversaciones y registros", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        window.transform.SetParent(transform, false);
        var canvas = window.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 120;
        ScrapUiTheme.ConfigureScale(window.GetComponent<UnityEngine.UI.CanvasScaler>());
        window.AddComponent<UnityEngine.UI.Image>().color = ScrapUiTheme.Alpha(ScrapUiTheme.Backdrop, .18f);
        BuildGameplayDialogue();
        archivePanel = Panel("Archivo del Taller", 0, 1360, 820);
        var heading = Text("Archivo", archivePanel.transform, 0, 331, 1230, 64, 47); heading.text = "Archivo del taller";
        archiveStatus = Text("Estado archivo", archivePanel.transform, -450, 233, 290, 75, 24);
        recordTitle = Text("Título registro", archivePanel.transform, 185, 245, 850, 85, 37);
        recordAuthor = Text("Origen registro", archivePanel.transform, 185, 152, 850, 54, 24); recordAuthor.color = ScrapUiTheme.Teal;
        var viewport = Rect("Lector desplazable", archivePanel.transform, 185, -80, 850, 400);
        viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        viewport.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, .001f);
        recordScroll = viewport.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
        recordScroll.viewport = viewport; recordScroll.horizontal = false; recordScroll.vertical = true;
        recordScroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped; recordScroll.scrollSensitivity = 40;
        recordBody = Text("Registro", viewport, 0, 0, 850, 400, 25);
        recordBody.rectTransform.anchorMin = new Vector2(0, 1); recordBody.rectTransform.anchorMax = Vector2.one;
        recordBody.rectTransform.pivot = new Vector2(.5f, 1); recordBody.rectTransform.sizeDelta = new Vector2(0, 400);
        recordBody.rectTransform.anchoredPosition = Vector2.zero; recordScroll.content = recordBody.rectTransform;
        var track = Rect("Desplazamiento del registro", archivePanel.transform, 633, -80, 10, 400);
        track.gameObject.AddComponent<UnityEngine.UI.Image>().color = ScrapUiTheme.Alpha(ScrapUiTheme.Border, .25f);
        var handle = Rect("Indicador de lectura", track, 0, 0, 10, 40);
        handle.sizeDelta = Vector2.zero;
        var handleGraphic = handle.gameObject.AddComponent<UnityEngine.UI.Image>(); handleGraphic.color = ScrapUiTheme.Leaf;
        var scrollbar = track.gameObject.AddComponent<UnityEngine.UI.Scrollbar>(); scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handleGraphic; scrollbar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
        recordScroll.verticalScrollbar = scrollbar;
        recordScroll.verticalScrollbarVisibility = UnityEngine.UI.ScrollRect.ScrollbarVisibility.AutoHide;
        for (int i = 0; i < ScrapStoryContent.Data.records.Length; i++)
        {
            int index = i;
            float spacing = Mathf.Min(76, 390f / Mathf.Max(1, ScrapStoryContent.Data.records.Length - 1));
            recordButtons.Add(Button("Registro " + (i + 1).ToString("00"), archivePanel.transform, -450, 135 - i * spacing, 285,
                () => DisplayRecord(ScrapStoryContent.Data.records[index]), 46));
        }
        dismiss = Button("Volver", archivePanel.transform, 440, -335, 340, Close);
        replay = Button("Ver cinemática", archivePanel.transform, 120, -335, 270, ReplayChapter);
        var hint = Text("Ayuda archivo", archivePanel.transform, -370, -335, 460, 65, 23); hint.text = "Rueda del ratón  Desplazar texto\nJ  Abrir el archivo";
        BuildIllustration();
        ScrapUiTheme.Apply(window);
        ScrapUiTheme.UseBodyText(recordBody);
        ScrapUiTheme.UseBodyText(dialogue);
        ScrapUiTheme.UseBodyText(captionText);
        window.SetActive(false);
    }

    private void BuildGameplayDialogue()
    {
        dialoguePanel = Panel("Conversación", 42f, 1280f, DialogueBodyTop + 36f + DialogueFooterHeight);
        var panel = (RectTransform)dialoguePanel.transform;
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 42f);

        speaker = Text("Interlocutor", panel, 0, 0, 0, 46, 35);
        speaker.color = ScrapUiTheme.Teal;
        dialogue = Text("Diálogo", panel, 0, 0, 0, 42, 34);
        dialogue.lineSpacing = 10;
        foreach (var label in new[] { speaker, dialogue })
        {
            var rect = label.rectTransform;
            rect.anchorMin = Vector2.up;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, 1f);
            rect.sizeDelta = new Vector2(-88f, rect.sizeDelta.y);
            rect.anchoredPosition = new Vector2(0f, label == speaker ? -22f : -DialogueBodyTop);
        }

        counter = Text("Secuencia", panel, 0, 0, 0, 40, 23);
        counter.alignment = TextAlignmentOptions.MidlineLeft;
        counter.rectTransform.anchorMin = Vector2.zero;
        counter.rectTransform.anchorMax = Vector2.right;
        counter.rectTransform.offsetMin = new Vector2(44f, 19f);
        counter.rectTransform.offsetMax = new Vector2(-278f, 59f);
        next = Button("Continuar", panel, -152f, 39f, 216f, Advance);
        var button = (RectTransform)next.transform;
        button.anchorMin = button.anchorMax = Vector2.right;
        button.anchoredPosition = new Vector2(-152f, 39f);
    }

    private bool FitDialogueWidth()
    {
        var panel = (RectTransform)dialoguePanel.transform;
        float canvasWidth = ((RectTransform)window.transform).rect.width;
        if (canvasWidth <= 0f) return false;
        float width = Mathf.Min(1280f, canvasWidth * .92f);
        if (Mathf.Approximately(panel.rect.width, width)) return false;
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        return true;
    }

    private void FitDialogueHeight()
    {
        int visible = Mathf.Min(dialogue.maxVisibleCharacters, dialogue.textInfo.characterCount);
        float bodyHeight = 42f;
        if (visible > 0)
        {
            var textInfo = dialogue.textInfo;
            int lastLine = textInfo.characterInfo[visible - 1].lineNumber;
            bodyHeight = Mathf.Max(bodyHeight, Mathf.Ceil(textInfo.lineInfo[0].ascender - textInfo.lineInfo[lastLine].descender));
        }
        if (Mathf.Approximately(dialogue.rectTransform.rect.height, bodyHeight)) return;
        dialogue.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, bodyHeight);
        ((RectTransform)dialoguePanel.transform).SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical, DialogueBodyTop + bodyHeight + DialogueFooterHeight);
    }

    private void BuildIllustration()
    {
        var background = Rect("Fondo de la viñeta", window.transform, 0, 0, 0, 0);
        background.anchorMin = Vector2.zero;
        background.anchorMax = Vector2.one;
        background.SetAsFirstSibling();
        illustrationBackground = background.gameObject;
        var fill = illustrationBackground.AddComponent<UnityEngine.UI.Image>();
        fill.color = Color.black;
        fill.raycastTarget = false;

        var artwork = Rect("Área de la ilustración", background, 0, 0, 0, 0);
        artwork.anchorMin = Vector2.zero;
        artwork.anchorMax = Vector2.one;
        artwork.offsetMin = new Vector2(0, CaptionHeight);
        artwork.offsetMax = Vector2.zero;
        var picture = Rect("Viñeta", artwork, 0, 0, 0, 0);
        illustration = picture.gameObject.AddComponent<UnityEngine.UI.RawImage>();
        illustration.raycastTarget = false;
        illustrationFit = picture.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
        illustrationFit.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;

        var band = Rect("Subtítulos", background, 0, CaptionHeight / 2, 0, CaptionHeight);
        band.anchorMin = Vector2.zero;
        band.anchorMax = Vector2.right;
        var bandFill = band.gameObject.AddComponent<ScrapHudGraphic>();
        bandFill.shape = ScrapHudGraphic.Shape.MaintenancePlate;
        bandFill.color = ScrapUiTheme.Panel;
        bandFill.outline = ScrapUiTheme.Border;
        bandFill.accent = ScrapUiTheme.Amber;
        bandFill.raycastTarget = false;

        captionSpeaker = Text("Interlocutor", band, 0, 93, 0, 42, 29);
        captionSpeaker.color = ScrapUiTheme.Teal;
        captionText = Text("Subtítulo", band, 0, 20, 0, 108, 38);
        foreach (var label in new[] { captionSpeaker, captionText })
        {
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(.1f, .5f);
            rect.anchorMax = new Vector2(.9f, .5f);
            label.alignment = TextAlignmentOptions.Top;
        }
        captionText.enableAutoSizing = true;
        captionText.fontSizeMin = 27;
        captionText.fontSizeMax = 38;
        captionNext = Button("Continuar", band, -146, -80, 212, Advance);
        var buttonRect = (RectTransform)captionNext.transform;
        buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(1f, .5f);

        var controls = Text("Controles de cinemática", band, 0, -83, 0, 38, 23);
        controls.rectTransform.anchorMin = controls.rectTransform.anchorMax = new Vector2(0, .5f);
        controls.rectTransform.pivot = new Vector2(0, .5f);
        controls.rectTransform.anchoredPosition = new Vector2(48, -83);
        controls.rectTransform.sizeDelta = new Vector2(490, 38);
        controls.color = ScrapUiTheme.Muted;
        controls.text = "Espacio · Avanzar     Esc · Omitir";
        illustrationBackground.SetActive(false);
    }

    private bool ShowIllustration(string name)
    {
        var texture = string.IsNullOrEmpty(name) ? null :
            Resources.Load<Texture2D>("ScrapStory/" + (name.Contains("/") ? name : "Opening/" + name));
        illustrationBackground.SetActive(texture != null);
        if (texture == illustration.texture) return texture != null;
        illustration.texture = texture;
        if (texture)
        {
            illustrationFit.aspectRatio = (float)texture.width / texture.height;
            illustrationFade = 0f;
            illustration.color = new Color(1f, 1f, 1f, 0f);
        }
        return texture != null;
    }
    private void Open()
    {
        if (!window) Build();
        previousScale = Time.timeScale; previousLock = Cursor.lockState; previousCursor = Cursor.visible;
        previousSelection = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        var batteryHud = FindAnyObjectByType<ScrapBatteryHud>();
        hud = batteryHud ? batteryHud.GetComponentInParent<Canvas>() : null;
        if (hud) { hudWasEnabled = hud.enabled; hud.enabled = false; }
        if (!EventSystem.current)
        {
            createdInput = new GameObject("SCRAP · Entrada narrativa", typeof(EventSystem), typeof(InputSystemUIInputModule));
            createdInput.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
        openedFrame = Time.frameCount; Time.timeScale = 0; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        window.SetActive(true); ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Open);
    }
    public void ShowConversation(ScrapStoryContent.Conversation value, Action completed = null)
    {
        if (IsOpen || value == null || value.lines == null || value.lines.Length == 0) return;
        Open();
        BeginConversation(value, completed);
    }

    private void BeginConversation(ScrapStoryContent.Conversation value, Action completed)
    {
        conversation = value;
        finished = completed;
        line = 0;
        openedFrame = Time.frameCount;
        archivePanel.SetActive(false);
        DisplayLine();
    }

    private void ReplayChapter()
    {
        if (!IsOpen || !archivePanel.activeSelf || archiveChapter == null) return;
        BeginConversation(archiveChapter, null);
    }
    private void DisplayLine()
    {
        var entry = conversation.lines[line];
        bool illustrated = ShowIllustration(entry.illustration);
        PrepareVoice(entry, illustrated);
        dialoguePanel.SetActive(!illustrated);
        string action = line + 1 == conversation.lines.Length ? "Terminar" : "Continuar";
        if (illustrated)
        {
            captionSpeaker.text = entry.speaker;
            captionText.text = entry.text;
            captionText.maxVisibleCharacters = 0;
            captionText.ForceMeshUpdate();
            revealDelay = illustrationFade < 1f ? .32f : .14f;
            captionNext.GetComponentInChildren<TextMeshProUGUI>().text = action;
            captionNext.Select();
            return;
        }
        speaker.text = entry.speaker;
        dialogue.text = entry.text;
        dialogue.maxVisibleCharacters = 0;
        characters = 0;
        FitDialogueWidth();
        dialogue.ForceMeshUpdate();
        FitDialogueHeight();
        counter.text = conversation.title + "  /  " + (line + 1) + " de " + conversation.lines.Length;
        next.GetComponentInChildren<TextMeshProUGUI>().text = action;
        next.Select();
    }
    public void Advance()
    {
        if (!IsOpen || conversation == null || Time.frameCount == openedFrame || Time.frameCount == advancedFrame) return;
        advancedFrame = Time.frameCount;
        bool illustrated = illustrationBackground.activeSelf;
        var visibleText = illustrated ? captionText : dialogue;
        if (visibleText.maxVisibleCharacters < visibleText.textInfo.characterCount)
        {
            visibleText.maxVisibleCharacters = visibleText.textInfo.characterCount;
            if (!illustrated) FitDialogueHeight();
            speech.Stop();
            return;
        }
        if (++line < conversation.lines.Length)
        {
            DisplayLine();
            if (!illustrationBackground.activeSelf) ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Focus);
        }
        else { var callback = finished; Close(); callback?.Invoke(); }
    }
    public void ShowArchive(ScrapStoryContent.Record selected = null)
    {
        if (IsOpen) return;
        Open(); conversation = null; finished = null; dialoguePanel.SetActive(false); archivePanel.SetActive(true);
        illustrationBackground.SetActive(false);
        archiveChapter = null;
        replay.gameObject.SetActive(false);
        var story = ScrapWorkshopStory.Active; int found = 0;
        for (int i = 0; i < recordButtons.Count; i++)
        {
            bool unlocked = story && story.HasRecord(ScrapStoryContent.Data.records[i].id);
            recordButtons[i].interactable = unlocked; if (unlocked) found++;
            recordButtons[i].GetComponentInChildren<TextMeshProUGUI>().text = unlocked ? ScrapStoryContent.Data.records[i].code : "Sin recuperar";
        }
        archiveStatus.text = found + " de " + recordButtons.Count + " registros\nrecuperados";
        if (selected != null) DisplayRecord(selected);
        else
        {
            recordTitle.text = "Las piezas también guardan recuerdos";
            recordAuthor.text = "Explora las terminales para recuperar registros";
            recordBody.text = "Aquí podrás volver a leer los mensajes encontrados.\n\nLos registros no recuperados permanecen bloqueados.";
            FitRecord();
        }
        dismiss.Select();
    }
    private void DisplayRecord(ScrapStoryContent.Record record)
    {
        if (!ScrapWorkshopStory.Active || !ScrapWorkshopStory.Active.HasRecord(record.id)) return;
        recordTitle.text = record.title; recordAuthor.text = record.author; recordBody.text = record.body;
        archiveChapter = ScrapStoryContent.Dialogue(ScrapWorkshopStory.Active.ChapterForRecord(record.id));
        replay.gameObject.SetActive(archiveChapter != null);
        FitRecord();
        ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Focus);
    }
    private void FitRecord()
    {
        Canvas.ForceUpdateCanvases();
        recordBody.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            Mathf.Max(recordScroll.viewport.rect.height, recordBody.preferredHeight + 20));
        recordScroll.verticalNormalizedPosition = 1;
    }
    private void RevealCaption()
    {
        int visible = captionText.maxVisibleCharacters;
        int length = captionText.textInfo.characterCount;
        if (visible >= length) return;

        revealDelay -= Time.unscaledDeltaTime;
        int before = visible;
        while (revealDelay <= 0f && visible < length)
        {
            char character = captionText.textInfo.characterInfo[visible++].character;
            revealDelay += ".?!…".IndexOf(character) >= 0 ? .21f : .029f;
        }
        captionText.maxVisibleCharacters = visible;
        SpeakCharacters(captionText, before, visible);
    }

    private void Update()
    {
        if (!IsOpen) return;
        if (illustrationBackground.activeSelf && illustrationFade < 1f)
        {
            illustrationFade = Mathf.MoveTowards(illustrationFade, 1f, Time.unscaledDeltaTime * 3f);
            illustration.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, illustrationFade));
        }
        if (illustrationBackground.activeSelf) RevealCaption();
        else if (conversation != null)
        {
            bool widthChanged = FitDialogueWidth();
            if (widthChanged) dialogue.ForceMeshUpdate();
            int before = Mathf.Min(dialogue.maxVisibleCharacters, dialogue.textInfo.characterCount);
            characters += Time.unscaledDeltaTime * 42;
            int visible = Mathf.Max(before, Mathf.Min(dialogue.textInfo.characterCount, Mathf.FloorToInt(characters)));
            if (visible != before) dialogue.maxVisibleCharacters = visible;
            if (widthChanged || visible != before) FitDialogueHeight();
            SpeakCharacters(dialogue, before, visible);
        }
        if (Time.frameCount == openedFrame || !Application.isFocused || !ScrapInput.Available) return;
        if (ScrapInput.Pressed(UnityEngine.InputSystem.Key.Escape) || (conversation == null && ScrapInput.Pressed(UnityEngine.InputSystem.Key.J))) Close();
        // Gamepad A submits the selected dialogue button through the UI module.
        else if (conversation != null && (Keyboard.current?.spaceKey.wasPressedThisFrame ?? false)) Advance();
    }
    public void Close()
    {
        if (!IsOpen) return;
        if (speech) speech.Stop();
        illustration.texture = null;
        window.SetActive(false); Time.timeScale = previousScale; Cursor.lockState = previousLock; Cursor.visible = previousCursor;
        if (hud) hud.enabled = hudWasEnabled;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(previousSelection);
        if (createdInput) Destroy(createdInput);
        ScrapWorkshopStory.Active?.NotifyClosed();
        conversation = null; finished = null; ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Back);
    }
    private void OnDisable() => Close();
    private void OnDestroy()
    {
        if (speechClips != null) foreach (var clip in speechClips) if (clip) Destroy(clip);
    }
}
