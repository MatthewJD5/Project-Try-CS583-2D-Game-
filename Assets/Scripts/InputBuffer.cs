using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

/// <summary>
/// Chord-based input system. All keys in a combo must be pressed at
/// roughly the same time (within the ChordWindow). Order doesn't matter.
///
/// How it works:
/// - WASD and Arrow keys represent the SAME directions but are separate
///   physical keys. Pressing both the arrow key AND the WASD key for the
///   same direction counts as a "double" for that direction (e.g. A + ← = ←←).
/// - Pressing arrow + WASD for DIFFERENT directions counts as two distinct
///   directions (e.g. A + ↑ = ← + ↑).
/// - Space is always read from the spacebar.
///
/// When any fresh key press is detected, a chord window opens. All keys
/// pressed within that window are collected. Once the window closes,
/// the held keys are resolved into one of 20 commands.
///
/// Commands:
///   1 direction double (←←, →→, ↑↑, ↓↓)        → Move
///   → + ← (right + left, no double)              → MoveMiddle
///   Space alone                                   → Attack
///   2 different directions + Space                → Diagonal special
///   1 direction double + Space                    → Row/column special
/// </summary>
public class InputBuffer {
    private const float ChordWindow  = 0.12f;  // seconds to collect all keys in a chord
    private const float TurnCooldown = 0.15f;   // lockout after a turn resolves

    private float chordStartTime;
    private bool  chordActive;
    private float lockUntil;
    private ResolvedCommand pendingCommand;

    private System.Func<Vector2Int> getPlayerPos;

    // Track previous frame state for edge detection
    private bool prevArrowLeft, prevArrowRight, prevArrowUp, prevArrowDown;
    private bool prevWasdLeft, prevWasdRight, prevWasdUp, prevWasdDown;
    private bool prevSpace;
    private bool prevShift;

    // Keys pressed during the current chord window
    private bool chordArrowLeft, chordArrowRight, chordArrowUp, chordArrowDown;
    private bool chordWasdLeft, chordWasdRight, chordWasdUp, chordWasdDown;
    private bool chordSpace;

    public InputBuffer() { }

    public void SetPositionProvider(System.Func<Vector2Int> provider) {
        getPlayerPos = provider;
    }

    public void Update() {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        // ── Read current physical key states ──
        bool curArrowLeft  = kb.leftArrowKey.isPressed;
        bool curArrowRight = kb.rightArrowKey.isPressed;
        bool curArrowUp    = kb.upArrowKey.isPressed;
        bool curArrowDown  = kb.downArrowKey.isPressed;
        bool curWasdLeft   = kb.aKey.isPressed;
        bool curWasdRight  = kb.dKey.isPressed;
        bool curWasdUp     = kb.wKey.isPressed;
        bool curWasdDown   = kb.sKey.isPressed;
        bool curSpace      = kb.spaceKey.isPressed;
        bool curShift      = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

        // ── Detect fresh presses ──
        bool freshArrowLeft  = curArrowLeft  && !prevArrowLeft;
        bool freshArrowRight = curArrowRight && !prevArrowRight;
        bool freshArrowUp    = curArrowUp    && !prevArrowUp;
        bool freshArrowDown  = curArrowDown  && !prevArrowDown;
        bool freshWasdLeft   = curWasdLeft   && !prevWasdLeft;
        bool freshWasdRight  = curWasdRight  && !prevWasdRight;
        bool freshWasdUp     = curWasdUp     && !prevWasdUp;
        bool freshWasdDown   = curWasdDown   && !prevWasdDown;
        bool freshSpace      = curSpace      && !prevSpace;
        bool freshShift      = curShift      && !prevShift;

        bool anyFresh = freshArrowLeft || freshArrowRight || freshArrowUp || freshArrowDown
                     || freshWasdLeft  || freshWasdRight  || freshWasdUp  || freshWasdDown
                     || freshSpace || freshShift;

        // ── Store for next frame ──
        prevArrowLeft  = curArrowLeft;
        prevArrowRight = curArrowRight;
        prevArrowUp    = curArrowUp;
        prevArrowDown  = curArrowDown;
        prevWasdLeft   = curWasdLeft;
        prevWasdRight  = curWasdRight;
        prevWasdUp     = curWasdUp;
        prevWasdDown   = curWasdDown;
        prevSpace      = curSpace;
        prevShift      = curShift;

        // ── Locked out ──
        if (Time.time < lockUntil) {
            ClearChord();
            return;
        }

        // ── Shift alone = Idle (resolves immediately, no chord) ──
        if (freshShift && !chordActive) {
            pendingCommand = ResolvedCommand.Idle();
            ClearChord();
            return;
        }

        // ── Collect fresh presses into the chord ──
        if (anyFresh) {
            if (!chordActive) {
                chordActive = true;
                chordStartTime = Time.time;
                ClearChordFlags();
            }

            if (freshArrowLeft)  chordArrowLeft  = true;
            if (freshArrowRight) chordArrowRight = true;
            if (freshArrowUp)    chordArrowUp    = true;
            if (freshArrowDown)  chordArrowDown  = true;
            if (freshWasdLeft)   chordWasdLeft   = true;
            if (freshWasdRight)  chordWasdRight  = true;
            if (freshWasdUp)     chordWasdUp     = true;
            if (freshWasdDown)   chordWasdDown   = true;
            if (freshSpace)      chordSpace      = true;
        }

        // ── Chord window expired — resolve ──
        if (chordActive && Time.time - chordStartTime > ChordWindow) {
            pendingCommand = Resolve();
            ClearChord();
        }
    }

