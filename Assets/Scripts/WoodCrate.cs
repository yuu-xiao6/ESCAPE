using UnityEngine;
using System.Collections;

public class WoodCrate : MonoBehaviour, IEnvironmentDamage
{
    [Header("Ä¾ÏäÊôÐÔ")]
    public int maxHealth = 3;

    [Header("Ä¾ÏäÍâ¹Û")]
    public Sprite intactSprite;
    public Sprite damagedSprite;
    public Sprite brokenSprite;

    [Header("ËéÆ¬ÉèÖÃ")]
    public GameObject fragmentPrefab;
    public int fragmentCount = 5;
    public float explosionForce = 3f;

    [Header("Damage Stages")]
    public Sprite[] stageSprites;
    public bool isIndestructible = false;

    [Header("Runtime Fragments")]
    public float fragmentScale = 0.18f;
    public float fragmentGravityScale = 3f;
    public float fragmentMass = 0.15f;

    [Header("ÊÜ»÷Ð§¹û")]
    public float flashDuration = 0.1f;
    public float shakeDuration = 0.12f;
    public float shakeStrength = 0.06f;

    private int currentHealth;
    public int Health=>Mathf.Max(0,currentHealth);
    public int MaxHealth=>Mathf.Max(1,maxHealth);
    public TerrainBlock.MaterialKind Material=>TerrainBlock.MaterialKind.Wood;
    public bool Hit(TerrainBlock.Impact kind,int power){
        if(power<=0||Health==0||DamageRules.IsIndestructible(this))return false;
        var rules=EscapeRules.Current;
        if(rules){
            var r=rules.wood;
            int scale=kind==TerrainBlock.Impact.Blade?r.blade:kind==TerrainBlock.Impact.Shot?r.shot:r.blast;
            if(scale<=0)return false;
            power=(int)System.Math.Min(Health,(long)scale*power);
        }
        TakeDamage(power);
        return true;
    }

    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private Vector3 originalPosition;

    private Coroutine flashCoroutine;
    private Coroutine shakeCoroutine;

    public bool IsIndestructible
    {
        get
        {
            return isIndestructible ||
                GetComponentInParent<Indestructible>() != null;
        }
    }

