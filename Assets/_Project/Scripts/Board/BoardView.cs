using UnityEngine;

namespace Chatan.Board
{
    // Draws a generated board: one piece per tile, vertex and edge.
    public class BoardView : MonoBehaviour
    {
        [SerializeField] private int seed = 42;
        [SerializeField] private float hexSize = 1f;
        [SerializeField] private GameObject tilePrefab;
        [SerializeField] private GameObject vertexPrefab;
        [SerializeField] private GameObject edgePrefab;

        public BoardGraph Board { get; private set; }

        private void Awake()
        {
            Board = BoardGenerator.Generate(seed);
            Mesh hex = HexMesh.Create(hexSize * 0.95f);   // a bit smaller, so there is a gap between tiles

            foreach (Tile tile in Board.Tiles)
            {
                GameObject piece = Instantiate(tilePrefab, transform);
                piece.GetComponent<MeshFilter>().sharedMesh = hex;
                piece.GetComponent<MeshCollider>().sharedMesh = hex;
                piece.name = $"Tile_{tile.Id}";
                piece.transform.localPosition = HexLayout.HexToWorld(tile.Coord, hexSize);
                piece.GetComponent<Renderer>().material.color = ColorOf(tile.Terrain);
            }

            foreach (Vertex vertex in Board.Vertices)
            {
                GameObject piece = Instantiate(vertexPrefab, transform);
                piece.name = $"Vertex_{vertex.Id}";
                piece.transform.localPosition = HexLayout.CornerToWorld(vertex.Coord, hexSize);
            }

            foreach (Edge edge in Board.Edges)
            {
                Vector3 a = HexLayout.CornerToWorld(Board.Vertices[edge.VertexA].Coord, hexSize);
                Vector3 b = HexLayout.CornerToWorld(Board.Vertices[edge.VertexB].Coord, hexSize);

                GameObject piece = Instantiate(edgePrefab, transform);
                piece.name = $"Edge_{edge.Id}";
                piece.transform.localPosition = HexLayout.SideToWorld(a,b);
                piece.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            }
        }

        private static Color ColorOf(TerrainType terrain)
        {
            switch (terrain)
            {
                case TerrainType.Forest:
                    return new Color(0.13f, 0.45f, 0.2f);
                case TerrainType.Hills:
                    return new Color(0.75f, 0.35f, 0.20f);
                case TerrainType.Pasture:
                    return new Color(0.55f, 0.80f, 0.35f);
                case TerrainType.Fields:
                    return new Color(0.95f, 0.80f, 0.30f);
                case TerrainType.Mountains:
                    return new Color(0.55f, 0.55f, 0.60f);
                default: return new Color(0.9f, 0.82f, 0.55f);   // desert
            }
        }
    }
}