    public ResolvedCommand GetResolvedCommand() {
        if (pendingCommand == null) return null;
        ResolvedCommand cmd = pendingCommand;
        pendingCommand = null;
        lockUntil = Time.time + TurnCooldown;
        return cmd;
    }

    // ── Helpers ──────────────────────────────────────────────────

    private void ClearChord() {
        chordActive = false;
        ClearChordFlags();
    }

    private void ClearChordFlags() {
        chordArrowLeft = chordArrowRight = chordArrowUp = chordArrowDown = false;
        chordWasdLeft  = chordWasdRight  = chordWasdUp  = chordWasdDown  = false;
        chordSpace = false;
    }

    // ── Resolution ───────────────────────────────────────────────

    private ResolvedCommand Resolve() {
        Vector2Int pos = getPlayerPos != null ? getPlayerPos() : Vector2Int.zero;

        // A direction is "doubled" if both the arrow AND WASD key for it were pressed
        bool doubleLeft  = chordArrowLeft  && chordWasdLeft;
        bool doubleRight = chordArrowRight && chordWasdRight;
        bool doubleUp    = chordArrowUp    && chordWasdUp;
        bool doubleDown  = chordArrowDown  && chordWasdDown;

        // A direction is present if EITHER arrow or WASD was pressed (but not doubled)
        bool hasLeft  = (chordArrowLeft  || chordWasdLeft)  && !doubleLeft;
        bool hasRight = (chordArrowRight || chordWasdRight) && !doubleRight;
        bool hasUp    = (chordArrowUp    || chordWasdUp)    && !doubleUp;
        bool hasDown  = (chordArrowDown  || chordWasdDown)  && !doubleDown;

        bool hasSpace = chordSpace;

        // Count what we have
        int singleDirs = (hasLeft ? 1 : 0) + (hasRight ? 1 : 0) + (hasUp ? 1 : 0) + (hasDown ? 1 : 0);
        int doubleDirs = (doubleLeft ? 1 : 0) + (doubleRight ? 1 : 0) + (doubleUp ? 1 : 0) + (doubleDown ? 1 : 0);

        // ── Space alone → Attack ──
        if (hasSpace && singleDirs == 0 && doubleDirs == 0) {
            return ResolvedCommand.AttackOnly("Attack");
        }

        // ── Double direction + Space → Row/column specials ──
        if (hasSpace && doubleDirs == 1 && singleDirs == 0) {
            if (doubleLeft) {
                return pos.y == 0
                    ? ResolvedCommand.Special("MittleL", Vector2Int.left)
                    : ResolvedCommand.Special("ZwerL", Vector2Int.left);
            }
            if (doubleRight) {
                return pos.y == 0
                    ? ResolvedCommand.Special("MittleR", Vector2Int.right)
                    : ResolvedCommand.Special("ZwerR", Vector2Int.right);
            }
            if (doubleDown) {
                string name;
                if (pos.x == 0)      name = "SheltieL";
                else if (pos.x == 1) name = "SheltieM";
                else                 name = "SheltieR";
                return ResolvedCommand.Special(name, Vector2Int.down);
            }
            if (doubleUp) {
                return ResolvedCommand.Special("Boar", Vector2Int.up);
            }
        }

        // ── Two different single directions + Space → Diagonal specials ──
        if (hasSpace && singleDirs == 2 && doubleDirs == 0) {
            if (hasLeft && hasUp)
                return ResolvedCommand.Special("UnterR", new Vector2Int(-1, 1));
            if (hasRight && hasUp)
                return ResolvedCommand.Special("UnterL", new Vector2Int(1, 1));
            if (hasLeft && hasDown)
                return ResolvedCommand.Special("ZornR", new Vector2Int(1, -1));
            if (hasRight && hasDown)
                return ResolvedCommand.Special("ZornL", new Vector2Int(-1, -1));
        }

        // ── Double direction alone → Movement ──
        if (!hasSpace && doubleDirs == 1 && singleDirs == 0) {
            if (doubleLeft)
                return ResolvedCommand.Move("MoveLeft", pos + Vector2Int.left);
            if (doubleRight)
                return ResolvedCommand.Move("MoveRight", pos + Vector2Int.right);
            if (doubleUp)
                return ResolvedCommand.Move("MoveUp", pos + Vector2Int.up);
            if (doubleDown)
                return ResolvedCommand.Move("MoveDown", pos + Vector2Int.down);
        }

        // ── Right + Left (single each, no double) → MoveMiddle ──
        if (!hasSpace && hasRight && hasLeft && singleDirs == 2 && doubleDirs == 0) {
            return ResolvedCommand.Move("MoveMiddle", new Vector2Int(1, pos.y));
        }

        Debug.Log("InputBuffer: unrecognized chord");
        return null;
    }
}
