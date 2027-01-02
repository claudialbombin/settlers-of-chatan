using Chatan.Core;
using TMPro;
using UnityEngine;

namespace Chatan.Board
{
    // Draws the match's board (one piece per tile, vertex and edge) and repaints it
    // whenever GameEvents.StateChanged says something was built or the robber moved.
    public class BoardView : MonoBehaviour
    {
        [Tooltip("Only used when no match hands over a board (e.g. Claudia's sandbox).")]
        [SerializeField] private int seed = 42;
        [SerializeField] private float hexSize = 1f;
        [SerializeField] private GameObject tilePrefab;
        [SerializeField] private GameObject vertexPrefab;
        [SerializeField] private GameObject edgePrefab;
        [SerializeField] private TextMeshPro labelPrefab;
        [SerializeField] private GameObject robberPrefab;

        private static readonly Color HighlightColor = new Color(1f, 0.85f, 0.1f);

        // Positions and pieces by id, so Refresh can find them again without asking the board.
        private Vector3[] _tileCentres;
        private Vector3[] _vertexPositions;
        private GameObject[] _vertexPieces;
        private GameObject[] _edgePieces;
        private GameObject _robber;
        private int _layer;

        public BoardGraph Board { get; private set; }

        private void Awake()
        {
            _layer = LayerMask.NameToLayer(BoardClickTarget.LayerName);
        }

        private void OnEnable() => GameEvents.StateChanged += Refresh;
        private void OnDisable() => GameEvents.StateChanged -= Refresh;

        // Plan B: if nobody handed over a board by now, draw a generated one.
        private void Start()
        {
            if (Board == null)
            {
                Build(BoardGenerator.Generate(seed));
            }
        }

        public void Build(BoardGraph board)
        {
            foreach (Transform child in transform)
            {
                Destroy(child.gameObject);   // forget the previous board, if any
            }

            Board = board;
            _tileCentres = new Vector3[board.Tiles.Count];
            _vertexPositions = new Vector3[board.Vertices.Count];
            _vertexPieces = new GameObject[board.Vertices.Count];
            _edgePieces = new GameObject[board.Edges.Count];
            Mesh hex = HexMesh.Create(hexSize * 0.95f);   // a bit smaller, so there is a gap between tiles

            foreach (Tile tile in board.Tiles)
            {
                Vector3 centre = HexLayout.HexToWorld(tile.Coord, hexSize);
                _tileCentres[tile.Id] = centre;

                GameObject piece = Instantiate(tilePrefab, transform);
                piece.name = $"Tile_{tile.Id}";
                piece.GetComponent<MeshFilter>().sharedMesh = hex;
                piece.GetComponent<MeshCollider>().sharedMesh = hex;
                piece.transform.localPosition = centre;
                Paint(piece, ColorOf(tile.Terrain));
                MakeClickable(piece, BoardTargetKind.Tile, tile.Id, 0.4f, -0.1f);

                if (tile.Number != Tile.NoNumber)   // the desert has no token
                {
                    bool hot = tile.Number == 6 || tile.Number == 8;   // the most likely rolls: shown in red
                    AddLabel(tile.Number.ToString(), centre, hot ? Color.red : Color.black);
                }
            }

            foreach (Vertex vertex in board.Vertices)
            {
                _vertexPositions[vertex.Id] = HexLayout.CornerToWorld(vertex.Coord, hexSize);

                GameObject piece = Instantiate(vertexPrefab, transform);
                piece.name = $"Vertex_{vertex.Id}";
                piece.transform.localPosition = _vertexPositions[vertex.Id];
                MakeClickable(piece, BoardTargetKind.Vertex, vertex.Id, 1.4f, 0.01f);
                _vertexPieces[vertex.Id] = piece;
            }

            foreach (Edge edge in board.Edges)
            {
                Vector3 a = _vertexPositions[edge.VertexA];
                Vector3 b = _vertexPositions[edge.VertexB];
                Vector3 road = HexLayout.SideToWorld(a, b);

                GameObject piece = Instantiate(edgePrefab, transform);
                piece.name = $"Edge_{edge.Id}";
                piece.transform.localPosition = road;
                piece.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
                MakeClickable(piece, BoardTargetKind.Edge, edge.Id, 1.4f, 0.01f);
                _edgePieces[edge.Id] = piece;

                if (edge.Port != PortType.None)
                {
                    Vector3 land = _tileCentres[edge.TileIds[0]];   // a port side is on the coast: one tile
                    Vector3 outToSea = (road - land).normalized;
                    AddLabel(PortText(edge.Port), road + outToSea * 0.5f, Color.white);
                }
            }

            _robber = Instantiate(robberPrefab, transform);
            _robber.name = "Robber";
            _robber.SetActive(false);   // hidden until there is a state to show
        }

        public void Refresh(GameState state)
        {
            if (state.Board == null || state.BoardState == null)
            {
                return;   // a match with no board: nothing to draw
            }

            if (state.Board != Board)
            {
                Build(state.Board);   // first time, or a new match
            }

            BoardState board = state.BoardState;

            for (int v = 0; v < _vertexPieces.Length; v++)
            {
                BuildingType building = board.BuildingAt(v);
                if (building != BuildingType.None)
                {
                    Paint(_vertexPieces[v], state.ColorOf(board.OwnerOfVertex(v)));
                    _vertexPieces[v].transform.localScale = Vector3.one * (building == BuildingType.City ? 0.7f : 0.45f);
                }
            }

            for (int e = 0; e < _edgePieces.Length; e++)
            {
                int roadOwner = board.OwnerOfRoad(e);
                if (roadOwner != BoardState.NoOwner)
                {
                    Paint(_edgePieces[e], state.ColorOf(roadOwner));
                }
            }

            _robber.SetActive(true);
            _robber.transform.localPosition = _tileCentres[board.RobberTileId] + new Vector3(0f, 0f, -0.3f);
        }

        private void MakeClickable(GameObject piece, BoardTargetKind kind, int id, float glowScale, float glowZ)
        {
            piece.layer = _layer;

            // The highlight is a yellow copy of the piece, hidden until the UI turns it on.
            GameObject glow = Instantiate(piece, piece.transform);
            glow.name = "Highlight";
            Destroy(glow.GetComponent<Collider>());
            glow.transform.localPosition = new Vector3(0f, 0f, glowZ);
            glow.transform.localRotation = Quaternion.identity;
            glow.transform.localScale = Vector3.one * glowScale;
            Paint(glow, HighlightColor);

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

        private static void Paint(GameObject piece, Color color)
        {
            piece.GetComponent<Renderer>().material.color = color;
        }

        private static string PortText(PortType port)
        {
            string ratio = $"{PortInfo.Ratio(port)}:1";
            return port == PortType.Generic ? ratio : $"{ratio}\n{port}";
        }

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
                    return new Color(0.831f, 0.741f, 0.620f);   // desert
            }
        }
    }
}
