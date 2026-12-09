using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ScrapCompactHud : MonoBehaviour
{
    public GameObject controls;
    public TMP_Text shortcuts;
    private bool maintenanceLayout;
    private TMP_Text controlsHint;
    private ScrapRobotModules modules;
    private bool expanded;
    private string keyboardControls;
    private void Awake() { if (controls) controls.SetActive(false); }
    public RectTransform UseMaintenanceLayout(TMP_Text hint, float width, float gap)
    {
        maintenanceLayout = true;
        controlsHint = hint;
        if (!controls || !(controls.transform is RectTransform panel)) return null;
        panel.SetParent(hint.rectTransform, false);
        panel.anchorMin = panel.anchorMax = Vector2.one;
        panel.pivot = Vector2.right;
        panel.anchoredPosition = new Vector2(0, gap);
        panel.sizeDelta = new Vector2(width, panel.sizeDelta.y);
        var keys = panel.Find("Keys");
        if (keys && keys.TryGetComponent<TMP_Text>(out var text))
        {
            float textWidth = width - 40;
            float height = Mathf.Ceil(text.GetPreferredValues(text.text, textWidth, 0).y);
            text.rectTransform.anchoredPosition = new Vector2(20, -18);
            text.rectTransform.sizeDelta = new Vector2(textWidth, height);
            panel.sizeDelta = new Vector2(width, height + 36);
            for (int i = 0; i < panel.childCount; i++)
            {
                var child = panel.GetChild(i);
                if (child != keys) child.gameObject.SetActive(false);
            }
        }
        return panel;
    }
    private void Update()
    {
        if (!modules) modules = FindAnyObjectByType<ScrapRobotModules>();
        bool blocked = !modules || modules.BlocksGameplayInput;
        if (!blocked && Application.isFocused && ScrapInput.Available && ScrapInput.Pressed(UnityEngine.InputSystem.Key.H))
        {
            expanded = !expanded;
            ScrapInterfaceAudio.Play(expanded ? ScrapInterfaceAudio.Cue.Open : ScrapInterfaceAudio.Cue.Back);
        }
        if (controls) controls.SetActive(expanded && !blocked);
        if (ScrapInput.UsingGamepad)
        {
            if (controlsHint) controlsHint.text = "Cruceta izq. Misiones · LT + View Controles";
            if (shortcuts)
            {
                shortcuts.gameObject.SetActive(!blocked && !maintenanceLayout);
                shortcuts.text = "View  Inventario    Cruceta der.  Mapa\nCruceta izq.  Misiones    LT + View  Controles";
            }
            if (controls && controls.transform.Find("Keys") is Transform keys && keys.TryGetComponent<TMP_Text>(out var text))
            {
                if (keyboardControls == null) keyboardControls = text.text;
                text.text = "Sticks  Mover / mirar · LS  Correr\nA  Saltar · B  Agacharse · Y  Interactuar\nLT / RT  Apuntar / disparar · LB / RB  Habilidades\nRS  Impulso · X  Restablecer puzle\nCruceta arriba  Linterna · abajo  Cámara\nView  Inventario · Menu  Pausa\nLT + cruceta izq.  Archivo\nLT + X / Y  Elegir ruta 1 / 2";
            }
            return;
        }
        if (keyboardControls != null && controls && controls.transform.Find("Keys") is Transform original && original.TryGetComponent<TMP_Text>(out var originalText))
            originalText.text = keyboardControls;
        if (controlsHint) controlsHint.text = expanded ? "[L] Misiones   ·   [H] Ocultar controles" : "[L] Misiones   ·   [H] Controles";
        if (shortcuts)
        {
            shortcuts.gameObject.SetActive(!blocked && !maintenanceLayout);
            shortcuts.text = "Tab  Equipo     I  Inventario\nM  Mapa     L  Misiones     H  " + (expanded ? "Ocultar controles" : "Controles");
        }
    }
}
