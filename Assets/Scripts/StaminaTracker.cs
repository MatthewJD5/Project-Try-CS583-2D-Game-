using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Zelda-style stamina tracker using world-space SpriteRenderers.
/// LevelManager controls when to rebuild and fill/drain.
/// Update only handles real-time icon swapping and frozen state.
///
/// Place on an empty GameObject in the scene. Position it freely.
/// </summary>
public class StaminaTracker : MonoBehaviour {

    [Header("Sprites")]
    public Sprite hoffnungFullSprite;
    public Sprite hoffnungEmptySprite;
    public Sprite lebenFullSprite;
    public Sprite lebenEmptySprite;
    public Sprite frozenSprite;

    [Header("Layout (World Units)")]
    public float iconSize = 0.5f;
    public float iconSpacing = 0.1f;
    public float rowSpacing = 0.15f;
    public int sortingOrder = 5;

    [Header("Animation")]
    public float fillDelay = 0.1f;
    public float drainDelay = 0.1f;

    [Header("Entity")]
    public bool isPlayer = true;

    private GameManager gameManager;
    private List<SpriteRenderer> hoffnungIcons = new List<SpriteRenderer>();
    private List<SpriteRenderer> lebenIcons = new List<SpriteRenderer>();
    private SpriteRenderer frozenOverlay;

    private int lastHoffnung = -1;
    private int lastLeben = -1;
    private int lastLebenMax = -1;
    private bool showingFrozen = false;
    private bool isFilling = false;

    void Awake() {
        gameManager = FindFirstObjectByType<GameManager>();
        BuildFrozenOverlay();
    }

    void Update() {
        if (gameManager == null) return;
        if (isFilling) return;

        Entity entity = GetEntity();
        if (entity == null) return;

        // Frozen state
        if (entity.IsFrozen && !showingFrozen) {
            ShowFrozen();
        } else if (!entity.IsFrozen && showingFrozen) {
            HideFrozen();
        }

        if (showingFrozen) return;

        // Update icon sprites in real time (no rebuilding)
        if (entity.Hoffnung != lastHoffnung) {
            UpdateHoffnungIcons(entity.Hoffnung);
            lastHoffnung = entity.Hoffnung;
        }

        if (entity.Leben != lastLeben || entity.LebenMax != lastLebenMax) {
            UpdateLebenIcons(entity.Leben, entity.LebenMax);
            lastLeben = entity.Leben;
            lastLebenMax = entity.LebenMax;
        }
    }

    // ── Build ───────────────────────────────────────────────────

    private void BuildFrozenOverlay() {
        GameObject obj = new GameObject("FrozenOverlay");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = Vector3.zero;

        frozenOverlay = obj.AddComponent<SpriteRenderer>();
        frozenOverlay.sprite = frozenSprite;
        frozenOverlay.sortingOrder = sortingOrder + 1;
        obj.SetActive(false);
    }

    private SpriteRenderer CreateIcon(string name, Vector3 localPos, Sprite sprite) {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = Vector3.one * iconSize;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;

        return sr;
    }

    // ── Rebuild ─────────────────────────────────────────────────

    /// <summary>
    /// Destroys old icons and creates new ones matching the entity's CURRENT values.
    /// Only call this explicitly from LevelManager — never auto-triggers.
    /// </summary>
    public void RebuildIcons() {
        if (gameManager == null)
            gameManager = FindFirstObjectByType<GameManager>();

        Entity entity = GetEntity();
        if (entity == null) {
            Debug.LogWarning($"StaminaTracker ({(isPlayer ? "Player" : "Opponent")}): entity is null!");
            return;
        }

        Debug.Log($"StaminaTracker ({(isPlayer ? "Player" : "Opponent")}): Rebuilding." +
                  $" HoffnungMax={entity.HoffnungMax} Hoffnung={entity.Hoffnung}" +
                  $" LebenOriginal={entity.LebenOriginal} LebenMax={entity.LebenMax} Leben={entity.Leben}");

        ClearIcons(hoffnungIcons);
        ClearIcons(lebenIcons);

        float step = iconSize + iconSpacing;

        for (int i = 0; i < entity.HoffnungMax; i++) {
            Vector3 pos = new Vector3(i * step, 0f, 0f);
            SpriteRenderer icon = CreateIcon($"Hoffnung_{i}", pos, hoffnungFullSprite);
            icon.gameObject.SetActive(false);
            hoffnungIcons.Add(icon);
        }

        for (int i = 0; i < entity.LebenOriginal; i++) {
            Vector3 pos = new Vector3(i * step, -(iconSize + rowSpacing), 0f);
            SpriteRenderer icon = CreateIcon($"Leben_{i}", pos, lebenFullSprite);
            icon.gameObject.SetActive(false);
            lebenIcons.Add(icon);
        }

        lastHoffnung = -1;
        lastLeben = -1;
        lastLebenMax = -1;
        showingFrozen = false;

        if (frozenOverlay != null)
            frozenOverlay.gameObject.SetActive(false);
    }

