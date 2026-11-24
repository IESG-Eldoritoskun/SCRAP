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
        if(saveStatus)saveStatus.text=ScrapSaveSystem.Active?ScrapSaveSystem.Active.Status+" · F5":"";
    }
}
