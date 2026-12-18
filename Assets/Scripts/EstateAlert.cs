using UnityEngine;
using System.Collections.Generic;

public sealed class EstateAlert
{
    readonly EscapeRules rules;
    readonly EnemySpawner[] points;
    readonly Queue<EstateRoutes.Step> path=new Queue<EstateRoutes.Step>();
    readonly AudioSource radio;
    float since=-1,lastContact=-100,lastReport=-100,nextCall,nextBroadcast;
    Vector2 report;
    bool requested;
    public EstateAlert(EscapeRules owner){
        rules=owner;points=Object.FindObjectsOfType<EnemySpawner>();
        radio=owner.gameObject.AddComponent<AudioSource>();
    }
    public void Heard(){
        if(rules.AlertLevel==0)rules.SetLevel(1);
        lastReport=Time.time;
    }
    public void Confirm(EnemyDetection spotter,Vector2 seen){
        float now=Time.time;
        if(now-lastContact>rules.confirmGrace){since=now;requested=false;}
        lastContact=lastReport=now;report=seen;
        if(rules.AlertLevel==0)rules.SetLevel(1);
        if(now<nextBroadcast)return;
        nextBroadcast=now+rules.broadcastCooldown;
        int helpers=0;
        foreach(var g in rules.guards){
            if(!g||g==spotter||Vector2.Distance(g.transform.position,spotter.transform.position)>rules.radioRadius)continue;
            g.Assist(seen);helpers++;
        }
        rules.sounds.Play(radio,EstateSounds.Cue.Call,spotter.transform.position);
        Debug.Log("[Alarm] Contact "+spotter.name+" notified "+helpers+" last seen "+seen);
        if(helpers+1>=rules.groupThreshold)rules.SetLevel(2);
    }
    public void Tick(){
        float now=Time.time;
        if(rules.AlertLevel==0)return;
        if(now-lastReport>rules.calmAfter){rules.SetLevel(0);return;}
        if(now-lastContact>rules.standDownAfter&&rules.AlertLevel==2)rules.SetLevel(1);
        if(now-lastContact>rules.confirmGrace)return;
        if(now-since>=rules.confirmTime)rules.SetLevel(2);
        if(rules.AlertLevel!=2||requested||now<nextCall||!rules.routesReady)return;
        requested=true;
        EnemySpawner best=null;
        float score=rules.radioRadius;
        foreach(var p in points){
            if(!p||!p.Rescue||!p.Available||!p.Safe())continue;
            float d=Vector2.Distance(report,p.transform.position);
            if(d>score||!rules.routes.Plan(p.transform.position,report,path))continue;
            best=p;score=d;
        }
        if(!best){
            Debug.Log("[Alarm] No safe reachable radio entrance");return;
        }
        float eta=Random.Range(rules.minDelay,Mathf.Max(rules.minDelay,rules.maxDelay));
        int count=Random.Range(rules.minSupport,Mathf.Max(rules.minSupport,rules.maxSupport)+1);
        if(!best.Queue(count,Mathf.Max(0,eta-(now-since))+best.delay,report))return;
        nextCall=now+rules.callCooldown;
        rules.sounds.Play(radio,EstateSounds.Cue.Answer,best.transform.position);
        Debug.Log($"[Alarm] Radio response {best.name} x{count} ETA={eta:F1}");
    }
}
