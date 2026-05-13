using UnityEngine;

/// <summary>
/// Zombie: slow, shambling enemy.
///
/// Behavior weights (roughly):
///   60% idle   — stands in place, wasting stamina
///   25% move   — shuffles one step toward the player
///   15% attack — only if on the same position as the player
///
/// Stats: 10 Leben, 10 Hoffnung (20 total stamina per round).
/// With 60% idle rate, effectively only ~8 meaningful actions per round.
/// </summary>
public class Zombie : Opponent {

    private const float IdleChance   = 0.60f;
    private const float AttackChance = 0.15f;
    // Remaining 25% = move

    public Zombie(BattleGrid grid, Vector2Int startPos, BattlePlayer player)
        : base(grid, startPos, player, 10, 10) { }

    public override void DecideAction() {
        if (IsFrozen) {
            Debug.Log("Zombie is frozen — no stamina left.");
            return;
        }

        if (!ConsumeStamina()) return;

        float roll = Random.value;

        // ── Idle (60%) ──
        if (roll < IdleChance) {
            Debug.Log("Zombie shambles in place... (idle)");
            return;
        }

        // ── Attack (15%) — only if on same position as player ──
        if (roll < IdleChance + AttackChance) {
            if (GridPosition == target.GridPosition) {
                Attack();
                Debug.Log("Zombie lunges!");
                return;
            }
            // Wanted to attack but not in position — idle instead
            Debug.Log("Zombie groans... (wanted to attack but wrong position)");
            return;
        }

        // ── Move (25%) — one step toward the player ──
        Vector2Int move = GetChaseTarget();
        if (OwnGrid.IsInBounds(move)) {
            MoveTo(move);
            Debug.Log($"Zombie shuffles to {move}.");
        }
    }
}
