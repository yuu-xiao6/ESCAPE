using UnityEngine;
public sealed class EscapeClue:MonoBehaviour,IInteractable {
    public EscapeRun run;
    public bool letter;
    public string InteractionName=>letter?"字条":"小刀";
    public string InteractionAction=>letter?"阅读":"拾取";
    public Vector2 InteractionPosition=>transform.position;
    public float InteractionRange=>1.25f;
    public bool IsInteractionEligible=>isActiveAndEnabled&&run&&run.Result==null&&run.GetComponent<EstateMover>().Available;
    void OnEnable()=>InteractionManager.Register(this);
    void OnDisable()=>InteractionManager.Unregister(this);
    public bool TryInteract(){
        if(!IsInteractionEligible||Vector2.Distance(run.transform.position,InteractionPosition)>InteractionRange)return false;
        run.Take(letter);gameObject.SetActive(false);return true;
    }
}
