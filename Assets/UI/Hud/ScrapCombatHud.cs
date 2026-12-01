using TMPro;
using UnityEngine;

public sealed class ScrapCombatHud : MonoBehaviour
{
    [SerializeField] private ScrapCombatAbilities combat;
    [SerializeField] private TextMeshProUGUI target;
    [SerializeField] private TextMeshProUGUI saveStatus;
    private void Update()
    {
        if(!combat)return;
        var modules=combat.GetComponent<ScrapRobotModules>();var health=combat.GetComponent<ScrapRobotIntegrity>();
        if(target)target.text=!modules.BlocksGameplayInput&&!health.IsDead?(combat.ConfirmedHit?"<color=#37DCC8>"+combat.HitLabel+"</color>\n":"")+combat.TargetInfo:"";
        var save=ScrapSaveSystem.Active;
        if(saveStatus)saveStatus.text=save&&(save.Status!="PARTIDA GUARDADA"||Time.unscaledTime-save.LastSavedAt<3f)?save.Status:"";
    }
}
