using UnityEngine;
using System.Linq;
using System.Collections;
using O=UnityEngine.Object;

public static partial class EscapeChecks
{
    static IEnumerator Compat(){
        EmptyLevel();
        var r=EscapeRules.Current;
        var walk=actor.GetComponent<PlayerController>();
        var attack=actor.GetComponent<PlayerAttack>();
        var points=O.FindObjectsOfType<EstatePoint>();
        var hide=points.First(p=>p.kind==EstatePoint.Kind.Hide&&Vector2.Distance(p.transform.position,body.position)<1.24f);
        Check(hide.TryInteract()&&actor.Hidden,"hide");
        guard.gameObject.SetActive(true);guard.bulletPrefab=null;guard.hearNoise=false;
        Place(guard.GetComponent<Rigidbody2D>(),1.8f,30.77f);
        Check(!guard.HasLineOfSightToPlayer(),"hidden from patrol");
        guard.GetComponent<EnemyPatrol>().BeginSearch(body.position);
        yield return new WaitForSeconds(.2f);
        Check(!actor.Hidden,"local search discovers hiding spot");
        Quiet();
        yield return new WaitForSeconds(.5f);
        typeof(PlayerController).GetMethod("TryJump",Flags).Invoke(walk,null);
        yield return new WaitForSeconds(.18f);
        Check(body.position.y>31.25f,"ground jump "+body.position);
        Place(body,34.95f,24.77f);yield return new WaitForSeconds(.4f);
        var window=O.FindObjectsOfType<EstateWindow>().First(w=>Vector2.Distance(w.transform.position,new Vector2(36,24))<.1f);
        Check(window.TryInteract()&&window.Open,"open window");
        Check(window.TryInteract()&&body.position.x>36,"vault "+body.position);
        Place(body,38,24.77f);yield return new WaitForSeconds(.5f);
        var ac=points.First(p=>p.kind==EstatePoint.Kind.AC&&Vector2.Distance(p.transform.position,body.position)<.45f);
        Check(actor.Enter(ac,true),"AC");
        yield return new WaitForSeconds(1.6f);
        Check(Mathf.Abs(body.position.y-18.77f)<.15f,"AC descent");
        Place(body,42,26.35f);yield return new WaitForSeconds(.36f);
        Check(actor.Riding,"line catch");
        float stop=Time.time+.6f;
        while(Time.time<stop){typeof(EstateMover).GetField("slideInput",Flags).SetValue(actor,1f);yield return null;}
        Check(body.position.x>43,"slide "+body.position);actor.Release(true);
        Check(body.velocity.y>0,"line jump");
        Place(body,28.8f,30.77f);yield return new WaitForSeconds(.5f);
        var crate=O.FindObjectsOfType<WoodCrate>().First(c=>c.name=="WoodCrate");
        r.run.Take(false);
        Debug.Log("[CHECK] crate "+crate.transform.position+" actor "+body.position+" mask="+attack.destructibleLayers.value+
            " hits="+string.Join(",",Physics2D.OverlapCircleAll(body.position+Vector2.right,1.05f).Select(c=>c.name)));
        var swing=typeof(PlayerAttack).GetMethod("Attack",Flags);
        for(int i=0;i<3&&crate;i++){swing.Invoke(attack,null);yield return new WaitForSeconds(.45f);}
        Check(!crate||!crate.gameObject.activeSelf,"knife breaks crate");
        Place(body,13,30.77f);yield return new WaitForSeconds(.4f);
        Check(WeaponPickup.Spawn(body.position,Vector2.zero,null),"weapon drop");
        yield return new WaitForSeconds(.8f);
        var pickup=O.FindObjectsOfType<WeaponPickup>().First(t=>Vector2.Distance(body.position,t.transform.position)<1.6f);
        Check(pickup.TryInteract(),"pickup");
        var weapon=actor.GetComponentInChildren<PlayerWeapon>();
        var d=r.doors.First(t=>Vector2.Distance(t.InteractionPosition,new Vector2(28,31))<.1f);
        var panel=d.barrier.GetComponent<TerrainBlock>();
        Check(weapon.Fire(),"shoot");
        yield return new WaitForSeconds(.6f);
        Check(panel&&panel.Damaged&&!panel.Broken,"projectile stops on door");
        Check(weapon.Fire(),"second shot");yield return new WaitForSeconds(.6f);
        Check(panel.Broken&&!d.barrier.enabled&&!d.TryInteract(),"permanent passage");
        var can=O.FindObjectOfType<GasCanister>();var room=can.gasRoom;
        Check(can.TryInteract()&&can.IsLeaking&&room.LeakSourceCount==1,"open valve");
        yield return new WaitForSeconds(.4f);
        Check(room.gasLevel>0&&can.TryInteract()&&!can.IsLeaking,"leak and close");
        room.gasLevel=room.ignitionThreshold;
        int rev=TerrainBlock.Revision;
        Check(ExplosionSystem.TryIgniteGas(room.RoomBounds.center)&&TerrainBlock.Revision>rev&&room.gasLevel==0,"gas terrain integration");
        Place(body,15,12.77f);yield return new WaitForSeconds(.3f);
        guard.gameObject.SetActive(true);
        Place(guard.GetComponent<Rigidbody2D>(),18,12.77f);guard.GetComponent<EnemyPatrol>().Face(-1);
        var shot=O.Instantiate(r.template.bulletPrefab,new Vector3(17,12.77f),Quaternion.identity).GetComponent<EnemyBullet>();
        shot.bulletSpeed=175;shot.Initialize(Vector2.left,guard.transform);
        yield return new WaitForSeconds(.18f);
        Check(actor.GetComponent<PlayerHealth>().IsDown,"high speed player hit");
        stop=Time.realtimeSinceStartup+5;
        while(r.run.Result==null&&Time.realtimeSinceStartup<stop)yield return null;
        Check(guard.Captured&&r.run.Result!=null,"capture ending "+r.run.Result);
    }
}
