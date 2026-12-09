using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class ScrapMissionView : MonoBehaviour
{
    private sealed class Row
    {
        public ScrapMissionJournal.Entry Entry;
        public UnityEngine.UI.Button Button;
        public TextMeshProUGUI Status;
    }

    private readonly List<Row> rows = new();
    private ScrapRobotModules modules;
    private ScrapMissionJournal journal;
    private GameObject window, ownedInput;
    private ScrapMissionId selected;
    private TextMeshProUGUI title, location, summary, objective, reward, actionLabel;
    private UnityEngine.UI.Button follow, close;

    internal void Show(bool open, ScrapMissionJournal missions)
    {
        if (!open)
        {
            if (window) window.SetActive(false);
            return;
        }
        journal = missions;
        if (!window) Build();
        selected = journal.Tracked;
        window.SetActive(true);
        Refresh();
        EnsureInput();
        FocusSelected();
    }

    private void Update()
    {
        if (window && window.activeSelf && !EventSystem.current)
        {
            EnsureInput();
            FocusSelected();
        }
        else if (ownedInput && !modules.PanelOpen && !modules.HelpOpen &&
                 !ScrapPauseView.BlocksInput && !ScrapWorkshopStory.BlocksInput)
        {
            Destroy(ownedInput);
            ownedInput = null;
        }
    }

    private void EnsureInput()
    {
        if (EventSystem.current) return;
        if (ownedInput) Destroy(ownedInput);
        ownedInput = new GameObject("SCRAP · Entrada diario", typeof(EventSystem), typeof(InputSystemUIInputModule));
        ownedInput.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private void FocusSelected()
    {
        if (!EventSystem.current) return;
        foreach (var row in rows)
            if (row.Entry.Id == selected) { row.Button.Select(); break; }
    }

    private void FocusMission(ScrapMissionId id)
    {
        selected = id;
        Refresh();
    }

    private void FollowSelected()
    {
        if (journal.Follow(selected))
        {
            ScrapInterfaceAudio.Play(ScrapInterfaceAudio.Cue.Confirm);
            modules.SetMissionsOpen(false);
        }
    }

    private void Refresh()
    {
        foreach (var row in rows)
        {
            var entry = row.Entry;
            var status = journal.Status(entry.Id);
            bool highlighted = selected == entry.Id;
            bool tracked = journal.Tracked == entry.Id;
            var graphic = (ScrapHudGraphic)row.Button.targetGraphic;
            graphic.outline = highlighted ? ScrapUiTheme.Teal : ScrapUiTheme.Border;
            graphic.color = highlighted ? ScrapUiTheme.Raised : ScrapUiTheme.Surface;
            graphic.SetVerticesDirty();
            row.Status.text = StatusLabel(status) + (tracked ? "  ·  En seguimiento" : "");
            row.Status.color = tracked ? ScrapUiTheme.Teal : status == ScrapMissionStatus.Completed ? ScrapUiTheme.Leaf : ScrapUiTheme.Muted;
            if (!highlighted) continue;

            title.text = entry.Title;
            location.text = entry.Area + "  ·  " + StatusLabel(status);
            summary.text = entry.Summary;
            if (status == ScrapMissionStatus.Locked)
                objective.text = "Completa el capítulo del Taller para desbloquear este encargo.";
            else if (status == ScrapMissionStatus.Completed)
                objective.text = entry.Id == ScrapMissionId.Story ? "Has completado la historia." : "Encargo completado.";
            else
            {
                var target = journal.Objective(entry.Id, ScrapWorkshopStory.Active, transform.position);
                objective.text = string.IsNullOrEmpty(target.Title) ? "Continúa explorando el complejo." :
                    ScrapMaintenanceHud.SentenceCase(target.Title) + (target.Track ? "  ·  " + Mathf.CeilToInt(target.Distance) + " m" : "") +
                    "\n" + target.Instructions;
            }
            reward.text = string.IsNullOrEmpty(entry.Reward) ? "" : "Recompensa · " + entry.Reward;
            follow.interactable = journal.CanFollow(selected) && !tracked;
            actionLabel.text = tracked ? "En seguimiento" :
                entry.Id == ScrapMissionId.Story ? "Volver a la historia" :
                status == ScrapMissionStatus.Completed ? "Completada" :
                status == ScrapMissionStatus.Locked ? "Por desbloquear" : "Seguir misión";
        }

        UnityEngine.UI.Button selectedRow = rows[0].Button;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Entry.Id == selected) selectedRow = rows[i].Button;
            rows[i].Button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = i > 0 ? rows[i - 1].Button : close,
                selectOnDown = i + 1 < rows.Count ? rows[i + 1].Button : null,
                selectOnRight = follow.interactable ? follow : close
            };
        }
        follow.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = selectedRow, selectOnUp = close };
        close.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = selectedRow,
            selectOnDown = follow.interactable ? follow : selectedRow };
    }

    private static string StatusLabel(ScrapMissionStatus status)
    {
        switch (status)
        {
            case ScrapMissionStatus.Available: return "Disponible";
            case ScrapMissionStatus.InProgress: return "En curso";
            case ScrapMissionStatus.Completed: return "Completada";
            default: return "Bloqueada";
        }
    }

    private void Build()
    {
        modules = GetComponent<ScrapRobotModules>();
        window = new GameObject("SCRAP · Diario de misiones", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        window.transform.SetParent(transform, false);
        var canvas = window.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 78;
        ScrapUiTheme.ConfigureScale(window.GetComponent<CanvasScaler>());
        window.AddComponent<UnityEngine.UI.Image>().color = ScrapUiTheme.Alpha(ScrapUiTheme.Backdrop, .88f);

        var panel = Rect(window.transform, "Diario", 0, 0, 1472, 830);
        Frame(panel, ScrapUiTheme.Panel, false, 24);
        Label(panel, "Diario de misiones", -366, 340, 620, 64, 52, true);
        close = Button(panel, "Cerrar", 598, 340, 180, 54, () => modules.SetMissionsOpen(false));
        Label(panel, "Misiones", -446, 242, 455, 46, 28, true).color = ScrapUiTheme.Teal;
        var viewport = Rect(panel, "Lista de misiones", -446, -30, 470, 500);
        viewport.gameObject.AddComponent<RectMask2D>();
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 42;
        scroll.viewport = viewport;
        const float rowPitch = 82f;
        var content = Rect(viewport, "Contenido", 0, 0, 460, Mathf.Max(500, ScrapMissionJournal.Entries.Length * rowPitch));
        content.anchorMin = content.anchorMax = new Vector2(.5f, 1f);
        content.pivot = new Vector2(.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        scroll.content = content;
        for (int i = 0; i < ScrapMissionJournal.Entries.Length; i++)
        {
            var entry = ScrapMissionJournal.Entries[i];
            var button = Button(content, "", 0, 0, 450, 76, () => FocusMission(entry.Id));
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
            rect.anchoredPosition = new Vector2(0, -41 - i * rowPitch);
            Label(rect, entry.Title, 0, 15, 400, 32, 27, true);
            var status = Label(rect, "", 0, -16, 400, 28, 23);
            rows.Add(new Row { Entry = entry, Button = button, Status = status });
        }

        var divider = Rect(panel, "Separador", -184, -15, 1, 555).gameObject.AddComponent<UnityEngine.UI.Image>();
        divider.color = ScrapUiTheme.Border;
        divider.raycastTarget = false;
        title = Label(panel, "", 262, 239, 792, 50, 40, true);
        location = Label(panel, "", 262, 184, 792, 37, 27);
        location.color = ScrapUiTheme.Teal;
        summary = Label(panel, "", 262, 101, 792, 93, 29);
        summary.alignment = TextAlignmentOptions.TopLeft;
        objective = Label(panel, "", 262, -68, 792, 190, 27);
        objective.alignment = TextAlignmentOptions.TopLeft;
        objective.color = ScrapUiTheme.Muted;
        reward = Label(panel, "", 262, -196, 792, 43, 26, true);
        reward.color = ScrapUiTheme.Leaf;
        follow = Button(panel, "Seguir misión", 262, -260, 792, 67, FollowSelected);
        actionLabel = follow.GetComponentInChildren<TextMeshProUGUI>();
        Label(panel, "La flecha del HUD y el mapa muestran la misión que sigues.", -223, -356, 900, 38, 23)
            .color = ScrapUiTheme.Muted;
        Label(panel, "L / Esc  Cerrar", 570, -356, 235, 38, 23).alignment = TextAlignmentOptions.Right;
    }

    private static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private static ScrapHudGraphic Frame(RectTransform rect, Color color, bool clickable, float cut)
    {
        var graphic = rect.gameObject.AddComponent<ScrapHudGraphic>();
        graphic.shape = ScrapHudGraphic.Shape.Frame;
        graphic.color = color;
        graphic.outline = ScrapUiTheme.Border;
        graphic.accent = ScrapUiTheme.Teal;
        graphic.cut = cut;
        graphic.details = false;
        graphic.raycastTarget = clickable;
        return graphic;
    }

    private static TextMeshProUGUI Label(Transform parent, string value, float x, float y, float width, float height, float size, bool heading = false)
    {
        var label = Rect(parent, "Texto", x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
        var font = heading ? ScrapUiTheme.Heading : ScrapUiTheme.Body;
        if (font) label.font = font;
        label.text = value;
        label.fontSize = size;
        label.color = ScrapUiTheme.Text;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.lineSpacing = 6;
        label.raycastTarget = false;
        label.gameObject.AddComponent<ScrapInputHintText>();return label;
    }

    private static UnityEngine.UI.Button Button(Transform parent, string value, float x, float y, float width, float height, UnityAction callback)
    {
        var rect = Rect(parent, string.IsNullOrEmpty(value) ? "Misión" : value, x, y, width, height);
        var graphic = Frame(rect, ScrapUiTheme.Surface, true, 11);
        var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = graphic;
        button.onClick.AddListener(callback);
        if (!string.IsNullOrEmpty(value))
            Label(rect, value, 0, 0, width - 30, height, 27, true).alignment = TextAlignmentOptions.Center;
        rect.gameObject.AddComponent<ScrapUiButtonMotion>();
        return button;
    }

    private void OnDestroy() { if (ownedInput) Destroy(ownedInput); }
}
