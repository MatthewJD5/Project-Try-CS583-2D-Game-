using UnityEngine;

/// <summary>
/// Base class for all grid entities (player, opponents).
///
/// Stamina system:
/// - Hoffnung: consumed first on each input. Fully restores on round refresh.
/// - Leben: consumed after Hoffnung is empty. Also represents health.
///          A successful attack hit permanently reduces LebenMax by 1.
///          On round refresh, Leben restores to LebenMax (not original).
///
/// When an entity's total stamina (Hoffnung + Leben) hits 0, they are
/// frozen in place until the round refreshes.
/// </summary>
public abstract class Entity {
    // ── Stamina ──
    public int HoffnungMax     { get; private set; }
    public int Hoffnung        { get; private set; }
    public int LebenMax        { get; private set; }   // decreases when hit
    public int LebenOriginal   { get; private set; }   // starting value, never changes
    public int Leben           { get; private set; }

    // ── Grid ──
    public Vector2Int GridPosition { get; protected set; }
    public BattleGrid OwnGrid            { get; private set; }

    // ── Action state ──
    public bool IsAttacking         { get; protected set; }
    public bool IsFrozen            { get; private set; }
    public Vector2Int AttackOrigin  { get; private set; }
    public Vector2Int PreActionPos  { get; private set; }

    public Entity(int leben, int hoffnung, BattleGrid grid, Vector2Int startPos) {
        LebenOriginal = leben;
        LebenMax      = leben;
        Leben         = leben;
        HoffnungMax   = hoffnung;
        Hoffnung      = hoffnung;
        OwnGrid       = grid;
        GridPosition  = startPos;
        IsAttacking   = false;
        IsFrozen      = false;
        grid.GetCell(startPos).Occupant = this;
    }

    // ── Stamina ─────────────────────────────────────────────────

    /// <summary>
    /// Total remaining stamina (Hoffnung + Leben).
    /// </summary>
    public int TotalStamina => Hoffnung + Leben;

    /// <summary>
    /// Consumes 1 stamina. Hoffnung is spent first, then Leben.
    /// Returns false if no stamina was available (entity is frozen).
    /// </summary>
    public bool ConsumeStamina() {
        if (TotalStamina <= 0) {
            IsFrozen = true;
            return false;
        }

        if (Hoffnung > 0) {
            Hoffnung--;
            Debug.Log($"{GetType().Name} spent 1 Hoffnung. Hoffnung: {Hoffnung} | Leben: {Leben}");
        } else {
            Leben--;
            Debug.Log($"{GetType().Name} spent 1 Leben (out of Hoffnung). Hoffnung: 0 | Leben: {Leben}");
        }

        // Check if now frozen
        if (TotalStamina <= 0)
            IsFrozen = true;

        return true;
    }

    /// <summary>
    /// Called when a successful attack hits this entity.
    /// Permanently reduces LebenMax by 1 and also reduces current Leben if needed.
    /// </summary>
    public void TakeHit() {
        LebenMax = Mathf.Max(0, LebenMax - 1);

        // If current Leben exceeds the new max, clamp it
        if (Leben > LebenMax)
            Leben = LebenMax;

        Debug.Log($"{GetType().Name} was hit! LebenMax: {LebenMax} | Leben: {Leben}");

        // Check if now frozen
        if (TotalStamina <= 0)
            IsFrozen = true;
    }

    /// <summary>
    /// Round refresh: Hoffnung fully restores, Leben restores to LebenMax.
    /// </summary>
    public void RefreshStamina() {
        Hoffnung = HoffnungMax;
        Leben    = LebenMax;
        IsFrozen = false;

        Debug.Log($"{GetType().Name} stamina refreshed. Hoffnung: {Hoffnung} | Leben: {Leben} (max {LebenMax})");
    }

    /// <summary>
    /// True if this entity has been eliminated (LebenMax reached 0).
    /// </summary>
    public bool IsDefeated => LebenMax <= 0;

    // ── Movement ────────────────────────────────────────────────

    public virtual void MoveTo(Vector2Int newPos) {
        IsAttacking = false;
        OwnGrid.MoveEntity(GridPosition, newPos, this);
        GridPosition = newPos;
    }

    // ── Attack ──────────────────────────────────────────────────

    public virtual void Attack() {
        IsAttacking  = true;
        AttackOrigin = GridPosition;
        Debug.Log($"{GetType().Name} attacks from {GridPosition}!");
    }

    /// <summary>
    /// Saves the current position before any action this turn.
    /// Called at the start of each turn by GameManager.
    /// </summary>
    public void SavePreActionPosition() {
        PreActionPos = GridPosition;
    }

    public void ResetAction() {
        IsAttacking = false;
    }

    // ── Placement (for round resets) ────────────────────────────

    /// <summary>
    /// Reposition for a new round. Does NOT reset stamina — call RefreshStamina separately.
    /// </summary>
    public void PlaceAt(Vector2Int pos) {
        OwnGrid.GetCell(GridPosition).Occupant = null;
        GridPosition = pos;
        OwnGrid.GetCell(pos).Occupant = this;
    }

    /// <summary>
    /// Full reset for a new fight. Restores LebenMax to original and refreshes all stamina.
    /// </summary>
    public void ResetFullForNewFight() {
        LebenMax = LebenOriginal;
        Leben    = LebenOriginal;
        Hoffnung = HoffnungMax;
        IsFrozen = false;
        IsAttacking = false;
    }
}

