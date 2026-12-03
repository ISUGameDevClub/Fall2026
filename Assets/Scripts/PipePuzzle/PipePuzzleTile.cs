using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PipePuzzleTile : MonoBehaviour
{
    public bool watered;
    public List<GameObject> ConnectingTiles = new List<GameObject>();
    public bool EndTile;
    public bool EndSolutionTile;
    public bool StraightTile, TTile, ArmTile, solutionTile;
    public List<GameObject> Tiles = new List<GameObject>();
    public GameObject Child;
    public int TilesX;
    public int EndTileRotateX;
    public int manualRotationInt;
    public int lastRotatInt;

    private PipePuzzleManager manager;
    private Image waterImage;

    internal int Connections
    {
        get
        {
            if (EndTile)
            {
                return 1 << ((2 - EndTileRotateX + 4) % 4);
            }

            int connections = StraightTile ? 10 : TTile ? 14 : 12;
            for (int i = 0; i < manualRotationInt; i++)
            {
                connections = (connections >> 1) | ((connections & 1) << 3);
            }
            return connections;
        }
    }

    internal bool Initialize(PipePuzzleManager puzzle, Sprite pipeSprite, Sprite waterSprite, int index)
    {
        Image pipeImage = GetComponent<Image>();
        waterImage = Child != null ? Child.GetComponent<Image>() : null;
        if (pipeImage == null || waterImage == null || pipeSprite == null || waterSprite == null)
        {
            Debug.LogError("Pipe tiles require a pipe image, water image, and matching sprites.", this);
            return false;
        }

        manager = puzzle;
        TilesX = index;
        pipeImage.sprite = pipeSprite;
        if (EndTile)
        {
            pipeImage.color = Color.black;
        }
        waterImage.sprite = waterSprite;
        waterImage.type = Image.Type.Simple;
        waterImage.color = EndTile ? Color.black : Color.white;
        waterImage.raycastTarget = false;
        waterImage.enabled = false;
        UpdateRotation();
        return true;
    }

    internal void SetWatered(bool isWatered)
    {
        watered = isWatered;
        waterImage.enabled = isWatered;
    }

    internal void RotateWithoutRecalculation()
    {
        manualRotationInt = (manualRotationInt + 1) % 4;
        UpdateRotation();
    }

    public void Rotate()
    {
        if (EndTile || manager == null || manager.PuzzleSolved)
        {
            return;
        }

        RotateWithoutRecalculation();
        manager.RecalculateWater();
    }

    private void UpdateRotation()
    {
        float angle = EndTile
            ? (EndTileRotateX % 2 == 0 ? 0f : 90f)
            : manualRotationInt * 90f + (StraightTile ? 90f : 0f);
        transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}
