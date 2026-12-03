using System.Collections.Generic;
using UnityEngine;

public class PipePuzzleManager : MonoBehaviour
{
    private const int GridWidth = 5;
    private const float RotationDelay = 3f;
    private static readonly int[] RowOffsets = { -1, 0, 1, 0 };
    private static readonly int[] ColumnOffsets = { 0, 1, 0, -1 };

    [SerializeField] private List<GameObject> Tiles = new List<GameObject>();
    [SerializeField] private Sprite StraightSprite;
    [SerializeField] private Sprite redTeeSprite;
    [SerializeField] private Sprite ArmTileSprite;
    [SerializeField] private Sprite StraightFillSprite;
    [SerializeField] private Sprite blueTeeSprite;
    [SerializeField] private Sprite ArmTileFillSprite;
    public bool PuzzleSolved;

    private readonly List<PipePuzzleTile> tiles = new List<PipePuzzleTile>();
    private readonly List<int> waterSources = new List<int>();
    private readonly List<PipePuzzleTile> connectedPipes = new List<PipePuzzleTile>();
    private readonly Queue<int> pendingTiles = new Queue<int>();
    private bool[] reachable;
    private float rotationTime;

    private void Start()
    {
        if (Tiles.Count != GridWidth * GridWidth)
        {
            Debug.LogError("The pipe puzzle requires 25 tiles in grid order.", this);
            enabled = false;
            return;
        }

        bool hasDestination = false;
        for (int i = 0; i < Tiles.Count; i++)
        {
            PipePuzzleTile tile = Tiles[i] != null ? Tiles[i].GetComponent<PipePuzzleTile>() : null;
            if (tile == null || tiles.Contains(tile))
            {
                Debug.LogError("The pipe puzzle requires a different PipePuzzleTile for each grid position.", this);
                enabled = false;
                return;
            }

            tiles.Add(tile);
            if (tile.watered)
            {
                waterSources.Add(i);
            }
            hasDestination |= tile.EndTile && tile.EndSolutionTile;

            if (!tile.EndTile)
            {
                if (!tile.solutionTile)
                {
                    int shape = Random.Range(0, 3);
                    tile.StraightTile = shape == 0;
                    tile.TTile = shape == 1;
                    tile.ArmTile = shape == 2;
                }
                else if ((tile.StraightTile ? 1 : 0) + (tile.TTile ? 1 : 0) + (tile.ArmTile ? 1 : 0) != 1)
                {
                    Debug.LogError("Each solution pipe must have exactly one pipe shape.", tile);
                    enabled = false;
                    return;
                }
                tile.manualRotationInt = Random.Range(0, 4);
            }

            Sprite pipeSprite = tile.EndTile || tile.StraightTile
                ? StraightSprite : tile.TTile ? redTeeSprite : ArmTileSprite;
            Sprite waterSprite = tile.EndTile || tile.StraightTile
                ? StraightFillSprite : tile.TTile ? blueTeeSprite : ArmTileFillSprite;
            if (!tile.Initialize(this, pipeSprite, waterSprite, i))
            {
                enabled = false;
                return;
            }
        }

        if (waterSources.Count == 0 || !hasDestination)
        {
            Debug.LogError("The pipe puzzle needs a watered source and an end solution tile.", this);
            enabled = false;
            return;
        }

        reachable = new bool[tiles.Count];
        RecalculateWater();
    }

    public void RecalculateWater()
    {
        if (reachable == null || PuzzleSolved)
        {
            return;
        }

        System.Array.Clear(reachable, 0, reachable.Length);
        pendingTiles.Clear();
        foreach (int source in waterSources)
        {
            reachable[source] = true;
            pendingTiles.Enqueue(source);
        }

        while (pendingTiles.Count > 0)
        {
            int current = pendingTiles.Dequeue();
            int row = current / GridWidth;
            int column = current % GridWidth;
            int connections = tiles[current].Connections;
            for (int direction = 0; direction < 4; direction++)
            {
                int nextRow = row + RowOffsets[direction];
                int nextColumn = column + ColumnOffsets[direction];
                if ((connections & (1 << direction)) == 0 ||
                    nextRow < 0 || nextRow >= GridWidth || nextColumn < 0 || nextColumn >= GridWidth)
                {
                    continue;
                }

                int next = nextRow * GridWidth + nextColumn;
                if (!reachable[next] && (tiles[next].Connections & (1 << ((direction + 2) % 4))) != 0)
                {
                    reachable[next] = true;
                    pendingTiles.Enqueue(next);
                }
            }
        }

        connectedPipes.Clear();
        for (int i = 0; i < tiles.Count; i++)
        {
            tiles[i].SetWatered(reachable[i]);
            if (reachable[i] && !tiles[i].EndTile)
            {
                connectedPipes.Add(tiles[i]);
            }
            if (reachable[i] && tiles[i].EndTile && tiles[i].EndSolutionTile)
            {
                PuzzleSolved = true;
            }
        }

        if (connectedPipes.Count == 0)
        {
            rotationTime = 0f;
        }

        if (PuzzleSolved)
        {
            Debug.Log("Puzzle Solved");
        }
    }

    private void Update()
    {
        if (PuzzleSolved || reachable == null || connectedPipes.Count == 0)
        {
            return;
        }

        rotationTime += Time.unscaledDeltaTime;
        if (rotationTime >= RotationDelay)
        {
            rotationTime = 0f;
            connectedPipes[Random.Range(0, connectedPipes.Count)].RotateWithoutRecalculation();
            RecalculateWater();
        }
    }
}
