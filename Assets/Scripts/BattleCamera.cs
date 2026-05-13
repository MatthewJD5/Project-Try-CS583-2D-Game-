using UnityEngine;

/// <summary>
/// Positions the player and opponent sprites on screen based on the
/// player's grid COLUMN only. The screen is divided into 3 horizontal zones.
///
/// Grid row (up/down) has NO visual effect — both sprites stay at
/// fixed vertical positions. Only column (left/middle/right) matters.
///
/// The opponent always mirrors horizontally:
///   Player col 0 (left)   → Opponent col 2 (right)
///   Player col 1 (middle) → Opponent col 1 (middle)
///   Player col 2 (right)  → Opponent col 0 (left)
/// </summary>
public class BattleCamera : MonoBehaviour {

    [Header("References")]
    public Transform playerTransform;
    public Transform opponentTransform;
    public GameManager gameManager;
    public PlayerVisuals playerVisuals;

    [Header("Screen Bounds (World Units)")]
    [Tooltip("Left edge of the playable area")]
    public float screenLeft  = -3.5f;
    [Tooltip("Right edge of the playable area")]
    public float screenRight =  3.5f;

    [Header("Vertical Positions (Fixed)")]
    [Tooltip("Player's fixed Y position on screen")]
    public float playerY   = -2.0f;
    [Tooltip("Opponent's fixed Y position on screen")]
    public float opponentY =  2.0f;

    [Header("Movement")]
    [Tooltip("How fast sprites slide to their target position")]
    public float slideSpeed = 8f;

    [Header("Offset")]
    [Tooltip("Horizontal offset to push player left and opponent right within their zone")]
    public float horizontalNudge = 0.5f;

    [Header("Attack Zoom")]
    [Tooltip("Scale multiplier during attack emphasis")]
    public float zoomScale = 1.3f;
    [Tooltip("How fast the zoom snaps in and out")]
    public float zoomSpeed = 12f;

    private Vector3 playerTarget;
    private Vector3 opponentTarget;
    private Vector3 playerBaseScale;
    private Vector3 opponentBaseScale;
    private bool isZooming;
    private float zoomTimer;
    private float zoomDuration;

    void Start() {
        if (playerTransform != null)
            playerBaseScale = playerTransform.localScale;
        if (opponentTransform != null)
            opponentBaseScale = opponentTransform.localScale;
    }

    /// <summary>
    /// Trigger the attack zoom on both sprites. Call from GameManager when an attack happens.
    /// </summary>
    public void TriggerAttackZoom(float duration) {
        isZooming = true;
        zoomTimer = 0f;
        zoomDuration = duration;
    }

    /// <summary>
    /// Returns the horizontal center of a column zone (0, 1, or 2).
    /// </summary>
    private float GetColumnCenter(int col) {
        float totalWidth = screenRight - screenLeft;
        float zoneWidth  = totalWidth / 3f;
        return screenLeft + zoneWidth * col + zoneWidth * 0.5f;
    }

    void LateUpdate() {
        if (gameManager == null || gameManager.PlayerEntity == null) return;

        // Use visual override during attacks, actual position otherwise
        int playerCol;
        if (playerVisuals != null && playerVisuals.VisualColumnOverride >= 0)
            playerCol = playerVisuals.VisualColumnOverride;
        else
            playerCol = gameManager.PlayerEntity.GridPosition.x;

        int opponentCol = 2 - playerCol; // mirror horizontally

        float playerX   = GetColumnCenter(playerCol)   - horizontalNudge;
        float opponentX = GetColumnCenter(opponentCol) + horizontalNudge;

        playerTarget   = new Vector3(playerX,   playerY,   0f);
        opponentTarget = new Vector3(opponentX, opponentY, 0f);

        // Slide positions
        if (playerTransform != null)
            playerTransform.localPosition = Vector3.Lerp(
                playerTransform.localPosition, playerTarget, slideSpeed * Time.deltaTime);

        if (opponentTransform != null)
            opponentTransform.localPosition = Vector3.Lerp(
                opponentTransform.localPosition, opponentTarget, slideSpeed * Time.deltaTime);

        // Handle zoom
        UpdateZoom();
    }

    private void UpdateZoom() {
        if (isZooming) {
            zoomTimer += Time.deltaTime;

            // Zoom in for the first half, out for the second half
            float halfDuration = zoomDuration * 0.5f;
            float t;

            if (zoomTimer < halfDuration) {
                // Zooming in
                t = zoomTimer / halfDuration;
            } else {
                // Zooming out
                t = 1f - ((zoomTimer - halfDuration) / halfDuration);
            }

            t = Mathf.Clamp01(t);
            float scale = Mathf.Lerp(1f, zoomScale, t);

            if (playerTransform != null)
                playerTransform.localScale = playerBaseScale * scale;
            if (opponentTransform != null)
                opponentTransform.localScale = opponentBaseScale * scale;

            if (zoomTimer >= zoomDuration) {
                isZooming = false;
                // Snap back to exact base scale
                if (playerTransform != null)
                    playerTransform.localScale = playerBaseScale;
                if (opponentTransform != null)
                    opponentTransform.localScale = opponentBaseScale;
            }
        }
    }

    /// <summary>
    /// Instantly snap both sprites to their positions (skip the slide).
    /// </summary>
    public void SnapToPositions() {
        if (gameManager == null || gameManager.PlayerEntity == null) return;

        int playerCol   = gameManager.PlayerEntity.GridPosition.x;
        int opponentCol = 2 - playerCol;

        if (playerTransform != null)
            playerTransform.localPosition = new Vector3(
                GetColumnCenter(playerCol) - horizontalNudge, playerY, 0f);

        if (opponentTransform != null)
            opponentTransform.localPosition = new Vector3(
                GetColumnCenter(opponentCol) + horizontalNudge, opponentY, 0f);
    }
}
