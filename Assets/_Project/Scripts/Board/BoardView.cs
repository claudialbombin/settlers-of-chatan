using TMPro;
using UnityEngine;
using Chatan.Core;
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
        [SerializeField] private TextMeshPro labelPrefab;
        [SerializeField] private GameObject robberPrefab;

        // The pieces by id, so Refresh can find them again.
        private GameObject[] _tilePieces;
        private GameObject[] _vertexPieces;
        private GameObject[] _edgePieces;
        private GameObject _robber;
        public BoardGraph Board { get; private set; }
        private static readonly Color HighlightColor = new Color(1f, 0.85f, 0.1f);
        private int _layer;
        private void Awake()
        {
            _layer = LayerMask.NameToLayer(BoardClickTarget.LayerName);
            Board = BoardGenerator.Generate(seed);
            _tilePieces = new GameObject[Board.Tiles.Count];
            _vertexPieces = new GameObject[Board.Vertices.Count];
            _edgePieces = new GameObject[Board.Edges.Count];
            Mesh hex = HexMesh.Create(hexSize * 0.95f);   // a bit smaller, so there is a gap between tiles

            foreach (Tile tile in Board.Tiles)
            {
                GameObject piece = Instantiate(tilePrefab, transform);
                piece.GetComponent<MeshFilter>().sharedMesh = hex;
                piece.GetComponent<MeshCollider>().sharedMesh = hex;
                piece.name = $"Tile_{tile.Id}";
                piece.transform.localPosition = HexLayout.HexToWorld(tile.Coord, hexSize);
                piece.GetComponent<Renderer>().material.color = ColorOf(tile.Terrain);
                MakeClickable(piece, BoardTargetKind.Tile, tile.Id, 0.4f, -0.1f);
                if (tile.Number != Tile.NoNumber)   // the desert has no token
                {
                    bool hot = tile.Number == 6 || tile.Number == 8;        // 6 and 8 are the most likely rolls: shown in red
                    AddLabel(tile.Number.ToString(), piece.transform.localPosition, hot ? Color.red : Color.black);
                }
                _tilePieces[tile.Id] = piece;
            }

            foreach (Vertex vertex in Board.Vertices)
            {
                GameObject piece = Instantiate(vertexPrefab, transform);
                piece.name = $"Vertex_{vertex.Id}";
                piece.transform.localPosition = HexLayout.CornerToWorld(vertex.Coord, hexSize);
                MakeClickable(piece, BoardTargetKind.Vertex, vertex.Id, 1.4f, 0.01f);
                _vertexPieces[vertex.Id] = piece;
            }
            foreach (Edge edge in Board.Edges)
            {
                Vector3 a = HexLayout.CornerToWorld(Board.Vertices[edge.VertexA].Coord, hexSize);
                Vector3 b = HexLayout.CornerToWorld(Board.Vertices[edge.VertexB].Coord, hexSize);

                GameObject piece = Instantiate(edgePrefab, transform);
                piece.name = $"Edge_{edge.Id}";
                piece.transform.localPosition = HexLayout.SideToWorld(a,b);
                piece.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
                MakeClickable(piece, BoardTargetKind.Edge, edge.Id, 1.4f, 0.01f);
                if (edge.Port != PortType.None)
                {
                    Vector3 road = piece.transform.localPosition;
                    Vector3 land = HexLayout.HexToWorld(Board.Tiles[edge.TileIds[0]].Coord, hexSize);
                    Vector3 outToSea = (road - land).normalized;   // from the land tile towards the road, length 1

                    AddLabel(PortText(edge.Port), road + outToSea * 0.5f, Color.white);
                }
                _edgePieces[edge.Id] = piece;
            }
            _robber = Instantiate(robberPrefab, transform);
            _robber.name = "Robber";
            _robber.SetActive(false);   // hidden until there is a state to show
        }

        private void OnEnable() => GameEvents.StateChanged += Refresh;
        private void OnDisable() => GameEvents.StateChanged -= Refresh;

        private static Color ColorOf(TerrainType terrain)
        {
            switch (terrain)
            
            {
                case TerrainType.Forest:
                    return new Color(0.13f, 0.45f, 0.2f);
                case TerrainType.Hills:
                    return new Color(0.831f, 0.463f, 0.322f);
                case TerrainType.Pasture:
                    return new Color(0.596f, 0.878f, 0.376f);
                case TerrainType.Fields:
                    return new Color(0.925f, 0.753f, 0.435f);
                case TerrainType.Mountains:
                    return new Color(0.55f, 0.55f, 0.60f);
                default:
                    return new Color(0.831f, 0.741f, 0.620f); // Desert
            }
        }
        private void MakeClickable(GameObject piece, BoardTargetKind kind, int id, float glowScale, float glowZ)
        {
            piece.layer = _layer;

            // The highlight is a bigger yellow copy just behind the piece, hidden until the UI turns it on.
            GameObject glow = Instantiate(piece, piece.transform);
            glow.name = "Highlight";
            Destroy(glow.GetComponent<Collider>());
            glow.transform.localPosition = new Vector3(0f, 0f, glowZ);
            glow.transform.localRotation = Quaternion.identity;
            glow.transform.localScale = Vector3.one * glowScale;
            glow.GetComponent<Renderer>().material.color = HighlightColor;

            var target = piece.AddComponent<BoardClickTarget>();
            target.Setup(kind, id, glow);
        }
        private void AddLabel(string text, Vector3 position, Color color)
        {
            TextMeshPro label = Instantiate(labelPrefab, transform);
            label.text = text;
            label.color = color;
            label.transform.localPosition = position + new Vector3(0f, 0f, -0.2f);   // in front of everything
        }

        private static string PortText(PortType port)
        {
            string ratio = $"{PortInfo.Ratio(port)}:1";
            return port == PortType.Generic ? ratio : $"{ratio}\n{port.ToString()}";
        }
        public void Refresh(GameState state)
        {
            BoardState board = state.BoardState;
            if (board == null)
            {
                return;   // a match with no board: nothing to draw
            }

            for (int v = 0; v < _vertexPieces.Length; v++)
            {
                BuildingType building = board.BuildingAt(v);
                if (building == BuildingType.None)
                {
                    continue;
                }

                Color owner = state.Players[board.OwnerOfVertex(v)].Color;
                _vertexPieces[v].GetComponent<Renderer>().material.color = owner;
                _vertexPieces[v].transform.localScale = Vector3.one * (building == BuildingType.City ? 0.7f : 0.45f);
            }

            for (int e = 0; e < _edgePieces.Length; e++)
            {   
                // if the edge has a road, paint its piece with the owner's colour
                int roadOwner = board.OwnerOfRoad(e);
                if (roadOwner != BoardState.NoOwner)
                {
                    _edgePieces[e].GetComponent<Renderer>().material.color = state.Players[roadOwner].Color;
                }  
            }

            _robber.SetActive(true);
            _robber.transform.localPosition = _tilePieces[board.RobberTileId].transform.localPosition + new Vector3(0f, 0f, -0.3f);
        }
    }
}