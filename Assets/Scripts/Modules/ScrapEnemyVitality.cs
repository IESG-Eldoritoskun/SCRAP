using UnityEngine;

public sealed class ScrapEnemyVitality : MonoBehaviour
{
    public float maximum=45;
    private float current,stunUntil;
    public float Current=>current;
    public bool IsStunned=>Time.time<stunUntil;
    public bool IsDefeated=>current<=0;
    public bool Heavy{get{var enemy=GetComponent<ScrapHeavyRobotEnemy>();return enemy&&!enemy.lightVariant;}}
    private void Awake(){current=maximum;}
    public void Restore(float value,bool active){current=Mathf.Clamp(value,0,maximum);gameObject.SetActive(active&&current>0);}
    public bool TakeDamage(float amount,Vector3 point,bool pulse=false)
    {
        if(current<=0||amount<=0)return false;
        var heavy=GetComponent<ScrapHeavyRobotEnemy>();float armor=Heavy&&heavy.State!="RECUPERANDO"?.35f:1f;
        float applied=Mathf.Min(current,amount*armor);current=Mathf.Max(0,current-applied);if(pulse)stunUntil=Time.time+(Heavy?.8f:3f);
        var combat=ScrapSaveSystem.Active?ScrapSaveSystem.Active.GetComponent<ScrapCombatAbilities>():FindAnyObjectByType<ScrapCombatAbilities>();
        if(combat)
        {
            combat.ConfirmHit(applied,current<=0,armor<1);
            if(current<=0){var fx=combat.GetComponent<ScrapImpactDirector>();if(fx)fx.Impact(point,Vector3.up,true,true);}
            ScrapCombatFeedback.Sound(current<=0?"defeat":"impact",point,false,current<=0?.32f:.13f);
        }
        if(current<=0){DropRewards();gameObject.SetActive(false);ScrapSaveSystem.Active?.SaveNow();}
        return true;
    }
    private void DropRewards()
    {
        var player=FindAnyObjectByType<ScrapRobotProgression>();if(!player)return;var health=player.GetComponent<ScrapRobotIntegrity>();if(!health||!health.LootPrefab)return;
        var loot=new System.Collections.Generic.List<ScrapRobotProgression.Stack>();int rolls=Heavy?3:1;
        for(int i=0;i<rolls;i++)
        {
            float roll=Random.value;var rarity=Heavy?(roll<.75f?ScrapRarity.Rare:ScrapRarity.Epic):roll<.6f?ScrapRarity.Common:roll<.85f?ScrapRarity.Uncommon:roll<.96f?ScrapRarity.Rare:roll<.995f?ScrapRarity.Epic:ScrapRarity.Legendary;
            var kind=Heavy&&i==0?ScrapItemKind.AbilityCore:(ScrapItemKind)Random.Range(0,4);var item=player.Find(kind,rarity);if(item)loot.Add(new ScrapRobotProgression.Stack{item=item,count=1});
        }
        if(loot.Count==0)return;var cache=Instantiate(health.LootPrefab,transform.position+Vector3.up*.12f,Quaternion.identity);cache.IsReward=true;cache.Initialize(loot);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cache.gameObject,gameObject.scene);
        player.GetComponent<ScrapRobotModules>()?.ShowWorldNotice(Heavy?"PESADO NEUTRALIZADO · Recupera sus piezas y núcleo":"DRON NEUTRALIZADO · Recupera sus componentes");
    }
}
