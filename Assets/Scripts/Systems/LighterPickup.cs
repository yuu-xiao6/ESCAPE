using UnityEngine;

/// <summary>
/// Pickup for the player's lighter. Works by distance; no trigger or tag
/// is required. The prompt and visual are optional child objects.
/// </summary>
[DisallowMultipleComponent]
public class LighterPickup : MonoBehaviour, IInteractable
{
    public float pickupRadius = 1.5f;
    public GameObject prompt;
    public GameObject visual;

    private bool acquired;
    private bool promptVisible;

    private void Awake()
    {
        if (prompt != null && prompt != gameObject)
            prompt.SetActive(false);
    }

    private void OnEnable()
    {
        ShowPrompt(false);
        InteractionManager.Register(this);
    }

    private void OnDisable()
    {
        InteractionManager.Unregister(this);
        ShowPrompt(false);
    }

    public string InteractionName
    {
        get { return "\u6253\u706B\u673A"; }
    }

    public string InteractionAction
    {
        get { return "\u62FE\u53D6"; }
    }

    public Vector2 InteractionPosition
    {
        get { return transform.position; }
    }

    public float InteractionRange
    {
        get { return Mathf.Max(0.01f, pickupRadius); }
    }

    public bool IsInteractionEligible
    {
        get
        {
            if (acquired || !isActiveAndEnabled)
                return false;

            Lighter lighter = GetPlayerLighter();

            return lighter != null && lighter.CanAcquire();
        }
    }

    public bool TryInteract()
    {
        if (acquired || !isActiveAndEnabled)
            return false;

        Lighter lighter = GetPlayerLighter();

        if (lighter == null || !lighter.CanAcquire())
            return false;

        if (!lighter.TryAcquire())
            return false;

        acquired = true;
        Debug.Log("[Interaction] Lighter picked up");
        ShowPrompt(false);

        if (visual != null && visual != gameObject)
            visual.SetActive(false);

        gameObject.SetActive(false);
        return true;
    }

    private Lighter GetPlayerLighter()
    {
        InteractionManager manager = InteractionManager.Instance;
        return manager != null ? manager.PlayerLighter : null;
    }

    private void ShowPrompt(bool show)
    {
        if (prompt == null || prompt == gameObject)
            return;

        if (promptVisible == show && prompt.activeSelf == show)
            return;

        promptVisible = show;
        prompt.SetActive(show);
    }
}
