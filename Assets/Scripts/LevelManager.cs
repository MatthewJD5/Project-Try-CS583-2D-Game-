using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections;

/// <summary>
/// Controls the flow of a level:
///   1. Intro — both sprites slide in, text fades in/out, then fight begins
///   2. Fight — single enemy (Knight)
///   3. Victory — "Level Complete", cutscene plays, press any button → main menu
///   4. Defeat — "Defeated...", press any button → restart level
/// </summary>
public class LevelManager : MonoBehaviour {

    [Header("References")]
    public GameManager gameManager;
    public StartMenu startMenu;
    public GameObject levelCanvas;
    public Text introText;
    public Text promptText;
    public GameObject playerSprite;
    public GameObject opponentSprite;

    [Header("Stamina Trackers")]
    public StaminaTracker playerStaminaTracker;
    public StaminaTracker opponentStaminaTracker;

    [Header("Grid Trackers")]
    public GridTracker playerGridTracker;
    public GridTracker opponentGridTracker;

    [Header("Background")]
    public SpriteRenderer backgroundRenderer;
    public Sprite backgroundSprite;

    [Header("Intro Settings")]
    public float introSlideInDuration  = 1.0f;
    public float delayAfterSlideIn     = 0.5f;
    public float introTextFadeInTime   = 0.5f;
    public float introTextDisplayTime  = 2.0f;
    public float introTextFadeOutTime  = 0.5f;
    public float delayBeforeFight      = 0.5f;

    [Header("End Screens")]
    public float endTextFadeInTime     = 0.5f;
    public float endTextDisplayTime    = 2.0f;
    public float cutsceneDuration      = 3.0f;
    public float promptFadeSpeed       = 1.5f;

    [Header("Screen Text (set in Inspector)")]
    [Tooltip("Text shown after defeating the enemy")]
    public string victoryHeaderText    = "Level Complete";
    [Tooltip("Text shown after cutscene, before returning to menu")]
    public string victoryFinalText     = "Victory";
    [Tooltip("Text shown when the player is defeated")]
    public string defeatHeaderText     = "Defeated...";
    [Tooltip("Text shown on end screens to prompt input")]
    public string promptButtonText     = "Press any button";

    private enum LevelState { Intro, Fighting, Victory, Defeat, WaitingForInput }
#pragma warning disable CS0414
    private LevelState state;
#pragma warning restore CS0414

    private BattleGrid opponentGrid;
    private readonly Vector2Int opponentStart = new Vector2Int(2, 1);

    private bool waitingForRestart;
    private bool waitingForMenu;
    private string savedIntroText;

    private bool initialized = false;

    void Awake() {
        // Save original text content before clearing
        if (introText != null) savedIntroText = introText.text;

        // Hide and clear everything FIRST — before anything that could fail
        if (levelCanvas != null) levelCanvas.SetActive(false);
        if (introText != null) {
            introText.text = "";
            introText.gameObject.SetActive(false);
        }
        if (promptText != null) {
            promptText.text = "";
            promptText.gameObject.SetActive(false);
        }
        if (playerSprite != null) playerSprite.SetActive(false);
        if (opponentSprite != null) opponentSprite.SetActive(false);
        if (playerStaminaTracker != null) playerStaminaTracker.gameObject.SetActive(false);
        if (opponentStaminaTracker != null) opponentStaminaTracker.gameObject.SetActive(false);
        if (playerGridTracker != null) playerGridTracker.gameObject.SetActive(false);
        if (opponentGridTracker != null) opponentGridTracker.gameObject.SetActive(false);

        // Game setup
        if (gameManager != null) {
            opponentGrid = new BattleGrid(gameManager.gridWidth, gameManager.gridHeight);
            gameManager.OnFightEnd += OnFightEnd;
            gameManager.OnRoundRefresh += OnRoundRefresh;
        } else {
            Debug.LogError("LevelManager: GameManager is not wired!");
        }
    }

