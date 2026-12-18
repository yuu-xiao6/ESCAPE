using UnityEngine;

// Short procedural cues shared by every guard. Pan and volume are relative to the listener.
public sealed class EstateSounds
{
    public enum Cue { Call, Answer, Step, Motor }
    readonly AudioClip[] clips=new AudioClip[4];
    readonly EscapeRules rules;
    public EstateSounds(EscapeRules owner){
        rules=owner;
        var random=new System.Random(32);
        for(int i=0;i<clips.Length;i++){
            const int rate=22050;
            var samples=new float[(int)(rate*(i==2?.14f:i==3?1f:.48f))];
            for(int j=0;j<samples.Length;j++){
                float t=(float)j/rate,phase=t*2*Mathf.PI;
                float noise=(float)random.NextDouble()*2-1;
                if(i==2)samples[j]=(.6f*Mathf.Sin(96*phase)+noise*.25f)*Mathf.Exp(-31*t);
                else if(i==3)samples[j]=.25f*Mathf.Sin(71*phase)+.12f*Mathf.Sin(144*phase)+noise*.035f;
                else{
                    float tone=i==0?(t<.22f?660:980):(t<.22f?880:530);
                    float env=Mathf.Clamp01(Mathf.Min(t,.48f-t)*23);
                    samples[j]=env*(noise*.085f+(t%.22f<.135f?.36f*Mathf.Sin(tone*phase):0));
                }
            }
            clips[i]=AudioClip.Create("Estate "+(Cue)i,samples.Length,1,rate,false);
            clips[i].SetData(samples,0);
        }
    }
    public void Play(AudioSource source,Cue cue,Vector2 position){
        if(!source||!rules.run)return;
        var d=position-(Vector2)rules.run.transform.position;
        float volume=rules.volume*Mathf.Clamp01(1-d.magnitude/rules.hearingDistance);
        if(volume<=0)return;
        source.panStereo=Mathf.Clamp(d.x/12,-.85f,.85f);
        source.PlayOneShot(clips[(int)cue],volume);
    }
    public void Dispose(){foreach(var clip in clips)Object.Destroy(clip);}
}
