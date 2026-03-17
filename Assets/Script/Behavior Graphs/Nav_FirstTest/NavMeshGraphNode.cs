using System;
using UnityEngine;

[Serializable]
public class NavMeshGraphNode
{
    public int Id;
    public Vector3 Position;
    public int VertexA;
    public int VertexB;
    public int VertexC;

    public NavMeshGraphNode(int id, Vector3 position, int vertexA, int vertexB, int vertexC)
    {
        Id = id;
        Position = position;
        VertexA = vertexA;
        VertexB = vertexB;
        VertexC = vertexC;
    }
}