    /// <summary>
    /// Call this to start the level. Called by StartMenu after dismissing.
    /// Do NOT auto-start in OnEnable — that fires before the menu can hide.
    /// </summary>
    public void BeginLevel() {
        // Clear and hide text BEFORE showing canvas to prevent flash
        if (introText != null) {
            introText.text = "";
            introText.gameObject.SetActive(false);
        }
        if (promptText != null) {
            promptText.text = "";
            promptText.gameObject.SetActive(false);
        }
        if (opponentSprite != null) opponentSprite.SetActive(false);
        if (playerSprite != null) playerSprite.SetActive(false);
        if (playerStaminaTracker != null) playerStaminaTracker.gameObject.SetActive(false);
        if (opponentStaminaTracker != null) opponentStaminaTracker.gameObject.SetActive(false);
        if (playerGridTracker != null) playerGridTracker.gameObject.SetActive(false);
        if (opponentGridTracker != null) opponentGridTracker.gameObject.SetActive(false);

        // Now show canvas
        if (levelCanvas != null) levelCanvas.SetActive(true);

        // Set background (restore from end screen)
        if (backgroundRenderer != null) {
            if (backgroundSprite != null) {
                backgroundRenderer.sprite = backgroundSprite;
                backgroundRenderer.color = Color.white; // white tint so image shows correctly
            } else {
                backgroundRenderer.sprite = null;
                backgroundRenderer.color = Color.black; // no image, solid black
            }
        }

        waitingForRestart = false;
        waitingForMenu = false;

        StopAllCoroutines();
        StartCoroutine(PlayIntro());
    }

    void Update() {
        // Pulse the prompt text when visible
        if (promptText != null && promptText.gameObject.activeSelf) {
            float alpha = (Mathf.Sin(Time.time * promptFadeSpeed * Mathf.PI) + 1f) / 2f;
            SetTextAlpha(promptText, alpha);
        }

        // Wait for input on end screens
        if ((waitingForRestart || waitingForMenu) && AnyInputPressed()) {
            if (waitingForRestart) {
                waitingForRestart = false;
                RestartLevel();
            }
            else if (waitingForMenu) {
                waitingForMenu = false;
                ReturnToMenu();
            }
        }
    }

    void OnDestroy() {
        if (gameManager != null) {
            gameManager.OnFightEnd -= OnFightEnd;
            gameManager.OnRoundRefresh -= OnRoundRefresh;
        }
    }

    // ── Background ─────────────────────────────────────────────

    public void SetBackground(Sprite newBackground) {
        backgroundSprite = newBackground;
        if (backgroundRenderer != null)
            backgroundRenderer.sprite = newBackground;
    }

    // ── Intro ──────────────────────────────────────────────────

    private IEnumerator PlayIntro() {
        state = LevelState.Intro;
        Debug.Log("PlayIntro: started");

        // Slide BOTH sprites in at the same time
        if (playerSprite != null)
            playerSprite.SetActive(true);
        if (opponentSprite != null)
            opponentSprite.SetActive(true);

        Coroutine playerSlide = null;
        Coroutine opponentSlide = null;

        if (playerSprite != null)
            playerSlide = StartCoroutine(
                SlideIn(playerSprite, new Vector3(-8, 0, 0), Vector3.zero, introSlideInDuration));

        if (opponentSprite != null)
            opponentSlide = StartCoroutine(
                SlideIn(opponentSprite, new Vector3(8, 0, 0), Vector3.zero, introSlideInDuration));

        if (playerSlide != null) yield return playerSlide;
        if (opponentSlide != null) yield return opponentSlide;

        Debug.Log("PlayIntro: slides complete");

        yield return new WaitForSeconds(delayAfterSlideIn);

        Debug.Log($"PlayIntro: introText null={introText == null} | levelCanvas null={levelCanvas == null}" +
                  $" | levelCanvas active={levelCanvas?.activeSelf}");

        // Text fades in, holds, then fades out
        if (introText != null) {
            introText.text = savedIntroText;
            introText.gameObject.SetActive(true);
            SetTextAlpha(introText, 0f);

            Debug.Log($"PlayIntro: text activated, parent active={introText.transform.parent?.gameObject.activeSelf}" +
                      $" | canvas active={levelCanvas?.activeSelf}");

            yield return StartCoroutine(FadeText(introText, 0f, 1f, introTextFadeInTime));
            Debug.Log("PlayIntro: text faded in");

            yield return new WaitForSeconds(introTextDisplayTime);

            yield return StartCoroutine(FadeText(introText, 1f, 0f, introTextFadeOutTime));
            Debug.Log("PlayIntro: text faded out");

            introText.gameObject.SetActive(false);
        } else {
            Debug.LogWarning("PlayIntro: introText is NULL — not wired in Inspector!");
        }

        yield return new WaitForSeconds(delayBeforeFight);

        // Start the fight
        StartFight();

        // Show and fill stamina trackers
        if (playerStaminaTracker != null) {
            playerStaminaTracker.gameObject.SetActive(true);
            playerStaminaTracker.RebuildIcons();
            playerStaminaTracker.PlayFillAnimation();
        }
        if (opponentStaminaTracker != null) {
            opponentStaminaTracker.gameObject.SetActive(true);
            opponentStaminaTracker.RebuildIcons();
            yield return opponentStaminaTracker.PlayFillAnimation();
        }

        // Show grid trackers
        if (playerGridTracker != null) playerGridTracker.gameObject.SetActive(true);
        if (opponentGridTracker != null) opponentGridTracker.gameObject.SetActive(true);
    }

