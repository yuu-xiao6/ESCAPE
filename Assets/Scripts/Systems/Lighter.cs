using UnityEngine;

/// <summary>
/// Public lighter API. Use() ignites a nearby gas room through its
/// threshold gate. The F key calls Use() once per key press.
/// </summary>
[DisallowMultipleComponent]
public class Lighter : MonoBehaviour
{
    public float igniteRange = 1.5f;
    public GasRoom targetRoom;
    public bool emitNoise = true;

    [Header("Throw")]
    public ThrownLighter thrownLighterPrefab;
    public float throwHorizontalImpulse = 7f;
    public float throwUpwardImpulse = 4.5f;

    public bool HasLighter { get; private set; }

    private PlayerHealth playerHealth;
    private float facingDirection = 1f;
    private int throwFrame = -1;

    private PlayerHealth Health
    {
        get
        {
            if (playerHealth == null)
                playerHealth = GetComponent<PlayerHealth>();

            return playerHealth;
        }
    }

    private bool IsAliveAndEnabled()
    {
        PlayerHealth health = Health;

        return isActiveAndEnabled &&
               health != null &&
               !health.IsDead &&
               !health.IsDown;
    }

    public bool CanAcquire()
    {
        return !HasLighter &&
               Time.frameCount > throwFrame &&
               IsAliveAndEnabled();
    }

    public bool TryAcquire()
    {
        if (!CanAcquire())
            return false;

        HasLighter = true;
        return true;
    }

    private void Update()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");

        if (Mathf.Abs(horizontal) > 0.01f)
            facingDirection = horizontal > 0f ? 1f : -1f;

        if (Input.GetKeyDown(KeyCode.F))
        {
            Debug.Log("[Lighter] 按下 F 键，尝试使用打火机。");
            Use();
        }

