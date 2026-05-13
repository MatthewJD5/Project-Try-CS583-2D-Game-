using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections;

/// <summary>
/// Simple start menu:
///   1. Blank screen
///   2. Title image fades in
///   3. "Press any button" text pulses (fades in and out)
///   4. Any valid input dismisses the menu and starts the level
///
/// Setup in Unity:
///   - Create a Canvas with a full-screen dark background Image
///   - Add an Image for the title PNG (centered, upper area)
///   - Add a Text for "Press any button" (centered, below title)
///   - Drag references into this script's fields
///   - Drag the LevelManager reference
///   - LevelManager should have its own Start() disabled — StartMenu triggers it
/// </summary>
public class StartMenu : MonoBehaviour {

    [Header("UI References")]
    public Image titleImage;
    public Text pressAnyButtonText;
    public GameObject menuCanvas;

    [Header("References")]
    public LevelManager levelManager;

    [Header("Timing")]
    public float titleFadeInDuration  = 2.0f;
    public float titleFadeInDelay     = 0.5f;
    public float textFadeSpeed        = 1.5f;   // how fast the pulse cycles

    private bool menuActive = true;
    private bool titleFadedIn = false;

    void Start() {
        // Hide everything initially
        if (titleImage != null)
            SetAlpha(titleImage, 0f);

        if (pressAnyButtonText != null) {
            pressAnyButtonText.text = "Press any button";
            SetAlpha(pressAnyButtonText, 0f);
        }

        if (menuCanvas != null)
            menuCanvas.SetActive(true);

        // Disable LevelManager until menu is dismissed
        if (levelManager != null)
            levelManager.enabled = false;

        StartCoroutine(FadeInTitle());
    }

    void Update() {
        if (!menuActive) return;

        // Pulse the "Press any button" text
        if (titleFadedIn && pressAnyButtonText != null) {
            float alpha = (Mathf.Sin(Time.time * textFadeSpeed * Mathf.PI) + 1f) / 2f;
            SetAlpha(pressAnyButtonText, alpha);
        }

        // Wait for any valid input
        if (titleFadedIn && AnyInputPressed()) {
            DismissMenu();
        }
    }

    private IEnumerator FadeInTitle() {
        yield return new WaitForSeconds(titleFadeInDelay);

        // Fade in the title image
        if (titleImage != null) {
            float elapsed = 0f;
            while (elapsed < titleFadeInDuration) {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Clamp01(elapsed / titleFadeInDuration);
                SetAlpha(titleImage, alpha);
                yield return null;
            }
            SetAlpha(titleImage, 1f);
        }

        titleFadedIn = true;
    }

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

    private void DismissMenu() {
        menuActive = false;

        // Hide the menu
        if (menuCanvas != null)
            menuCanvas.SetActive(false);

        // Start the level
        if (levelManager != null) {
            levelManager.enabled = true;
            levelManager.BeginLevel();
        }

        Debug.Log("Menu dismissed — starting level.");
    }

    /// <summary>
    /// Re-show the menu from scratch. Called by LevelManager when returning to menu.
    /// </summary>
    public void ResetMenu() {
        menuActive = true;
        titleFadedIn = false;

        if (menuCanvas != null)
            menuCanvas.SetActive(true);

        if (titleImage != null)
            SetAlpha(titleImage, 0f);

        if (pressAnyButtonText != null) {
            pressAnyButtonText.text = "Press any button";
            SetAlpha(pressAnyButtonText, 0f);
        }

        StartCoroutine(FadeInTitle());
    }

    // ── Helpers ──────────────────────────────────────────────

    private void SetAlpha(Image img, float alpha) {
        Color c = img.color;
        img.color = new Color(c.r, c.g, c.b, alpha);
    }

    private void SetAlpha(Text txt, float alpha) {
        Color c = txt.color;
        txt.color = new Color(c.r, c.g, c.b, alpha);
    }
}