    // ── Fight ──────────────────────────────────────────────────

    private void StartFight() {
        opponentGrid.ResetCells();
        BattlePlayer player = gameManager.PlayerEntity;
        Opponent enemy = new Knight(opponentGrid, opponentStart, player);

        Debug.Log($"═══ FIGHT: {enemy.GetType().Name} ═══");

        state = LevelState.Fighting;
        gameManager.StartFight(enemy);
    }

    private void OnFightEnd(bool? playerWon) {
        if (playerWon == true) {
            Debug.Log("Knight defeated!");
            StartCoroutine(PlayVictory());
        }
        else {
            Debug.Log("Player was defeated...");
            StartCoroutine(PlayDefeat());
        }
    }

    private void OnRoundRefresh() {
        // Rebuild and refill trackers when a new round starts
        if (playerStaminaTracker != null) {
            playerStaminaTracker.RebuildIcons();
            playerStaminaTracker.PlayFillAnimation();
        }
        if (opponentStaminaTracker != null) {
            opponentStaminaTracker.RebuildIcons();
            opponentStaminaTracker.PlayFillAnimation();
        }
    }

    // ── Victory ────────────────────────────────────────────────

    private IEnumerator PlayVictory() {
        state = LevelState.Victory;

        Debug.Log("═══ LEVEL COMPLETE ═══");

        // Hide all game elements
        if (playerSprite != null) playerSprite.SetActive(false);
        if (opponentSprite != null) opponentSprite.SetActive(false);
        if (playerStaminaTracker != null) playerStaminaTracker.gameObject.SetActive(false);
        if (opponentStaminaTracker != null) opponentStaminaTracker.gameObject.SetActive(false);
        if (playerGridTracker != null) playerGridTracker.gameObject.SetActive(false);
        if (opponentGridTracker != null) opponentGridTracker.gameObject.SetActive(false);

        // Black out the background
        if (backgroundRenderer != null) {
            backgroundRenderer.sprite = null;
            backgroundRenderer.color = Color.black;
        }

        // Brief pause before text appears
        yield return new WaitForSeconds(0.5f);

        // Show victory header
        if (introText != null) {
            introText.gameObject.SetActive(true);
            introText.text = victoryHeaderText;
            SetTextAlpha(introText, 0f);
            yield return StartCoroutine(FadeText(introText, 0f, 1f, endTextFadeInTime));
        }

        yield return new WaitForSeconds(endTextDisplayTime);

        // Fade out victory header
        if (introText != null) {
            yield return StartCoroutine(FadeText(introText, 1f, 0f, endTextFadeInTime));
            introText.gameObject.SetActive(false);
        }

        // Play cutscene placeholder
        Debug.Log("Playing cutscene...");
        // TODO: Replace this with actual cutscene playback
        yield return new WaitForSeconds(cutsceneDuration);
        Debug.Log("Cutscene finished.");

        // Show final victory text and prompt
        if (introText != null) {
            introText.gameObject.SetActive(true);
            introText.text = victoryFinalText;
            SetTextAlpha(introText, 1f);
        }

        if (promptText != null) {
            promptText.gameObject.SetActive(true);
            promptText.text = promptButtonText;
        }

        state = LevelState.WaitingForInput;
        waitingForMenu = true;
    }

    // ── Defeat ─────────────────────────────────────────────────

