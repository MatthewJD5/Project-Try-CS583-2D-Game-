using UnityEngine;

/// <summary>
/// Displays a static sprite representing an entity's current grid position.
/// Shows a different sprite when the entity is attacking from that position.
///
/// Place on an empty GameObject in the scene. Position it wherever you want.
/// Drag your 6 idle position sprites and 6 attack position sprites into the Inspector.
///
/// Grid layout (3 columns x 2 rows):
///   Index 0=(0,0)  1=(1,0)  2=(2,0)
///   Index 3=(0,1)  4=(1,1)  5=(2,1)
/// </summary>
public class GridTracker : MonoBehaviour {

    [Header("Position Sprites (one per grid cell)")]
    [Tooltip("Index 0=(0,0) 1=(1,0) 2=(2,0) 3=(0,1) 4=(1,1) 5=(2,1)")]
    public Sprite[] positionSprites = new Sprite[6];

    [Header("Attack Sprites (one per grid cell)")]
    [Tooltip("Same indexing — shown when entity attacks from that position")]
    public Sprite[] attackSprites = new Sprite[6];

    [Header("Settings")]
    public bool isPlayer = true;
    public int sortingOrder = 3;

    private SpriteRenderer spriteRenderer;
    private GameManager gameManager;

    private int lastIndex = -1;
    private bool lastAttacking = false;

    void Awake() {
        gameManager = FindFirstObjectByType<GameManager>();

        // Create the display sprite as a child
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer == null) {
            GameObject displayObj = new GameObject("GridDisplay");
            displayObj.transform.SetParent(transform, false);
            displayObj.transform.localPosition = Vector3.zero;
            spriteRenderer = displayObj.AddComponent<SpriteRenderer>();
        }
        spriteRenderer.sortingOrder = sortingOrder;
    }

    void Update() {
        if (gameManager == null) return;

        Entity entity = isPlayer
            ? (Entity)gameManager.PlayerEntity
            : (Entity)gameManager.OpponentEntity;

        if (entity == null) {
            spriteRenderer.sprite = null;
            return;
        }

        int index = PositionToIndex(entity.GridPosition);
        bool attacking = entity.IsAttacking;

        // Only update when something changed
        if (index == lastIndex && attacking == lastAttacking) return;

        lastIndex = index;
        lastAttacking = attacking;

        if (index < 0 || index >= 6) {
            spriteRenderer.sprite = null;
            return;
        }

        if (attacking && attackSprites[index] != null) {
            spriteRenderer.sprite = attackSprites[index];
        } else if (positionSprites[index] != null) {
            spriteRenderer.sprite = positionSprites[index];
        } else {
            spriteRenderer.sprite = null;
        }
    }

    private int PositionToIndex(Vector2Int pos) {
        return pos.y * 3 + pos.x;
    }
}
