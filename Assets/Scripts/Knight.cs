using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Knight: aggressive, unpredictable swordfighter.
///
/// Behavior:
///   5%  idle     — rarely wastes time
///   35% special  — attack + reposition (same specials the player can use)
///   35% attack   — basic attack from current position
///   25% move     — sporadic repositioning (mix of chase and random)
///
/// Stats: 5 Leben, 5 Hoffnung.
/// Uses named special moves with the same shift offsets as the player.
/// </summary>
public class Knight : Opponent {

    private const float IdleChance    = 0.05f;
    private const float SpecialChance = 0.35f;
    private const float AttackChance  = 0.35f;
    // Remaining 25% = move

    /// <summary>
    /// Represents a special move the Knight can perform.
    /// </summary>
    private struct SpecialMove {
        public string Name;
        public Vector2Int Shift;

        public SpecialMove(string name, Vector2Int shift) {
            Name = name;
            Shift = shift;
        }
    }

    // All possible specials — same as the player's move set
    private static readonly SpecialMove[] AllSpecials = {
        new SpecialMove("UnterR",   new Vector2Int(-1,  1)),
        new SpecialMove("UnterL",   new Vector2Int( 1,  1)),
        new SpecialMove("ZornR",    new Vector2Int( 1, -1)),
        new SpecialMove("ZornL",    new Vector2Int(-1, -1)),
        new SpecialMove("MittleR",  new Vector2Int( 1,  0)),
        new SpecialMove("MittleL",  new Vector2Int(-1,  0)),
        new SpecialMove("ZwerR",    new Vector2Int( 1,  0)),
        new SpecialMove("ZwerL",    new Vector2Int(-1,  0)),
        new SpecialMove("SheltieL", new Vector2Int( 0,  1)),
        new SpecialMove("SheltieM", new Vector2Int( 0,  1)),
        new SpecialMove("SheltieR", new Vector2Int( 0,  1)),
        new SpecialMove("Boar",     new Vector2Int( 0, -1)),
    };

    public Knight(BattleGrid grid, Vector2Int startPos, BattlePlayer player)
        : base(grid, startPos, player, 5, 5) { }

    public override void DecideAction() {
        if (IsFrozen) {
            Debug.Log("Knight is frozen — no stamina left.");
            return;
        }

        if (!ConsumeStamina()) return;

        float roll = Random.value;
        float cumulative = 0f;

        // ── Idle (5%) ──
        cumulative += IdleChance;
        if (roll < cumulative) {
            Debug.Log("Knight holds position... (idle)");
            return;
        }

        // ── Special Move (35%) ──
        cumulative += SpecialChance;
        if (roll < cumulative) {
            if (TrySpecialMove()) return;
            // No valid special available — fall through to basic attack
        }

        // ── Basic Attack (35%) ──
        cumulative += AttackChance;
        if (roll < cumulative) {
            Attack();
            Debug.Log($"Knight attacks from {GridPosition}!");
            return;
        }

        // ── Sporadic Move (25%) ──
        DoSporadicMove();
    }

    /// <summary>
    /// Attempts a special move (attack + shift). Picks from all valid specials
    /// at the current position, weighted toward moves that land on or near
    /// the player's position.
    /// </summary>
    private bool TrySpecialMove() {
        List<SpecialMove> valid = GetValidSpecials();

        if (valid.Count == 0) return false;

        // Weight selection: prioritize specials that end near the player
        SpecialMove chosen = PickWeightedSpecial(valid);

        // Execute: attack from current position, then shift
        Attack();
        Vector2Int shiftTarget = GridPosition + chosen.Shift;
        MoveTo(shiftTarget);
        IsAttacking = true; // keep attack flag — the attack already happened

        Debug.Log($"Knight uses {chosen.Name}! Attacked then shifted to {shiftTarget}");
        return true;
    }

    /// <summary>
    /// Returns all specials whose shift target is in bounds from the current position.
    /// </summary>
    private List<SpecialMove> GetValidSpecials() {
        List<SpecialMove> valid = new List<SpecialMove>();

        foreach (SpecialMove sp in AllSpecials) {
            Vector2Int dest = GridPosition + sp.Shift;
            if (OwnGrid.IsInBounds(dest))
                valid.Add(sp);
        }

        return valid;
    }

    /// <summary>
    /// Picks a special move, favoring ones that land on the player's position
    /// (aggressive) or at least closer to the player.
    /// </summary>
    private SpecialMove PickWeightedSpecial(List<SpecialMove> valid) {
        Vector2Int playerPos = target.GridPosition;
        float totalWeight = 0f;
        float[] weights = new float[valid.Count];

        for (int i = 0; i < valid.Count; i++) {
            Vector2Int dest = GridPosition + valid[i].Shift;
            int dist = Mathf.Abs(dest.x - playerPos.x) + Mathf.Abs(dest.y - playerPos.y);

            // Closer to player = higher weight. Landing on player = max weight.
            weights[i] = (dist == 0) ? 10f : 1f / (dist + 1f);
            totalWeight += weights[i];
        }

        // Weighted random selection
        float pick = Random.value * totalWeight;
        float running = 0f;

        for (int i = 0; i < valid.Count; i++) {
            running += weights[i];
            if (pick <= running)
                return valid[i];
        }

        return valid[valid.Count - 1];
    }

    /// <summary>
    /// Sporadic movement: mix of chasing the player and random repositioning.
    /// 60% chase, 40% random valid position.
    /// </summary>
    private void DoSporadicMove() {
        if (Random.value < 0.6f) {
            // Chase the player
            Vector2Int chase = GetChaseTarget();
            if (OwnGrid.IsInBounds(chase)) {
                MoveTo(chase);
                Debug.Log($"Knight advances to {chase}.");
                return;
            }
        }

        // Random reposition — pick a random valid adjacent cell
        Vector2Int[] directions = {
            Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down
        };

        // Shuffle directions
        for (int i = directions.Length - 1; i > 0; i--) {
            int j = Random.Range(0, i + 1);
            Vector2Int temp = directions[i];
            directions[i] = directions[j];
            directions[j] = temp;
        }

        foreach (Vector2Int dir in directions) {
            Vector2Int dest = GridPosition + dir;
            if (OwnGrid.IsInBounds(dest)) {
                MoveTo(dest);
                Debug.Log($"Knight darts to {dest} (sporadic).");
                return;
            }
        }

        // No valid move — idle
        Debug.Log("Knight stands ground (nowhere to go).");
    }
}