        if (Input.GetKeyDown(KeyCode.G))
        {
            Debug.Log("[Lighter] 按下 G 键，尝试投掷打火机。" + " HasLighter=" + HasLighter);
            TryThrow();
        }
    }

    public bool Use()
    {
        if (!HasLighter || !IsAliveAndEnabled())
        {
            if (!HasLighter)
            {
                Debug.LogWarning(
                    "[Lighter] 未持有打火机，无法使用。"
                );
            }
            else if (Health == null)
            {
                Debug.LogError(
                    "[Lighter] 已持有打火机，但缺少 PlayerHealth 组件。"
                );
            }
            else if (!isActiveAndEnabled)
            {
                Debug.LogWarning(
                    "[Lighter] 组件未启用，无法使用打火机。"
                );
            }
            else if (Health.IsDead)
            {
                Debug.LogWarning(
                    "[Lighter] 玩家已死亡，无法使用打火机。"
                );
            }
            else
            {
                Debug.LogWarning(
                    "[Lighter] 玩家已倒地，无法使用打火机。"
                );
            }

            return false;
        }

        GasRoom room = targetRoom != null
            ? GetRoomInRange(targetRoom)
            : FindRoomInRange();

        if (emitNoise)
        {
            NoiseSystem.EmitInteraction(
                transform.position,
                gameObject
            );

            NoiseSystem noiseSystem = NoiseSystem.Instance;

            if (noiseSystem != null &&
                noiseSystem.interactionRadius > 0f)
            {
                Debug.Log(
                    "[Lighter] 已发送交互声音事件，半径 " +
                    noiseSystem.interactionRadius + "。"
                );
            }
            else
            {
                Debug.LogWarning(
                    "[Lighter] 交互噪音半径为 0，声音事件未传播。"
                );
            }
        }

        if (room == null)
        {
            Debug.LogWarning(
                "[Lighter] 附近没有可点燃的煤气房。"
            );

            return false;
        }

        string roomName = room.name;
        float gasLevel = room.gasLevel;
        float ignitionThreshold = room.ignitionThreshold;
        bool meetsThreshold = gasLevel >= ignitionThreshold;

        if (meetsThreshold)
        {
            Debug.Log(
                "[Lighter] 目标煤气房：" + roomName +
                "，浓度 " + gasLevel + "%，阈值 " +
                ignitionThreshold + "%。"
            );
        }

        bool ignited = room.TryIgnite();

        if (!ignited)
        {
            if (!meetsThreshold)
            {
                Debug.LogWarning(
                    "[Lighter] 点燃失败：浓度 " + gasLevel +
                    "% 低于阈值 " + ignitionThreshold + "%。"
                );
            }
            else
            {
                Debug.LogError(
                    "[Lighter] 点燃意外失败：浓度 " + gasLevel +
                    "%，阈值 " + ignitionThreshold + "%。"
                );
            }

            return false;
        }

        if (room.ignitionExplosionRadius > 0f)
        {
            Debug.Log("[Lighter] 点燃成功，已触发爆炸。");
        }
        else
        {
            Debug.LogWarning(
                "[Lighter] 点燃成功，但爆炸半径为 0，爆炸已跳过。"
            );
        }

        return true;
    }

    public bool TryThrow()
    {
        if (!HasLighter || !IsAliveAndEnabled())
        {
            if (!HasLighter)
            {
                Debug.LogWarning(
                    "[Lighter] 未持有打火机，无法投掷。"
                );
            }
            else if (Health == null)
            {
                Debug.LogError(
                    "[Lighter] 已持有打火机，但缺少 PlayerHealth 组件。"
                );
            }
            else if (!isActiveAndEnabled)
            {
                Debug.LogWarning(
                    "[Lighter] 组件未启用，无法投掷打火机。"
                );
            }
            else if (Health.IsDead)
            {
                Debug.LogWarning(
                    "[Lighter] 玩家已死亡，无法投掷打火机。"
                );
            }
            else
            {
                Debug.LogWarning(
                    "[Lighter] 玩家已倒地，无法投掷打火机。"
                );
            }

            return false;
        }

        string rejection;

        if (!ValidateThrownLighterPrefab(out rejection))
        {
            Debug.LogWarning("[Lighter] 投掷失败：" + rejection);
            return false;
        }

        ThrownLighter thrown = Instantiate(
            thrownLighterPrefab,
            transform.position,
            Quaternion.identity
        );

        if (thrown == null)
        {
            Debug.LogWarning(
                "[Lighter] 投掷失败：预制体实例化失败。"
            );

            return false;
        }

        thrown.Launch(
            gameObject,
            facingDirection,
            throwHorizontalImpulse,
            throwUpwardImpulse
        );

        HasLighter = false;
        throwFrame = Time.frameCount;

        Debug.Log(
            "[Lighter] 投掷成功，方向：" +
            (facingDirection > 0f ? "右" : "左") +
            "，水平冲量 " + throwHorizontalImpulse +
            "，向上冲量 " + throwUpwardImpulse + "。"
        );

        return true;
    }

    private bool ValidateThrownLighterPrefab(out string reason)
    {
        if (thrownLighterPrefab == null)
        {
            reason = "未指定 ThrownLighter 预制体。";
            return false;
        }

        GameObject prefab = thrownLighterPrefab.gameObject;

        if (prefab == null ||
            !prefab.activeSelf ||
            !thrownLighterPrefab.enabled)
        {
            reason = "ThrownLighter 预制体根对象未启用。";
            return false;
        }

        Rigidbody2D prefabBody =
            thrownLighterPrefab.GetComponent<Rigidbody2D>();

        if (prefabBody == null ||
            !prefabBody.simulated ||
            prefabBody.bodyType != RigidbodyType2D.Dynamic)
        {
            reason = "ThrownLighter 预制体缺少启用的动态 Rigidbody2D。";
            return false;
        }

        Collider2D prefabCollider =
            thrownLighterPrefab.GetComponent<Collider2D>();

        if (prefabCollider == null ||
            !prefabCollider.enabled ||
            prefabCollider.isTrigger)
        {
            reason = "ThrownLighter 预制体缺少启用的实体 Collider2D。";
            return false;
        }

        if (thrownLighterPrefab.GetComponent<LighterPickup>() == null)
        {
            reason = "ThrownLighter 预制体根对象缺少 LighterPickup。";
            return false;
        }

        reason = null;
        return true;
    }

    private GasRoom GetRoomInRange(GasRoom room)
    {
        if (room == null || !room.isActiveAndEnabled)
            return null;

        return GetClosestDistance(room) <= igniteRange
            ? room
            : null;
    }

    private GasRoom FindRoomInRange()
    {
        GasRoom[] rooms = FindObjectsOfType<GasRoom>();
        GasRoom best = null;
        float bestDistance = Mathf.Max(0f, igniteRange);

        for (int i = 0; i < rooms.Length; i++)
        {
            GasRoom room = rooms[i];

            if (room == null || !room.isActiveAndEnabled)
                continue;

            float distance = GetClosestDistance(room);

            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = room;
            }
        }

        return best;
    }

    private float GetClosestDistance(GasRoom room)
    {
        Vector2 closest = room.RoomBounds.ClosestPoint(
            transform.position
        );

        return Vector2.Distance(transform.position, closest);
    }
}
