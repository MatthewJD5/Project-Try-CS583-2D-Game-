using UnityEngine;

public enum CellType { Empty, Wall, DamageZone, HealZone }

public class GridCell {
    public Vector2Int Position;
    public CellType Type;
    public Entity Occupant;

    public GridCell(Vector2Int pos) {
        Position = pos;
        Type = CellType.Empty;
        Occupant = null;
    }
}
