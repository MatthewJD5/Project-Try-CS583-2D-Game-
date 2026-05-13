using UnityEngine;
using System;

public class GameManager : MonoBehaviour {
    [Header("Grid Settings")]
    public int gridWidth  = 3;
    public int gridHeight = 2;

    [Header("Player Stamina")]
    public int playerLeben    = 5;
    public int playerHoffnung = 5;

    [Header("Auto-Tick")]
    [Tooltip("Seconds between automatic opponent turns when player is frozen")]
    public float autoTickRate = 0.4f;

    [Header("Visuals")]
    public PlayerVisuals playerVisuals;
    public BattleCamera battleCamera;

    private BattleGrid  playerGrid;
    private BattleGrid  opponentGrid;
    private BattlePlayer      player;
    private Opponent    opponent;
    private RuleChecker ruleChecker;
    private InputBuffer inputBuffer;
    private int         turnCount;
    private int         roundCount;
    private float       nextAutoTick;
    private bool        fightActive = false;
    private bool        visualLock  = false;   // true while attack visuals are playing

    // Exposed for visuals
    public BattlePlayer   PlayerEntity   => player;
    public Opponent OpponentEntity => opponent;
    public int      RoundCount     => roundCount;
    public bool     IsFightActive  => fightActive;

    /// <summary>
    /// Fired when the current fight ends. True = player won, False = player lost, null = draw.
    /// </summary>
    public event Action<bool?> OnFightEnd;

    /// <summary>
    /// Fired when a new round starts (both entities ran out of stamina).
    /// </summary>
    public event Action OnRoundRefresh;

    private readonly Vector2Int playerStart   = new Vector2Int(0, 0);
    private readonly Vector2Int opponentStart = new Vector2Int(2, 1);

    void Start() {
        // Create player once — persists across all fights in the level
        playerGrid  = new BattleGrid(gridWidth, gridHeight);
        inputBuffer = new InputBuffer();
        ruleChecker = new RuleChecker();

        player = new BattlePlayer(playerGrid, playerStart, playerLeben, playerHoffnung);
        inputBuffer.SetPositionProvider(() => player.GridPosition);

        // Auto-find visuals if not wired in Inspector
        if (playerVisuals == null)
            playerVisuals = FindFirstObjectByType<PlayerVisuals>();
        if (battleCamera == null)
            battleCamera = FindFirstObjectByType<BattleCamera>();
    }

    /// <summary>
    /// Start a fight against a specific opponent.
    /// Called by LevelManager to begin each wave.
    /// </summary>
    public void StartFight(Opponent newOpponent) {
        opponent = newOpponent;

        // Reset player position and stamina for new fight
        playerGrid.ResetCells();
        player.PlaceAt(playerStart);
        player.ResetFullForNewFight();

        // Reset fight state
        turnCount  = 0;
        roundCount = 1;
        fightActive = true;
        nextAutoTick = Time.time + autoTickRate;

        Debug.Log($"═══ FIGHT START ═══ Player: {player.Leben}/{player.LebenMax}L {player.Hoffnung}H" +
                  $" vs {opponent.GetType().Name}: {opponent.Leben}/{opponent.LebenMax}L {opponent.Hoffnung}H");
    }

    /// <summary>
    /// Stops the current fight. Called internally on win/lose or externally.
    /// </summary>
    public void StopFight() {
        fightActive = false;
    }

    void Update() {
        if (!fightActive) return;

        // Wait for attack visuals to finish before accepting input
        if (visualLock) {
            if (playerVisuals != null && playerVisuals.IsPlayingAttack)
                return;
            visualLock = false;
        }

        // ── Both frozen → new round immediately ──
        if (player.IsFrozen && opponent.IsFrozen) {
            StartNewRound();
            return;
        }

        // ── Player frozen, opponent still active → auto-advance ──
        if (player.IsFrozen && !opponent.IsFrozen) {
            if (Time.time >= nextAutoTick) {
                nextAutoTick = Time.time + autoTickRate;
                ProcessOpponentOnlyTurn();
            }
            return;
        }

        // ── Normal play ──
        inputBuffer.Update();

        ResolvedCommand cmd = inputBuffer.GetResolvedCommand();
        if (cmd == null) return;

        ProcessTurn(cmd);
    }

    private void ProcessOpponentOnlyTurn() {
        opponent.ResetAction();
        opponent.SavePreActionPosition();
        player.SavePreActionPosition();

        opponent.DecideAction();

        // Trigger zoom if opponent attacked
        if (opponent.IsAttacking && battleCamera != null) {
            float duration = playerVisuals != null ? playerVisuals.attackDisplayTime : 0.3f;
            battleCamera.TriggerAttackZoom(duration);
        }

        turnCount++;

        TurnOutcome outcome = ruleChecker.CheckAndApply(player, opponent);

        Debug.Log($"[Round {roundCount} Turn {turnCount}] Player FROZEN" +
                  $" | Opponent @ {opponent.GridPosition} Atk:{opponent.IsAttacking}" +
                  $" H:{opponent.Hoffnung} L:{opponent.Leben}/{opponent.LebenMax}" +
                  $" {(opponent.IsFrozen ? "FROZEN" : "")}" +
                  $" | {outcome}");

        HandleOutcome(outcome);
    }

