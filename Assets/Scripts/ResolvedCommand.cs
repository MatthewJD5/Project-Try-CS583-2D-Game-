using UnityEngine;

/// <summary>
/// The result of an input sequence being resolved.
/// Tells the player what to do this turn.
/// </summary>
public class ResolvedCommand {
    public string MoveName;          // Human-readable name (e.g. "UnterR", "MoveLeft")
    public bool AttackInPlace;       // Does the entity attack from current position?
    public bool IsIdle;              // Consumes stamina but does nothing
    public Vector2Int ShiftAfter;    // Offset to move after attacking (0,0 if no shift)

    // For simple moves (no attack)
    public Vector2Int? MoveTarget;   // Absolute target position (null if not a pure move)

    /// <summary>
    /// Idle: hold position, no attack, no move. Still consumes stamina.
    /// </summary>
    public static ResolvedCommand Idle() {
        return new ResolvedCommand {
            MoveName      = "Idle",
            AttackInPlace = false,
            IsIdle        = true,
            ShiftAfter    = Vector2Int.zero,
            MoveTarget    = null
        };
    }

    /// <summary>
    /// Simple directional move, no attack.
    /// </summary>
    public static ResolvedCommand Move(string name, Vector2Int target) {
        return new ResolvedCommand {
            MoveName      = name,
            AttackInPlace = false,
            IsIdle        = false,
            ShiftAfter    = Vector2Int.zero,
            MoveTarget    = target
        };
    }

    /// <summary>
    /// Attack in place, no shift.
    /// </summary>
    public static ResolvedCommand AttackOnly(string name) {
        return new ResolvedCommand {
            MoveName      = name,
            AttackInPlace = true,
            IsIdle        = false,
            ShiftAfter    = Vector2Int.zero,
            MoveTarget    = null
        };
    }

    /// <summary>
    /// Special move: attack in place then shift by an offset.
    /// </summary>
    public static ResolvedCommand Special(string name, Vector2Int shiftOffset) {
        return new ResolvedCommand {
            MoveName      = name,
            AttackInPlace = true,
            IsIdle        = false,
            ShiftAfter    = shiftOffset,
            MoveTarget    = null
        };
    }
}
