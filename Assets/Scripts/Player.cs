using UnityEngine;

public class BattlePlayer : Entity {
    public BattlePlayer(BattleGrid grid, Vector2Int startPos, int leben, int hoffnung)
        : base(leben, hoffnung, grid, startPos) { }

    /// <summary>
    /// The name of the last move performed (for animation/debug).
    /// </summary>
    public string LastMoveName { get; private set; }

    /// <summary>
    /// Executes a resolved input command: move, attack, or special.
    /// Consumes 1 stamina. If frozen, does nothing.
    /// </summary>
    public void ExecuteCommand(ResolvedCommand cmd) {
        if (IsFrozen) {
            Debug.Log("Player is frozen — no stamina left.");
            return;
        }

        // Consume stamina for the input
        if (!ConsumeStamina()) return;

        LastMoveName = cmd.MoveName;

        // Idle — hold position, consume stamina, do nothing
        if (cmd.IsIdle) {
            Debug.Log("Player idles in place.");
            return;
        }

        // Pure movement (no attack)
        if (cmd.MoveTarget.HasValue) {
            Vector2Int target = cmd.MoveTarget.Value;
            if (OwnGrid.IsInBounds(target))
                MoveTo(target);
            else
                Debug.Log($"Move blocked — {target} is out of bounds.");
            return;
        }

        // Attack (possibly with a shift after)
        if (cmd.AttackInPlace) {
            Attack();

            // Special move shift
            if (cmd.ShiftAfter != Vector2Int.zero) {
                Vector2Int shiftTarget = GridPosition + cmd.ShiftAfter;
                if (OwnGrid.IsInBounds(shiftTarget)) {
                    MoveTo(shiftTarget);
                    IsAttacking = true;
                    Debug.Log($"{cmd.MoveName}: attacked then shifted to {shiftTarget}");
                } else {
                    Debug.Log($"{cmd.MoveName}: attack landed but shift blocked — {shiftTarget} out of bounds.");
                }
            }
        }
    }
}