    private void ProcessTurn(ResolvedCommand cmd) {
        player.ResetAction();
        opponent.ResetAction();

        player.SavePreActionPosition();
        opponent.SavePreActionPosition();

        player.ExecuteCommand(cmd);
        opponent.DecideAction();

        // Trigger attack visuals
        TriggerAttackVisuals(cmd.MoveName);

        turnCount++;

        TurnOutcome outcome = ruleChecker.CheckAndApply(player, opponent);

        Debug.Log($"[Round {roundCount} Turn {turnCount}] {cmd.MoveName}" +
                  $" | Player @ {player.GridPosition} Atk:{player.IsAttacking}" +
                  $" H:{player.Hoffnung} L:{player.Leben}/{player.LebenMax}" +
                  $" {(player.IsFrozen ? "FROZEN" : "")}" +
                  $" | Opponent @ {opponent.GridPosition} Atk:{opponent.IsAttacking}" +
                  $" H:{opponent.Hoffnung} L:{opponent.Leben}/{opponent.LebenMax}" +
                  $" {(opponent.IsFrozen ? "FROZEN" : "")}" +
                  $" | {outcome}");

        HandleOutcome(outcome);
    }

    /// <summary>
    /// Triggers attack visuals (sprite swap + zoom) when either entity attacks.
    /// Locks input until the visual finishes.
    /// </summary>
    private void TriggerAttackVisuals(string playerMoveName) {
        bool anyAttack = player.IsAttacking || opponent.IsAttacking;
        if (!anyAttack) {
            Debug.Log("TriggerAttackVisuals: no attack this turn.");
            return;
        }

        Debug.Log($"TriggerAttackVisuals: playerAtk={player.IsAttacking} oppAtk={opponent.IsAttacking}" +
                  $" move={playerMoveName} origin={player.AttackOrigin} pos={player.GridPosition}" +
                  $" playerVisuals={playerVisuals != null} battleCamera={battleCamera != null}");

        bool isSpecial = player.IsAttacking
                      && player.GridPosition != player.AttackOrigin;

        float duration = playerVisuals != null ? playerVisuals.attackDisplayTime : 0.3f;

        if (isSpecial && playerVisuals != null)
            duration += playerVisuals.shiftDelay;

        // Player attack sprite
        if (player.IsAttacking && playerVisuals != null) {
            Debug.Log($"TriggerAttackVisuals: calling PlayAttack({playerMoveName}, {player.AttackOrigin}, {isSpecial})");
            playerVisuals.PlayAttack(playerMoveName, player.AttackOrigin, isSpecial);
        }

        // Zoom both sprites
        if (battleCamera != null) {
            battleCamera.TriggerAttackZoom(duration);
        }

        visualLock = true;
    }

    private void HandleOutcome(TurnOutcome outcome) {
        switch (outcome) {
            case TurnOutcome.Continue:
                break;

            case TurnOutcome.Clash:
                Debug.Log("CLASH — both on the same relative cell!");
                break;

            case TurnOutcome.RoundRefresh:
                StartNewRound();
                break;

            case TurnOutcome.PlayerWin:
                Debug.Log("Player wins the fight!");
                fightActive = false;
                OnFightEnd?.Invoke(true);
                break;

            case TurnOutcome.OpponentWin:
                Debug.Log("Opponent wins the fight!");
                fightActive = false;
                OnFightEnd?.Invoke(false);
                break;

            case TurnOutcome.Draw:
                Debug.Log("Draw!");
                fightActive = false;
                OnFightEnd?.Invoke(null);
                break;
        }
    }

    private void StartNewRound() {
        if (player.IsDefeated && opponent.IsDefeated) {
            Debug.Log("Draw — both fighters are defeated!");
            fightActive = false;
            OnFightEnd?.Invoke(null);
            return;
        }
        if (player.IsDefeated) {
            Debug.Log("Opponent wins — player has no Leben left!");
            fightActive = false;
            OnFightEnd?.Invoke(false);
            return;
        }
        if (opponent.IsDefeated) {
            Debug.Log("Player wins — opponent has no Leben left!");
            fightActive = false;
            OnFightEnd?.Invoke(true);
            return;
        }

        roundCount++;

        player.RefreshStamina();
        opponent.RefreshStamina();

        player.ResetAction();
        opponent.ResetAction();

        turnCount = 0;
        nextAutoTick = Time.time + autoTickRate;

        Debug.Log($"═══ ROUND {roundCount} START ═══" +
                  $" | Player L:{player.Leben}/{player.LebenMax} H:{player.Hoffnung}" +
                  $" | Opponent L:{opponent.Leben}/{opponent.LebenMax} H:{opponent.Hoffnung}");

        OnRoundRefresh?.Invoke();
    }
}
