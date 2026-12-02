using System.Linq;
using UnityEngine;

/// <summary>Presentation-only guidance. Story flags remain owned by ScrapWorkshopStory.</summary>
public readonly struct ScrapObjectiveGuidance
{
    public readonly string Title, Instructions, Area;
    public readonly Vector3 Position;
    public readonly bool Track;
    public readonly float Distance;
    private static ScrapFirstPersonPlayer cachedPlayer;
    public ScrapObjectiveGuidance(string title,string instructions,string area,Vector3 position,bool track,Vector3 origin)
    {
        Title=title;Instructions=instructions;Area=area;Position=position;Track=track;
        Distance=Vector2.Distance(new Vector2(origin.x,origin.z),new Vector2(position.x,position.z));
    }
    public string Destination => Area + (Track ? " · " + Mathf.CeilToInt(Distance) + " m" : "");
    public string HudText => "<size=12><color=#AFBFC9>"+Destination+"</color></size>\n<size=19><b>"+Title+"</b></size>\n<size=15>"+Instructions+"</size>";

    public static ScrapObjectiveGuidance Resolve(ScrapWorkshopStory story,string title,string instructions,Vector3 destination)
    {
        if(!cachedPlayer)cachedPlayer=Object.FindAnyObjectByType<ScrapFirstPersonPlayer>();
        var player=cachedPlayer;
        var origin=player?player.transform.position:story.transform.position;
        var robot=player?player.GetComponent<ScrapRobotProgression>():null;
        var modules=player?player.GetComponent<ScrapRobotModules>():null;
        var step=story.CurrentStep;
        string area=AreaFor(step);bool track=true;
        // A locked arena takes precedence without moving or overwriting the saved story step.
        var encounter=Object.FindObjectsByType<ScrapZoneBossEncounter>().FirstOrDefault(e=>e.BlocksExit);
        if(!encounter && step==ScrapWorkshopStory.Step.CoreRestart)
            encounter=Object.FindObjectsByType<ScrapZoneBossEncounter>().FirstOrDefault(e=>e.gameObject.scene.name=="Zone04_NucleoEnergetico"&&!e.Cleared);
        if(encounter&&encounter.boss)
        {
            if(robot&&!robot.Equipped.Any(a=>(int)a>=5&&(int)a<=8))
                return new ScrapObjectiveGuidance("EQUIPA UN ARMA","I / TAB · Usa un espacio de habilidad.\nNecesitas un arma para vencer al custodio.","EQUIPAMIENTO DEL ROBOT",origin,false,origin);
            return new ScrapObjectiveGuidance("NEUTRALIZA AL CUSTODIO",encounter.title+"\nEsquiva sus avisos y ataca durante la pausa.",ZoneFor(encounter.gameObject.scene.name),encounter.boss.transform.position,true,origin);
        }

        switch(step)
        {
            case ScrapWorkshopStory.Step.Contact:
            case ScrapWorkshopStory.Step.Return:
                track=story.brida!=null;break;
            case ScrapWorkshopStory.Step.Light:
                if(modules&&modules.Owned)
                {
                    track=false;area="EQUIPAMIENTO DEL ROBOT";
                    title=modules.Equipped?"PRUEBA LA LINTERNA":"EQUIPA LA LINTERNA";
                    instructions=modules.Equipped?"Cierra los paneles y pulsa F.\nLa luz utiliza la batería del robot.":"I / TAB · Selecciona la linterna.\nEquípala en uno de tus dos espacios.";
                }
                break;
            case ScrapWorkshopStory.Step.Weapon:
                if(robot&&robot.Inventory.Any(x=>x.item&&x.count>0&&x.item.kind==ScrapItemKind.Ability&&(int)x.item.ability>=5&&(int)x.item.ability<=8))
                {
                    title="EQUIPA TU ARMA";area="EQUIPAMIENTO DEL ROBOT";track=false;
                    instructions="I / TAB · Selecciona un arma.\nUsa uno de tus dos espacios de habilidad.";
                }
                else if(!story.firstWeapon||!story.firstWeapon.gameObject.activeInHierarchy)
                {
                    var cache=ScrapLostLoot.Active.Where(x=>x&&x.Quantity>0&&x.Contents.Any(c=>c.item&&c.item.kind==ScrapItemKind.Ability&&(int)c.item.ability>=5&&(int)c.item.ability<=8))
                        .OrderBy(x=>(x.transform.position-origin).sqrMagnitude).FirstOrDefault();
                    track=cache!=null;
                    if(cache){destination=cache.transform.position;title="RECUPERA TU ARMA";instructions="E · Recupera el botín marcado.\nDespués equipa el arma desde I / TAB.";}
                }
                break;
            case ScrapWorkshopStory.Step.Plate:
                if(story.crate&&story.plate&&Vector3.Distance(origin,story.crate.position)<3.5f)
                {
                    destination=story.plate.position;title="LLEVA LA CAJA A LA PLACA";
                    instructions="Empuja la caja hacia el marcador.\nMantén R junto a ella para recolocarla.";
                }
                break;
            case ScrapWorkshopStory.Step.Threat:
                area="EXTERIOR / SALIDA DEL TALLER";break;
            case ScrapWorkshopStory.Step.Loot:
            {
                area="EXTERIOR / PIEZAS RECUPERABLES";
                var loot=ScrapLostLoot.Active.Where(x=>x&&x.IsReward&&x.Quantity>0&&x.SourceId==story.missionEnemyId)
                    .OrderBy(x=>(x.transform.position-origin).sqrMagnitude).FirstOrDefault();
                track=loot!=null;if(loot)destination=loot.transform.position;
                instructions="E · Recoge las piezas luminosas.\nSon componentes para mejorar el robot.";
                break;
            }
            case ScrapWorkshopStory.Step.Install:
                area="INVENTARIO DEL ROBOT";track=false;
                if(robot&&!robot.Inventory.Any(x=>x.item&&x.count>0&&x.item.kind!=ScrapItemKind.Ability))
                {
                    var loot=ScrapLostLoot.Active.Where(x=>x&&x.Quantity>0&&x.Contents.Any(c=>c.item&&c.item.kind!=ScrapItemKind.Ability))
                        .OrderBy(x=>(x.transform.position-origin).sqrMagnitude).FirstOrDefault();
                    if(loot){destination=loot.transform.position;track=true;area="RECUPERA TUS COMPONENTES";}
                    title="NECESITAS UNA PIEZA DE MEJORA";
                    instructions="Recoge componentes o recupera tu botín.\nDespués abre I para intentar una instalación.";
                }
                break;
            case ScrapWorkshopStory.Step.AssemblyPower:
            {
                string id;string action;
                if(story.CircuitActive(0)){id="assembly_circuit_A";action="Desactiva A · Prensa (3 U).";}
                else if(!story.CircuitActive(1)){id="assembly_circuit_B";action="Activa B · Transporte (2 U).";}
                else if(!story.CircuitActive(2)){id="assembly_circuit_C";action="Activa C · Seguridad (1 U).";}
                else{id="assembly_confirm";action="Confirma la distribución en el tablero.";}
                destination=story.AssemblyPosition(id,destination);
                instructions="E · "+action+"\nReserva: 3 U · Carga actual: "+story.CircuitLoad+" U";
                break;
            }
            case ScrapWorkshopStory.Step.RecyclingRelays:
            {
                Vector3 a=story.AssemblyPosition("recycling_relay_A",destination),b=story.AssemblyPosition("recycling_relay_B",destination);
                bool chooseA=!story.RelayActive(0)&&(story.RelayActive(1)||(a-origin).sqrMagnitude<=(b-origin).sqrMagnitude);
                destination=chooseA?a:b;
                int count=(story.RelayActive(0)?1:0)+(story.RelayActive(1)?1:0);
                instructions="E · Conecta el relé "+(chooseA?"A":"B")+" marcado.\nRelés conectados: "+count+" / 2";
                break;
            }
            case ScrapWorkshopStory.Step.CoreCooling:
                if(ScrapCorePuzzle.Active)
                {
                    var puzzle=ScrapCorePuzzle.Active;
                    if(puzzle.LoadReady)
                    {
                        destination=story.AssemblyPosition("core_cooling",destination);
                        title="CONFIRMA LA REFRIGERACIÓN";
                        instructions="La placa ya tiene carga.\nE · Confirma en el control junto a ella.";
                    }
                    else if(puzzle.crate&&puzzle.plate&&Vector3.Distance(origin,puzzle.crate.transform.position)<3.5f)
                    {destination=puzzle.plate.transform.position;instructions="Empuja la caja hacia la placa oeste.\nEspera el testigo verde antes de confirmar.";}
                }
                break;
            case ScrapWorkshopStory.Step.CoreSequence:
                instructions="E · Activa "+(story.CoreSequenceProgress==0?"A · Refrigeración":story.CoreSequenceProgress==1?"C · Estabilización":"B · Distribución")+".\nSecuencia: "+story.CoreSequenceProgress+" / 3 · J · Procedimiento";
                break;
            case ScrapWorkshopStory.Step.StoryComplete:
                track=false;area="EXPLORACIÓN LIBRE";
                instructions="M · Mapa / J · Registros de la historia.\nBRIDA sigue disponible en el Taller.";
                break;
        }
        return new ScrapObjectiveGuidance(title,instructions,area,destination,track,origin);
    }
    private static string AreaFor(ScrapWorkshopStory.Step step)
    {
        if(step<=ScrapWorkshopStory.Step.FinalRecord)return "01 / TALLER";
        if(step<=ScrapWorkshopStory.Step.AssemblyDiagnostic)return "02 / ENSAMBLAJE";
        if(step<=ScrapWorkshopStory.Step.RecyclingRecord)return "03 / RECICLAJE";
        return "04 / NÚCLEO";
    }
    private static string ZoneFor(string scene)=>scene=="Zone02_Ensamblaje"?"02 / ENSAMBLAJE":scene=="Zone03_Reciclaje"?"03 / RECICLAJE":"04 / NÚCLEO";
}
