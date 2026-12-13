using UnityEngine;

public class GasCanister : MonoBehaviour, IInteractable
{
    [Header("交互设置")]
    public Transform player;
    public float interactRange = 1.5f;

    [Header("房间设置")]
    public GasRoom gasRoom;

    private bool isLeaking = false;

    public bool IsLeaking { get { return isLeaking; } }

    public string InteractionName
    {
        get { return "\u7164\u6C14\u7F50"; }
    }

    public string InteractionAction
    {
        get
        {
            return isLeaking
                ? "\u5173\u95ED\u9600\u95E8"
                : "\u6253\u5F00\u9600\u95E8";
        }
    }

    public Vector2 InteractionPosition
    {
        get { return transform.position; }
    }

    public float InteractionRange
    {
        get { return Mathf.Max(0.01f, interactRange); }
    }

    public bool IsInteractionEligible
    {
        get
        {
            if (!isActiveAndEnabled || gasRoom == null || player == null)
                return false;

            InteractionManager manager = InteractionManager.Instance;
            return manager == null || manager.PlayerTransform == player;
        }
    }

    // 玩家靠近并按下 E
    public bool TryInteract()
    {
        if (!isActiveAndEnabled || gasRoom == null)
            return false;

        ToggleLeak();
        return true;
    }

    public void ToggleLeak()
    {
        if (gasRoom == null || !isActiveAndEnabled) return;
        isLeaking = !isLeaking;

        if (isLeaking)
        {
            gasRoom.StartLeak(gameObject);

            NoiseSystem.EmitInteraction(
                transform.position,
                gameObject
            );

            Debug.Log("[Interaction] 煤气罐阀门已打开！");
        }
        else
        {
            gasRoom.StopLeak(gameObject);

            NoiseSystem.EmitInteraction(
                transform.position,
                gameObject
            );

            Debug.Log("[Interaction] 煤气罐阀门已关闭！");
        }
    }

    public void Interact()
    {
        ToggleLeak();
    }

    public void ForceClose()
    {
        ForceClose(true);
    }

    public void ForceClose(bool notifyRoom)
    {
        if (!isLeaking)
            return;

        isLeaking = false;

        if (notifyRoom && gasRoom != null)
            gasRoom.StopLeak(gameObject);
    }

    private void OnEnable()
    {
        InteractionManager.Register(this);
    }

    private void OnDisable()
    {
        InteractionManager.Unregister(this);
        ForceClose(true);
    }
}