    private IEnumerator PlayDefeat() {
        state = LevelState.Defeat;

        Debug.Log("═══ DEFEAT ═══");

        // Hide all game elements
        if (playerSprite != null) playerSprite.SetActive(false);
        if (opponentSprite != null) opponentSprite.SetActive(false);
        if (playerStaminaTracker != null) playerStaminaTracker.gameObject.SetActive(false);
        if (opponentStaminaTracker != null) opponentStaminaTracker.gameObject.SetActive(false);
        if (playerGridTracker != null) playerGridTracker.gameObject.SetActive(false);
        if (opponentGridTracker != null) opponentGridTracker.gameObject.SetActive(false);

        // Black out the background
        if (backgroundRenderer != null) {
            backgroundRenderer.sprite = null;
            backgroundRenderer.color = Color.black;
        }

        // Brief pause before text appears
        yield return new WaitForSeconds(0.5f);

        // Show defeat header
        if (introText != null) {
            introText.gameObject.SetActive(true);
            introText.text = defeatHeaderText;
            SetTextAlpha(introText, 0f);
            yield return StartCoroutine(FadeText(introText, 0f, 1f, endTextFadeInTime));
        }

        yield return new WaitForSeconds(endTextDisplayTime);

        // Show prompt to restart
        if (promptText != null) {
            promptText.gameObject.SetActive(true);
            promptText.text = promptButtonText;
        }

        state = LevelState.WaitingForInput;
        waitingForRestart = true;
    }

    // ── Restart / Menu ─────────────────────────────────────────

    private void RestartLevel() {
        Debug.Log("Restarting level...");

        StopAllCoroutines();
        gameManager.StopFight();

        BeginLevel();
    }

    private void ReturnToMenu() {
        Debug.Log("Returning to main menu...");

        StopAllCoroutines();

        // Hide everything
        if (introText != null) introText.gameObject.SetActive(false);
        if (promptText != null) promptText.gameObject.SetActive(false);
        if (playerSprite != null) playerSprite.SetActive(false);
        if (opponentSprite != null) opponentSprite.SetActive(false);
        if (playerStaminaTracker != null) playerStaminaTracker.gameObject.SetActive(false);
        if (opponentStaminaTracker != null) opponentStaminaTracker.gameObject.SetActive(false);
        if (playerGridTracker != null) playerGridTracker.gameObject.SetActive(false);
        if (opponentGridTracker != null) opponentGridTracker.gameObject.SetActive(false);
        if (levelCanvas != null) levelCanvas.SetActive(false);

        gameManager.StopFight();

        // Disable this LevelManager and re-enable StartMenu
        if (startMenu != null) {
            startMenu.gameObject.SetActive(true);
            startMenu.enabled = true;
            startMenu.ResetMenu();
        }

        this.enabled = false;
    }

    // ── Input Detection ────────────────────────────────────────

    private bool AnyInputPressed() {
        Keyboard kb = Keyboard.current;
        if (kb == null) return false;

        return kb.leftArrowKey.wasPressedThisFrame
            || kb.rightArrowKey.wasPressedThisFrame
            || kb.upArrowKey.wasPressedThisFrame
            || kb.downArrowKey.wasPressedThisFrame
            || kb.aKey.wasPressedThisFrame
            || kb.dKey.wasPressedThisFrame
            || kb.wKey.wasPressedThisFrame
            || kb.sKey.wasPressedThisFrame
            || kb.spaceKey.wasPressedThisFrame
            || kb.leftShiftKey.wasPressedThisFrame
            || kb.rightShiftKey.wasPressedThisFrame;
    }

    // ── Animation Helpers ──────────────────────────────────────

    private IEnumerator SlideIn(GameObject obj, Vector3 from, Vector3 to, float duration) {
        Transform t = obj.transform;
        t.localPosition = from;
        float elapsed = 0f;

        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            float lerp = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            t.localPosition = Vector3.Lerp(from, to, lerp);
            yield return null;
        }

        t.localPosition = to;
    }

    private IEnumerator FadeText(Text text, float startAlpha, float endAlpha, float duration) {
        Color c = text.color;
        float elapsed = 0f;

        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(startAlpha, endAlpha, elapsed / duration);
            text.color = new Color(c.r, c.g, c.b, alpha);
            yield return null;
        }

        text.color = new Color(c.r, c.g, c.b, endAlpha);
    }

    private void SetTextAlpha(Text text, float alpha) {
        Color c = text.color;
        text.color = new Color(c.r, c.g, c.b, alpha);
    }
}
