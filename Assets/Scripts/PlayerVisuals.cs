using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Handles all player sprite visuals:
///   - Idle: swaps sprite based on grid position
///   - Basic Attack: shows attack sprite at current position, holds, returns to idle
///   - Special Attack: shows special sprite at attack origin, holds, THEN updates
///     visual position to where the player shifted
///
/// Exposes VisualColumn so BattleCamera can hold the sprite in place
/// during the attack, then slide after.
/// </summary>
public class PlayerVisuals : MonoBehaviour {

    [Header("Idle Sprites (3 columns x 2 rows)")]
    [Tooltip("Index 0=(0,0) 1=(1,0) 2=(2,0) 3=(0,1) 4=(1,1) 5=(2,1)")]
    public Sprite[] positionSprites = new Sprite[6];

    [Header("Basic Attack Sprites (one per position)")]
    [Tooltip("Same indexing as idle: 0=(0,0) 1=(1,0) 2=(2,0) 3=(0,1) 4=(1,1) 5=(2,1)")]
    public Sprite[] attackSprites = new Sprite[6];

    [Header("Special Attack Sprites")]
    public Sprite spriteUnterR;
    public Sprite spriteUnterL;
    public Sprite spriteZornR;
    public Sprite spriteZornL;
    public Sprite spriteMittleR;
    public Sprite spriteMittleL;
    public Sprite spriteZwerR;
    public Sprite spriteZwerL;
    public Sprite spriteSheltieL;
    public Sprite spriteSheltieM;
    public Sprite spriteSheltieR;
    public Sprite spriteBoar;

    [Header("Timing")]
    [Tooltip("How long the attack sprite stays on screen")]
    public float attackDisplayTime = 0.3f;
    [Tooltip("Brief pause after attack sprite before shifting position (specials only)")]
    public float shiftDelay = 0.1f;

    private SpriteRenderer spriteRenderer;
    private GameManager gameManager;
    private Dictionary<string, Sprite> specialSprites;

    /// <summary>
    /// True while an attack visual is playing. GameManager checks this to pause input.
    /// </summary>
    public bool IsPlayingAttack { get; private set; }

    /// <summary>
    /// The column BattleCamera should use for positioning.
    /// Stays at the attack origin during attacks, updates after the visual finishes.
    /// -1 means "use the actual grid position" (default/idle).
    /// </summary>
    public int VisualColumnOverride { get; private set; } = -1;

    void Start() {
        spriteRenderer = GetComponent<SpriteRenderer>();
        gameManager    = FindFirstObjectByType<GameManager>();

        specialSprites = new Dictionary<string, Sprite> {
            { "UnterR",   spriteUnterR },
            { "UnterL",   spriteUnterL },
            { "ZornR",    spriteZornR },
            { "ZornL",    spriteZornL },
            { "MittleR",  spriteMittleR },
            { "MittleL",  spriteMittleL },
            { "ZwerR",    spriteZwerR },
            { "ZwerL",    spriteZwerL },
            { "SheltieL", spriteSheltieL },
            { "SheltieM", spriteSheltieM },
            { "SheltieR", spriteSheltieR },
            { "Boar",     spriteBoar },
        };
    }

    void LateUpdate() {
        if (gameManager == null || gameManager.PlayerEntity == null) return;
        if (IsPlayingAttack) return;

        SetIdleSprite(gameManager.PlayerEntity.GridPosition);
    }

    /// <summary>
    /// Called by GameManager when an attack or special happens.
    /// attackOrigin = position where the attack was initiated (before any shift).
    /// isSpecial = true if the move shifts position after attacking.
    /// </summary>
    public void PlayAttack(string moveName, Vector2Int attackOrigin, bool isSpecial) {
        Debug.Log($"PlayerVisuals.PlayAttack: {moveName} at {attackOrigin} special={isSpecial}");
        StopAllCoroutines();
        StartCoroutine(AttackSequence(moveName, attackOrigin, isSpecial));
    }

    private IEnumerator AttackSequence(string moveName, Vector2Int attackOrigin, bool isSpecial) {
        IsPlayingAttack = true;

        // Lock visual position to attack origin during the attack
        VisualColumnOverride = attackOrigin.x;

        // Show the attack sprite
        Sprite attackSprite = GetAttackSprite(moveName, attackOrigin);
        Debug.Log($"AttackSequence: sprite found = {(attackSprite != null ? attackSprite.name : "NULL")}" +
                  $" | spriteRenderer = {(spriteRenderer != null ? "OK" : "NULL")}");

        if (attackSprite != null)
            spriteRenderer.sprite = attackSprite;
        else
            Debug.LogWarning($"AttackSequence: no sprite found for move '{moveName}' at position {attackOrigin}!");

        // Hold the attack sprite on screen
        yield return new WaitForSeconds(attackDisplayTime);

        if (isSpecial) {
            // Return to idle at attack origin briefly before shifting
            SetIdleSprite(attackOrigin);
            yield return new WaitForSeconds(shiftDelay);
        }

        // Release visual position lock — BattleCamera will now slide to actual position
        VisualColumnOverride = -1;

        // Show idle sprite at the final position
        if (gameManager != null && gameManager.PlayerEntity != null)
            SetIdleSprite(gameManager.PlayerEntity.GridPosition);

        IsPlayingAttack = false;
    }

    private Sprite GetAttackSprite(string moveName, Vector2Int position) {
        // Check specials first
        if (moveName != "Attack" && specialSprites.TryGetValue(moveName, out Sprite special)) {
            if (special != null) return special;
        }

        // Fall back to basic attack sprite for this position
        int index = PositionToIndex(position);
        if (index >= 0 && index < attackSprites.Length && attackSprites[index] != null)
            return attackSprites[index];

        return null;
    }

    private void SetIdleSprite(Vector2Int pos) {
        int index = PositionToIndex(pos);
        if (index >= 0 && index < positionSprites.Length && positionSprites[index] != null)
            spriteRenderer.sprite = positionSprites[index];
    }

    private int PositionToIndex(Vector2Int pos) {
        return pos.y * 3 + pos.x;
    }
}
