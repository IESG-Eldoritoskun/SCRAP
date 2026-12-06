using UnityEngine;

public sealed class ScrapEnemyVitality : MonoBehaviour
{
    public float maximum=45;
    private float current,stunUntil;
    public float Current=>current;
    public bool IsStunned=>Time.time<stunUntil;
    public bool IsDefeated=>current<=0;
    internal ScrapZoneBossEncounter Encounter { get; set; }
    internal bool GrantsLoot { get; set; } = true;
    public bool Heavy{get{var enemy=GetComponent<ScrapHeavyRobotEnemy>();return enemy&&!enemy.lightVariant;}}
    private void Awake(){current=maximum;}
    public void Restore(float value,bool active){current=Mathf.Clamp(value,0,maximum);gameObject.SetActive(active&&current>0);}
    public bool TakeDamage(float amount,Vector3 point,bool pulse=false)
    {
        if(current<=0||amount<=0||(Encounter&&!Encounter.Engaged))return false;
        var heavy=GetComponent<ScrapHeavyRobotEnemy>();float armor=Heavy&&heavy.State!="RECUPERANDO"?.35f:1f;
        float applied=Mathf.Min(current,amount*armor);current=Mathf.Max(0,current-applied);if(pulse)stunUntil=Time.time+(Heavy?.8f:3f);
        var combat=ScrapSaveSystem.Active?ScrapSaveSystem.Active.GetComponent<ScrapCombatAbilities>():FindAnyObjectByType<ScrapCombatAbilities>();
        if(combat)
        {
            combat.ConfirmHit(applied,current<=0,armor<1);
            if(current<=0){var fx=combat.GetComponent<ScrapImpactDirector>();if(fx)fx.Impact(point,Vector3.up,true,true);}
            ScrapCombatFeedback.Sound(current<=0?"defeat":"impact",point,false,current<=0?.32f:.13f);
        }
        if(current<=0){if(GrantsLoot)DropRewards();gameObject.SetActive(false);ScrapSaveSystem.Active?.SaveNow();}
        return true;
    }
    private void DropRewards()
    {
        var player=FindAnyObjectByType<ScrapRobotProgression>();if(!player)return;var health=player.GetComponent<ScrapRobotIntegrity>();if(!health||!health.LootPrefab)return;
        var encounter=GetComponentInParent<ScrapZoneBossEncounter>();bool boss=encounter&&encounter.boss==this;
        var loot=new System.Collections.Generic.List<ScrapRobotProgression.Stack>();int rolls=boss?(gameObject.scene.name=="Zone04_NucleoEnergetico"?6:4):Heavy?4:2;
        for(int i=0;i<rolls;i++)
        {
            float roll=Random.value;var rarity=Heavy||boss?(roll<.75f?ScrapRarity.Rare:ScrapRarity.Epic):roll<.6f?ScrapRarity.Common:roll<.85f?ScrapRarity.Uncommon:roll<.96f?ScrapRarity.Rare:roll<.995f?ScrapRarity.Epic:ScrapRarity.Legendary;
            var kind=(Heavy||boss)&&i==0?ScrapItemKind.AbilityCore:(ScrapItemKind)Random.Range(0,4);var item=player.Find(kind,rarity);if(item)loot.Add(new ScrapRobotProgression.Stack{item=item,count=1});
        }
        for (int i = 0; i < loot.Count; i++)
        {
            float angle = (i * 360f / loot.Count + Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * Random.Range(.4f, .7f);
            // Keep drops on this side of walls, then settle them onto the floor.
            if (Physics.Raycast(transform.position + Vector3.up * .25f, offset.normalized, out var wall,
                offset.magnitude, ~0, QueryTriggerInteraction.Ignore) && !wall.transform.IsChildOf(transform)) offset = Vector3.zero;
            Vector3 position = ScrapLootGlow.GroundPosition(transform.position + offset, transform, out var normal) + normal * .025f;
            var cache = Instantiate(health.LootPrefab, position, Quaternion.identity);
            cache.IsReward = true;
            var source = GetComponent<ScrapPersistentId>();
            cache.SourceId = source ? source.id : "";
            cache.Initialize(new System.Collections.Generic.List<ScrapRobotProgression.Stack> { loot[i] });
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cache.gameObject, gameObject.scene);
        }
        if (loot.Count > 0) player.GetComponent<ScrapRobotModules>()?.ShowWorldNotice(Heavy?"PESADO NEUTRALIZADO · E para recoger sus piezas y núcleo":"ROBOT NEUTRALIZADO · E para recoger sus componentes");
    }
}