    private void ClearIcons(List<SpriteRenderer> icons) {
        foreach (SpriteRenderer sr in icons) {
            if (sr != null) Destroy(sr.gameObject);
        }
        icons.Clear();
    }

    // ── Update Icons ────────────────────────────────────────────

    private void UpdateHoffnungIcons(int current) {
        for (int i = 0; i < hoffnungIcons.Count; i++) {
            if (hoffnungIcons[i] == null) continue;
            hoffnungIcons[i].gameObject.SetActive(true);
            hoffnungIcons[i].sprite = (i < current) ? hoffnungFullSprite : hoffnungEmptySprite;
        }
    }

    private void UpdateLebenIcons(int current, int lebenMax) {
        for (int i = 0; i < lebenIcons.Count; i++) {
            if (lebenIcons[i] == null) continue;
            lebenIcons[i].gameObject.SetActive(true);
            lebenIcons[i].sprite = (i < current) ? lebenFullSprite : lebenEmptySprite;
        }
    }

    // ── Frozen ──────────────────────────────────────────────────

    private void ShowFrozen() {
        showingFrozen = true;

        foreach (SpriteRenderer sr in hoffnungIcons)
            if (sr != null) sr.gameObject.SetActive(false);
        foreach (SpriteRenderer sr in lebenIcons)
            if (sr != null) sr.gameObject.SetActive(false);

        if (frozenOverlay != null)
            frozenOverlay.gameObject.SetActive(true);
    }

    private void HideFrozen() {
        showingFrozen = false;

        if (frozenOverlay != null)
            frozenOverlay.gameObject.SetActive(false);

        lastHoffnung = -1;
        lastLeben = -1;
        lastLebenMax = -1;
    }

    // ── Sequential Animations ───────────────────────────────────

    public Coroutine PlayFillAnimation() {
        StopAllCoroutines();
        return StartCoroutine(FillSequence());
    }

    public Coroutine PlayDrainAnimation() {
        StopAllCoroutines();
        return StartCoroutine(DrainSequence());
    }

    private IEnumerator FillSequence() {
        isFilling = true;

        foreach (SpriteRenderer sr in hoffnungIcons)
            if (sr != null) sr.gameObject.SetActive(false);
        foreach (SpriteRenderer sr in lebenIcons)
            if (sr != null) sr.gameObject.SetActive(false);

        Entity entity = GetEntity();
        int lebenMax = entity != null ? entity.LebenMax : lebenIcons.Count;

        // Fill Leben first
        for (int i = 0; i < lebenIcons.Count; i++) {
            if (lebenIcons[i] == null) continue;
            lebenIcons[i].gameObject.SetActive(true);
            lebenIcons[i].sprite = (i < lebenMax) ? lebenFullSprite : lebenEmptySprite;
            yield return new WaitForSeconds(fillDelay);
        }

        // Then Hoffnung
        for (int i = 0; i < hoffnungIcons.Count; i++) {
            if (hoffnungIcons[i] == null) continue;
            hoffnungIcons[i].gameObject.SetActive(true);
            hoffnungIcons[i].sprite = hoffnungFullSprite;
            yield return new WaitForSeconds(fillDelay);
        }

        isFilling = false;

        if (entity != null) {
            lastHoffnung = entity.Hoffnung;
            lastLeben = entity.Leben;
            lastLebenMax = entity.LebenMax;
        }
    }

    private IEnumerator DrainSequence() {
        isFilling = true;

        for (int i = hoffnungIcons.Count - 1; i >= 0; i--) {
            if (hoffnungIcons[i] == null) continue;
            hoffnungIcons[i].gameObject.SetActive(false);
            yield return new WaitForSeconds(drainDelay);
        }

        for (int i = lebenIcons.Count - 1; i >= 0; i--) {
            if (lebenIcons[i] == null) continue;
            lebenIcons[i].gameObject.SetActive(false);
            yield return new WaitForSeconds(drainDelay);
        }

        isFilling = false;
    }

    // ── Helpers ──────────────────────────────────────────────────

    private Entity GetEntity() {
        if (gameManager == null) return null;
        return isPlayer ? gameManager.PlayerEntity : gameManager.OpponentEntity;
    }
}
