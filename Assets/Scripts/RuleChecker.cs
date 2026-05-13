using UnityEngine;

public enum TurnOutcome { Continue, Clash, PlayerWin, OpponentWin, Draw, RoundRefresh }

/// <summary>
/// Combat resolution based on position-as-defense:
///
/// - Your pre-action position is the line you're defending.
/// - Attacking happens from your attack origin (same as pre-action pos).
/// - If your attack origin matches the opponent's pre-action pos,
///   they are defending that line → attack is BLOCKED.
/// - If your attack origin does NOT match → opponent left that line open → HIT LANDS.
/// - If BOTH attack from the same position → neither is defending → BOTH HIT.
/// - If BOTH attack from different positions → both are open → BOTH HIT.
/// - If both perform specials that result in a position swap → CLASH, no damage.
/// </summary>
public class RuleChecker {

    public TurnOutcome CheckAndApply(BattlePlayer player, Opponent opponent) {
        // 1. Resolve combat
        if (player.IsAttacking || opponent.IsAttacking)
            ResolveCombat(player, opponent);

        // 2. Check for defeat
        bool playerDefeated   = player.IsDefeated;
        bool opponentDefeated = opponent.IsDefeated;

        if (playerDefeated && opponentDefeated) return TurnOutcome.Draw;
        if (playerDefeated)                     return TurnOutcome.OpponentWin;
        if (opponentDefeated)                   return TurnOutcome.PlayerWin;

        // 3. Check if both stamina pools are empty → round refresh
        if (player.TotalStamina <= 0 && opponent.TotalStamina <= 0)
            return TurnOutcome.RoundRefresh;

        return TurnOutcome.Continue;
    }

    private void ResolveCombat(BattlePlayer player, Opponent opponent) {
        // ── Swap detection (overrides all other outcomes) ──
        // Both performed specials that resulted in swapping positions
        if (player.IsAttacking && opponent.IsAttacking && IsSwap(player, opponent)) {
            Debug.Log("Position swap detected — CLASH! No damage dealt.");
            return;
        }

        bool playerAtOpponent = player.AttackOrigin == opponent.PreActionPos;
        bool opponentAtPlayer = opponent.AttackOrigin == player.PreActionPos;

        // ── Both attacking ──
        if (player.IsAttacking && opponent.IsAttacking) {
            bool samePos = player.AttackOrigin == opponent.AttackOrigin;

            if (samePos) {
                // Same position, both attacking → no one defending → both hit
                player.TakeHit();
                opponent.TakeHit();
                Debug.Log("Both attacked from the same position — no defense! Both take a hit.");
            } else {
                // Different positions, both attacking → both left their lines open → both hit
                player.TakeHit();
                opponent.TakeHit();
                Debug.Log("Both attacked open positions — both are exposed! Both take a hit.");
            }
            return;
        }

        // ── Only player attacking ──
        if (player.IsAttacking) {
            if (playerAtOpponent) {
                // Opponent is at that position, defending → blocked
                Debug.Log("Player's attack BLOCKED — opponent is defending that position.");
            } else {
                // Opponent is not at that position → open → hit lands
                opponent.TakeHit();
                Debug.Log("Player's attack LANDS — opponent was not defending that position!");
            }
            return;
        }

        // ── Only opponent attacking ──
        if (opponent.IsAttacking) {
            if (opponentAtPlayer) {
                // Player is at that position, defending → blocked
                Debug.Log("Opponent's attack BLOCKED — player is defending that position.");
            } else {
                // Player is not at that position → open → hit lands
                player.TakeHit();
                Debug.Log("Opponent's attack LANDS — player was not defending that position!");
            }
        }
    }

    /// <summary>
    /// Detects if both entities swapped positions via special moves.
    /// Player went from A → B, Opponent went from B → A.
    /// </summary>
    private bool IsSwap(Entity a, Entity b) {
        bool aShifted = a.GridPosition != a.PreActionPos;
        bool bShifted = b.GridPosition != b.PreActionPos;

        if (!aShifted || !bShifted) return false;

        return a.PreActionPos == b.GridPosition
            && b.PreActionPos == a.GridPosition;
    }
}
