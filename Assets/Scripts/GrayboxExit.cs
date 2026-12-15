using UnityEngine;
public class GrayboxExit : MonoBehaviour
{
    public bool Escaped {get;private set;}
    void OnTriggerEnter2D(Collider2D other){
        var p=other.GetComponentInParent<PlayerHealth>();
        if(!p||Escaped)return;
        var travel=p.GetComponent<GrayboxTraversal>();
        if(!travel||travel.OnStairs||p.IsDown||p.IsDead||!p.GetComponent<PlayerController>().enabled){
            Debug.Log("[Graybox] Exit rejected: player unavailable");return;
        }
        Escaped=true;Debug.Log("[Graybox] Escaped via B1 alley");
    }
}
