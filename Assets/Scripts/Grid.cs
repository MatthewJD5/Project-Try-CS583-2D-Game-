using UnityEngine;

public class BattleGrid {
    public int Width  { get; private set; }
    public int Height { get; private set; }
    private GridCell[,] cells;

    public BattleGrid(int width, int height) {
        Width  = width;
        Height = height;
        cells  = new GridCell[width, height];
        InitializeCells();
    }

    private void InitializeCells() {
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                cells[x, y] = new GridCell(new Vector2Int(x, y));
    }

    public GridCell GetCell(Vector2Int pos) => cells[pos.x, pos.y];

    public bool IsInBounds(Vector2Int pos) =>
        pos.x >= 0 && pos.x < Width && pos.y >= 0 && pos.y < Height;

    public void MoveEntity(Vector2Int from, Vector2Int to, Entity entity) {
        GetCell(from).Occupant = null;
        GetCell(to).Occupant   = entity;
    }

    /// <summary>
    /// Clears all occupants and resets cell types for a new round.
    /// </summary>
    public void ResetCells() {
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++) {
                cells[x, y].Occupant = null;
                cells[x, y].Type = CellType.Empty;
            }
    }
}
