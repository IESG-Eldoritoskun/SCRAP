using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ScrapCompactHud : MonoBehaviour
{
    public GameObject controls;
    public TMP_Text shortcuts;
    private ScrapRobotModules modules;
    private bool expanded;
    private void Awake() { if (controls) controls.SetActive(false); }
    private void Update()
    {
        if (!modules) modules = FindAnyObjectByType<ScrapRobotModules>();
        bool blocked = !modules || modules.BlocksGameplayInput;
        if (!blocked && Application.isFocused && Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
        {
            expanded = !expanded;
            ScrapInterfaceAudio.Play(expanded ? ScrapInterfaceAudio.Cue.Open : ScrapInterfaceAudio.Cue.Back);
        }
        if (controls) controls.SetActive(expanded && !blocked);
        if (shortcuts)
        {
            shortcuts.gameObject.SetActive(!blocked);
            shortcuts.text = "Tab  Equipo     I  Inventario\nM  Mapa     J  Archivo     H  " + (expanded ? "Ocultar controles" : "Controles");
        }
    }
}
