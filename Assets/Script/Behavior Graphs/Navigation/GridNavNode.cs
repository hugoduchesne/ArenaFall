using System;
using UnityEngine;

[Serializable]
public class GridNavNode
{
    public int Id;
    public Vector3 WorldPosition;
    public Vector2Int GridCoord;

    public GridNavNode(int id, Vector3 worldPosition, Vector2Int gridCoord)
    {
        Id = id;
        WorldPosition = worldPosition;
        GridCoord = gridCoord;
    }
}