    private void Awake()
    {
        currentHealth = Mathf.Max(1, maxHealth);

        originalPosition = transform.position;

        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;

            if (intactSprite != null)
                spriteRenderer.sprite = intactSprite;
            else if (stageSprites != null &&
                stageSprites.Length > 0 &&
                stageSprites[0] != null)
                spriteRenderer.sprite = stageSprites[0];
        }
    }

    public void TakeDamage(int damage)
    {
        if (currentHealth <= 0)
            return;

        if (damage <= 0 || IsIndestructible)
            return;

        currentHealth -= damage;

        Debug.Log("Ä¾ÏäÊÜµ½¹¥»÷£¡Ê£ÓàÄÍ¾Ã£º" + currentHealth);

        UpdateCrateAppearance();

        if (spriteRenderer != null)
        {
            if (flashCoroutine != null)
                StopCoroutine(flashCoroutine);

            flashCoroutine = StartCoroutine(FlashRed());
        }

        if (shakeCoroutine != null)
            StopCoroutine(shakeCoroutine);

        shakeCoroutine = StartCoroutine(Shake());

        if (currentHealth <= 0)
        {
            BreakCrate();
        }
    }

    private void UpdateCrateAppearance()
    {
        if (spriteRenderer == null)
            return;

        Sprite next = GetStageSprite();

        if (next != null)
            spriteRenderer.sprite = next;
    }

    private Sprite GetStageSprite()
    {
        if (currentHealth <= 0)
            return brokenSprite;

        if (stageSprites != null && stageSprites.Length > 0)
        {
            int max = Mathf.Max(1, maxHealth);

            int index = Mathf.FloorToInt(
                (max - currentHealth) * stageSprites.Length / (float)max
            );
            index = Mathf.Clamp(
                index,
                0,
                stageSprites.Length - 1
            );

            for (int i = index; i >= 0; i--)
            {
                if (stageSprites[i] != null)
                    return stageSprites[i];
            }

            return intactSprite;
        }

        int brokenAt = Mathf.Max(
            1,
            Mathf.CeilToInt(maxHealth / 3f)
        );
        int damagedAt = Mathf.Max(
            brokenAt,
            Mathf.CeilToInt(maxHealth * 2f / 3f)
        );

        if (currentHealth <= brokenAt)
            return brokenSprite;

        if (currentHealth <= damagedAt)
            return damagedSprite;

        return intactSprite;
    }

    private IEnumerator FlashRed()
    {
        spriteRenderer.color = Color.red;

        yield return new WaitForSeconds(flashDuration);

        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;

        flashCoroutine = null;
    }

    private IEnumerator Shake()
    {
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            Vector2 offset =
                Random.insideUnitCircle * shakeStrength;

            transform.position =
                originalPosition + (Vector3)offset;

            elapsed += Time.deltaTime;

            yield return null;
        }

        transform.position = originalPosition;

        shakeCoroutine = null;
    }

    private void BreakCrate()
    {
        Debug.Log("Ä¾Ïä±»ÆÆ»µ£¡");

        NoiseSystem.EmitCrateBreak(
            transform.position,
            gameObject
        );

        if(EscapeRules.Current)foreach(var shape in GetComponentsInChildren<Collider2D>())shape.enabled=false;
        SpawnFragments();

        Destroy(gameObject);
    }

    private void SpawnFragments()
    {
        if (fragmentCount <= 0)
            return;

        if (fragmentPrefab == null)
            Debug.LogWarning("Ã»ÓÐÉèÖÃÄ¾ÏäËéÆ¬Ô¤ÖÆÌå£¡");

        for (int i = 0; i < fragmentCount; i++)
        {
            Vector2 spawnOffset =
                Random.insideUnitCircle * 0.2f;

            GameObject fragment = null;

            if (fragmentPrefab != null)
            {
                fragment = Instantiate(
                    fragmentPrefab,
                    transform.position + (Vector3)spawnOffset,
                    Quaternion.identity
                );
            }
            else
            {
                fragment = CreateRuntimeFragment(spawnOffset);
            }

            if (fragment == null)
                continue;

            MakePhysical(fragment);

            WoodFragmentEffect effect =
                fragment.GetComponent<WoodFragmentEffect>();

            if (effect == null)
                effect = fragment.AddComponent<WoodFragmentEffect>();

            Vector2 force = new Vector2(
                Random.Range(-0.35f, 0.35f),
                Random.Range(0.5f, 1.0f)
            ) * explosionForce;

            effect.Launch(force);
        }
    }

    private GameObject CreateRuntimeFragment(Vector2 spawnOffset)
    {
        GameObject fragment = new GameObject("CrateFragment");
        fragment.transform.position =
            transform.position + (Vector3)spawnOffset;
        fragment.transform.rotation =
            Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        fragment.transform.localScale =
            Vector3.one * Mathf.Max(0.02f, fragmentScale);
        fragment.layer = gameObject.layer;

        SpriteRenderer renderer =
            fragment.AddComponent<SpriteRenderer>();

        if (brokenSprite != null)
            renderer.sprite = brokenSprite;
        else if (spriteRenderer != null &&
            spriteRenderer.sprite != null)
            renderer.sprite = spriteRenderer.sprite;
        else
            renderer.sprite = GetFallbackFragmentSprite();

        renderer.color = spriteRenderer != null
            ? originalColor
            : Color.white;
        renderer.sortingOrder = spriteRenderer != null
            ? spriteRenderer.sortingOrder
            : 0;

        return fragment;
    }

    private void MakePhysical(GameObject fragment)
    {
        Rigidbody2D body = fragment.GetComponent<Rigidbody2D>();

        if (body == null)
            body = fragment.AddComponent<Rigidbody2D>();

        if (fragmentPrefab == null || fragmentPrefab.GetComponent<Rigidbody2D>() == null)
        {
            body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = fragmentGravityScale;
        body.mass = Mathf.Max(0.01f, fragmentMass);
        body.collisionDetectionMode =
            CollisionDetectionMode2D.Continuous;
        body.interpolation =
            RigidbodyInterpolation2D.Interpolate;
            body.simulated = true;
        }

        Collider2D[] existingColliders =
            fragment.GetComponentsInChildren<Collider2D>();
        Collider2D fragmentCollider = null;

        for (int i = 0; i < existingColliders.Length; i++)
        {
            if (existingColliders[i] != null &&
                !existingColliders[i].isTrigger)
            {
                fragmentCollider = existingColliders[i];
                break;
            }
        }

        if (fragmentCollider == null)
        {
            BoxCollider2D box =
                fragment.AddComponent<BoxCollider2D>();
            SpriteRenderer renderer =
                fragment.GetComponentInChildren<SpriteRenderer>();

            if (renderer != null && renderer.sprite != null)
                box.size = renderer.sprite.bounds.size;
            else
                box.size = new Vector2(0.2f, 0.2f);
        }
    }

    private static Sprite fallbackFragmentSprite;

    private static Sprite GetFallbackFragmentSprite()
    {
        if (fallbackFragmentSprite == null)
        {
            Texture2D texture = Texture2D.whiteTexture;
            fallbackFragmentSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                texture.width
            );
        }

        return fallbackFragmentSprite;
    }
}