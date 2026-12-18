using UnityEngine;
using System.Linq;
using System.Collections;
using O=UnityEngine.Object;

public static partial class EscapeChecks
{
    // Exercise the actual input handlers, cooldowns, physics and outcomes without repositioning actors.
    static IEnumerator Play(bool flank=false){
        var r=EscapeRules.Current;
        var run=r.run;var walk=actor.GetComponent<PlayerController>();
        var axis=typeof(PlayerController).GetField("moveInput",Flags);
        var key=typeof(GrayboxTraversal).GetMethod("ReadKeys",Flags);
        var attack=actor.GetComponent<PlayerAttack>();
        var swing=typeof(PlayerAttack).GetMethod("Attack",Flags);
        var weapon=actor.GetComponentInChildren<PlayerWeapon>();
        var clues=O.FindObjectsOfType<EscapeClue>();
        float cool=0,shot=0;
        void Act(){
            if(!attack.enabled)return;
            foreach(var door in r.doors)
                if(door&&!door.Open&&Vector2.Distance(door.InteractionPosition,body.position)<1.4f)door.TryInteract();
            if(!weapon.Equipped)
                foreach(var item in O.FindObjectsOfType<WeaponPickup>())
                    if(item.IsInteractionEligible&&Vector2.Distance(item.transform.position,body.position)<1.6f)item.TryInteract();
            bool near=false,far=false;
            Vector2 aim=Vector2.right;
            foreach(var g in r.guards){
                Vector2 d=(Vector2)g.transform.position-body.position;
                if(d.sqrMagnitude>18*18)continue;
                if(!g.HasLineOfSightToPlayer())continue;
                if(d.x>0&&d.x<2.28f&&Mathf.Abs(d.y)<.72f)near=true;
                else {far=true;aim=d.normalized;}
            }
            if(near&&Time.time>=cool){
                swing.Invoke(attack,null);cool=Time.time+attack.attackCooldown;
            }else if(far&&weapon.Equipped&&Time.time>=shot&&!weapon.Reloading){
                if(weapon.Rounds==0)weapon.Reload();else {
                    typeof(PlayerWeapon).GetField("direction",Flags).SetValue(weapon,aim);
                    weapon.Fire();
                }
                shot=Time.time+weapon.interval;
            }
        }
        IEnumerator Walk(float x){
            float end=Time.time+35;
            while(body.position.x<x-.1f&&Time.time<end&&run.Result==null){
                axis.SetValue(walk,1f);Act();yield return null;
            }
            axis.SetValue(walk,0f);
            Check((run.exit.Escaped||Mathf.Abs(body.position.x-x)<.55f),"walk "+body.position+" goal="+x+" "+run.Result);
        }
        Check(clues.First(c=>c.letter).TryInteract(),"read note");
        yield return Walk(4.85f);
        Check(clues.First(c=>!c.letter).TryInteract()&&run.Listen(),"knife and listen");
        if(flank){
            yield return Walk(28.65f);
            for(int n=0;n<2;n++){
                swing.Invoke(attack,null);
                yield return new WaitForSeconds(attack.attackCooldown+.02f);
            }
            yield return Walk(32.1f);
            Check(weapon.Equipped,"kitchen supply");
            typeof(PlayerController).GetMethod("TryJump",Flags).Invoke(walk,null);
            yield return Walk(38);
            var ac=O.FindObjectsOfType<EstatePoint>().Where(p=>p.kind==EstatePoint.Kind.AC&&Mathf.Abs(p.transform.position.x-38)<.2f).ToArray();
            for(int f=5;f>1;f--){
                float wait=Time.time+.45f;
                while(run.Result==null&&Time.time<wait)yield return null;
                Check(actor.Enter(ac.First(p=>p.floor==f),true),"AC "+f);
                while(actor.active&&run.Result==null)yield return null;
            }
        }else{
        yield return Walk(19);
        for(int i=0;i<4;i++){
            float until=Time.time+.2f;
            while(Time.time<until&&run.Result==null){Act();yield return null;}
            Check(stairs.TryInteract(),"stairs "+body.position+" "+run.Result);
            float end=Time.time+5;
            while(stairs.OnStairs&&Time.time<end&&run.Result==null){
                key.Invoke(stairs,new object[]{false,true,false,false});Act();yield return null;
            }
            Check(!stairs.OnStairs&&run.Result==null,"landed "+body.position+" "+run.Result);
            if(i<3)yield return Walk(19);
        }
        }
        yield return Walk(153);
        yield return null;
        Check(run.exit.Escaped&&run.Result!=null,"continuous win "+run.Result);
    }
}
