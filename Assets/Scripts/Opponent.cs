using UnityEngine;

public class Opponent : Entity {
    protected BattlePlayer target;

    public Opponent(BattleGrid grid, Vector2Int startPos, BattlePlayer player, int leben, int hoffnung)
        : base(leben, hoffnung, grid, startPos) {
        target = player;
    }

    /// <summary>
    /// AI decides its action for this turn.
    /// Consumes 1 stamina. If frozen, does nothing.
    /// </summary>
    public virtual void DecideAction() {
        if (IsFrozen) {
            Debug.Log("Opponent is frozen — no stamina left.");
            return;
        }

        if (!ConsumeStamina()) return;

        // Attack if mirroring the player's position
        if (GridPosition == target.GridPosition) {
            Attack();
            return;
        }

        // Otherwise move toward the player
        Vector2Int move = GetChaseTarget();
        if (OwnGrid.IsInBounds(move)) {
            MoveTo(move);
        }
    }

    protected Vector2Int GetChaseTarget() {
        Vector2Int move = GridPosition;
        Vector2Int diff = target.GridPosition - GridPosition;

        if (Mathf.Abs(diff.x) > Mathf.Abs(diff.y))
            move.x += (int)Mathf.Sign(diff.x);
        else if (diff.y != 0)
            move.y += (int)Mathf.Sign(diff.y);

        return move;
    }
}
