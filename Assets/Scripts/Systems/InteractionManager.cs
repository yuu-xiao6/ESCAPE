using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class InteractionManager : MonoBehaviour
{
    private const float RefreshInterval = 0.1f;

    private static readonly List<IInteractable> registry =
        new List<IInteractable>(16);

    private static int registryVersion;
    private static InteractionManager instance;

    private readonly List<IInteractable> candidates =
        new List<IInteractable>(16);

    private PlayerHealth playerHealth;
    private Lighter playerLighter;
    private InteractionPromptUI promptUI;

    private IInteractable selected;
    private bool manualSelection;
    private int lastSeenRegistryVersion = int.MinValue;
    private float nextRefreshTime;
    private int promptTargetId;
    private string promptName;
    private string promptAction;
    private bool promptShown;

    public static InteractionManager Instance
    {
        get { return instance; }
    }

    public static int RegistryVersion
    {
        get { return registryVersion; }
    }

    public PlayerHealth Player
    {
        get { return playerHealth; }
    }

    public Transform PlayerTransform
    {
        get
        {
            if (playerHealth != null)
                return playerHealth.transform;

            return transform;
        }
    }

    public Lighter PlayerLighter
    {
        get
        {
            if (playerLighter == null)
                playerLighter = GetComponent<Lighter>();

            return playerLighter;
        }
    }

    public static void Register(IInteractable interactable)
    {
        if (interactable == null)
            return;

        UnityEngine.Object unityObject = interactable as UnityEngine.Object;

        if (unityObject == null)
            return;

        if (Contains(interactable))
            return;

        registry.Add(interactable);
        registryVersion++;

        if (instance == null)
            EnsurePlayerManager();
    }

    public static void Unregister(IInteractable interactable)
    {
        if (interactable == null)
            return;

        bool removed = false;

        for (int i = registry.Count - 1; i >= 0; i--)
        {
            if (Same(registry[i], interactable))
            {
                registry.RemoveAt(i);
                removed = true;
            }
        }

        if (removed)
            registryVersion++;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSubsystem()
    {
        registry.Clear();
        registryVersion++;
        instance = null;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        EnsurePlayerManager();
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsurePlayerManager();
    }

    private static void EnsurePlayerManager()
    {
        PlayerHealth[] players = Object.FindObjectsOfType<PlayerHealth>();

        if (players.Length == 0)
            return;

        PlayerHealth player = null;

        if (instance != null)
            player = instance.GetComponent<PlayerHealth>();

        if (player == null)
            player = players[0];

        InteractionManager[] managers =
            player.GetComponents<InteractionManager>();

        InteractionManager keep = null;

        for (int i = 0; i < managers.Length; i++)
        {
            if (managers[i] != null && managers[i] == instance)
            {
                keep = managers[i];
                break;
            }
        }

        if (keep == null)
        {
            for (int i = 0; i < managers.Length; i++)
            {
                if (managers[i] != null)
                {
                    keep = managers[i];
                    break;
                }
            }
        }

        if (keep == null)
            keep = player.gameObject.AddComponent<InteractionManager>();

        if (!keep.enabled)
            keep.enabled = true;

        for (int i = 0; i < managers.Length; i++)
        {
            InteractionManager manager = managers[i];

            if (manager != null && manager != keep && manager.enabled)
            {
                Debug.Log(
                    "[Interaction] duplicate manager disabled on " +
                    manager.name
                );

                manager.enabled = false;
            }
        }
    }

    private void OnEnable()
    {
        if (instance != null && instance != this)
        {
            Debug.Log(
                "[Interaction] duplicate manager disabled on " + name
            );

            enabled = false;
            return;
        }

        playerHealth = GetComponent<PlayerHealth>();

        if (playerHealth == null)
        {
            Debug.Log(
                "[Interaction] manager disabled: PlayerHealth missing on " +
                name
            );

            enabled = false;
            return;
        }

        instance = this;
        playerLighter = GetComponent<Lighter>();
        promptUI = InteractionPromptUI.Ensure();
        selected = null;
        manualSelection = false;
        lastSeenRegistryVersion = int.MinValue;
        nextRefreshTime = 0f;
        promptShown = false;
        promptName = null;
        promptAction = null;
        promptTargetId = 0;

        Debug.Log("[Interaction] manager bound to player " + playerHealth.name);

        RefreshSelection();
    }

    private void OnDisable()
    {
        if (instance != this)
            return;

        instance = null;
        selected = null;
        manualSelection = false;
        promptShown = false;

        if (promptUI != null)
            promptUI.Hide();

        promptUI = null;
    }

    private void LateUpdate()
    {
        if (instance != this)
            return;

        if (playerHealth == null)
        {
            ClearSelection();
            HidePrompt();
            return;
        }

        if (IsInputBlocked())
        {
            HidePrompt();
            return;
        }

        bool selectionLost = false;

        if (selected != null && !IsTargetUsable(selected, out _))
        {
            selectionLost = true;
            ClearSelection();
            RefreshSelection();
        }
        else if (registryVersion != lastSeenRegistryVersion ||
                 Time.unscaledTime >= nextRefreshTime)
        {
            RefreshSelection();
        }

        HandleNavigation();

        bool ePressed =
            Input.GetKeyDown(KeyCode.E) &&
            !Input.GetKeyDown(KeyCode.F) &&
            !Input.GetKeyDown(KeyCode.G);

        if (ePressed && !selectionLost)
        {
            if (selected != null)
            {
                if (!IsTargetUsable(selected, out _))
                {
                    ClearSelection();
                    RefreshSelection();
                }
                else
                {
                    string description = Describe(selected);
                    bool success = selected.TryInteract();

                    if (!success)
                    {
                        Debug.Log(
                            "[Interaction] action failed: " + description
                        );
                    }

                    RefreshSelection();
                }
            }
        }
        else if (ePressed && selectionLost)
        {
            Debug.Log("[Interaction] action skipped: target lost");
        }

        UpdatePrompt();
    }

    private void RefreshSelection()
    {
        nextRefreshTime = Time.unscaledTime + RefreshInterval;
        BuildCandidates();
        lastSeenRegistryVersion = registryVersion;

        if (selected != null && !IsTargetUsable(selected, out _))
            ClearSelection();

        if (selected != null && manualSelection)
        {
            if (IndexOf(candidates, selected) >= 0)
                return;

            manualSelection = false;
        }

        IInteractable nearest = FindNearest(selected);

        if (!Same(nearest, selected))
            SetSelected(nearest, false);
    }

    private void BuildCandidates()
    {
        PruneRegistry();
        candidates.Clear();

        for (int i = 0; i < registry.Count; i++)
        {
            IInteractable interactable = registry[i];

            if (IsTargetUsable(interactable, out _))
                candidates.Add(interactable);
        }
    }

    private IInteractable FindNearest(IInteractable preferred)
    {
        IInteractable best = null;
        float bestDistance = float.PositiveInfinity;
        bool hasPreferred =
            preferred != null && IsTargetUsable(preferred, out _);

        if (hasPreferred)
        {
            best = preferred;
            bestDistance = SqrDistance(preferred);
        }

        for (int i = 0; i < candidates.Count; i++)
        {
            IInteractable candidate = candidates[i];

            if (Same(candidate, best))
                continue;

            float distance = SqrDistance(candidate);

            if (distance < bestDistance - 0.000001f)
            {
                best = candidate;
                bestDistance = distance;
            }
            else if (!hasPreferred &&
                     best != null &&
                     distance <= bestDistance + 0.000001f &&
                     GetInstanceId(candidate) < GetInstanceId(best))
            {
                best = candidate;
                bestDistance = distance;
            }
        }

        return best;
    }

    private void HandleNavigation()
    {
        int direction = 0;
        bool keyboardPressed = false;

        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            direction--;
            keyboardPressed = true;
        }

        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            direction++;
            keyboardPressed = true;
        }

        if (!keyboardPressed)
        {
            float scroll = Input.mouseScrollDelta.y;

            if (scroll > 0.01f)
                direction--;
            else if (scroll < -0.01f)
                direction++;
        }

        if (direction == 0)
            return;

        direction = direction < 0 ? -1 : 1;
        BuildCandidates();

        if (candidates.Count < 2)
            return;

        int index = IndexOf(candidates, selected);

        if (direction < 0)
        {
            index = index <= 0
                ? candidates.Count - 1
                : index - 1;
        }
        else
        {
            index = index < 0 || index >= candidates.Count - 1
                ? 0
                : index + 1;
        }

        SetSelected(candidates[index], true);
    }

    private void UpdatePrompt()
    {
        if (selected == null)
        {
            HidePrompt();
            return;
        }

        if (!IsTargetUsable(selected, out _))
        {
            ClearSelection();
            RefreshSelection();

            if (selected == null)
            {
                HidePrompt();
                return;
            }
        }

        if (promptUI == null)
            promptShown = false;

        UnityEngine.Object unityObject = selected as UnityEngine.Object;
        int targetId = unityObject != null ? unityObject.GetInstanceID() : 0;
        string itemName = BuildPromptItemName(selected);
        string itemAction = selected.InteractionAction;

        if (promptShown &&
            promptTargetId == targetId &&
            promptName == itemName &&
            promptAction == itemAction)
        {
            return;
        }

        promptTargetId = targetId;
        promptName = itemName;
        promptAction = itemAction;

        if (promptUI == null)
            promptUI = InteractionPromptUI.Ensure();

        if (promptUI == null)
            return;

        Component component = selected as Component;

        promptUI.Show(
            component != null ? component.transform : null,
            itemName,
            itemAction
        );

        promptShown = true;
    }

    private string BuildPromptItemName(IInteractable interactable)
    {
        string itemName = interactable.InteractionName;
        int count = candidates.Count;
        int index = IndexOf(candidates, interactable);

        if (count < 2 || index < 0)
            return itemName;

        return itemName +
               " (" + (index + 1) + "/" + count + ")" +
               " \u6EDA\u8F6E/\u2191\u2193 \u5207\u6362";
    }

    private void HidePrompt()
    {
        if (!promptShown)
            return;

        promptShown = false;

        if (promptUI != null)
            promptUI.Hide();
    }

    private void SetSelected(IInteractable interactable, bool manual)
    {
        bool changed = !Same(selected, interactable);

        if (interactable == null)
            manual = false;

        if (!changed && manualSelection == manual)
            return;

        selected = interactable;
        manualSelection = manual;

        if (!changed)
            return;

        if (selected == null)
        {
            Debug.Log("[Interaction] selection cleared");
        }
        else
        {
            Debug.Log(
                "[Interaction] selection changed: " + Describe(selected)
            );
        }
    }

    private void ClearSelection()
    {
        SetSelected(null, false);
    }

    private bool IsTargetUsable(
        IInteractable interactable,
        out string reason)
    {
        reason = null;

        if (interactable == null)
        {
            reason = "null";
            return false;
        }

        UnityEngine.Object unityObject = interactable as UnityEngine.Object;

        if (unityObject == null)
        {
            reason = "destroyed";
            return false;
        }

        Behaviour behaviour = unityObject as Behaviour;

        if (behaviour != null &&
            (!behaviour.isActiveAndEnabled ||
             !behaviour.gameObject.activeInHierarchy))
        {
            reason = "disabled";
            return false;
        }

        if (playerHealth && playerHealth.TryGetComponent<EstateMover>(out var mover) &&
            mover.active && (!mover.Hidden || !ReferenceEquals(interactable, mover.active)))
        {
            reason = "occupied";
            return false;
        }
        if (!interactable.IsInteractionEligible)
        {
            reason = "ineligible";
            return false;
        }

        float range = Mathf.Max(0.01f, interactable.InteractionRange);
        float distance = SqrDistance(interactable);

        if (distance > range * range)
        {
            reason = "out of range";
            return false;
        }

        return true;
    }

    private float SqrDistance(IInteractable interactable)
    {
        Vector2 position = interactable.InteractionPosition;
        Vector2 playerPosition = PlayerTransform.position;

        return (position - playerPosition).sqrMagnitude;
    }

    private static int GetInstanceId(IInteractable interactable)
    {
        UnityEngine.Object unityObject = interactable as UnityEngine.Object;

        if (unityObject == null)
            return int.MaxValue;

        return unityObject.GetInstanceID();
    }

    private static bool IsInputBlocked()
    {
        if (Time.timeScale <= 0f)
            return true;

        EventSystem eventSystem = EventSystem.current;

        if (eventSystem == null || !eventSystem.isActiveAndEnabled)
            return false;

        GameObject current = eventSystem.currentSelectedGameObject;

        if (current == null || !current.activeInHierarchy)
            return false;

        Selectable selectable = current.GetComponentInParent<Selectable>();

        return selectable == null ||
               (selectable.isActiveAndEnabled && selectable.interactable);
    }

    private static void PruneRegistry()
    {
        bool changed = false;

        for (int i = registry.Count - 1; i >= 0; i--)
        {
            UnityEngine.Object unityObject =
                registry[i] as UnityEngine.Object;

            if (unityObject == null)
            {
                registry.RemoveAt(i);
                changed = true;
            }
        }

        if (changed)
            registryVersion++;
    }

    private static bool Contains(IInteractable interactable)
    {
        for (int i = 0; i < registry.Count; i++)
        {
            if (Same(registry[i], interactable))
                return true;
        }

        return false;
    }

    private static int IndexOf(
        List<IInteractable> list,
        IInteractable interactable)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (Same(list[i], interactable))
                return i;
        }

        return -1;
    }

    private static bool Same(
        IInteractable first,
        IInteractable second)
    {
        if (object.ReferenceEquals(first, second))
            return true;

        UnityEngine.Object firstObject = first as UnityEngine.Object;
        UnityEngine.Object secondObject = second as UnityEngine.Object;

        return firstObject != null &&
               secondObject != null &&
               firstObject == secondObject;
    }

    private static string Describe(IInteractable interactable)
    {
        UnityEngine.Object unityObject = interactable as UnityEngine.Object;

        if (unityObject == null)
            return "destroyed";

        return unityObject.GetType().Name +
               "#" +
               unityObject.GetInstanceID();
    }
}
