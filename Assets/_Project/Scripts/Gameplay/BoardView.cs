using System;
using System.Collections;
using System.Collections.Generic;
using CarMatch.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CarMatch.Gameplay
{
    public class BoardView : MonoBehaviour
    {
        private class TunnelVisual
        {
            public TunnelModel Model;
            public RectTransform ArrowRect;
            public Text CountText;
            public Coroutine RotateCoroutine;
        }

        private class ElevatorVisual
        {
            public ElevatorModel Model;
            public RectTransform PlatformRect;
            public List<Image> PlatformFills = new List<Image>();
            public Text FloorBadgeText;
        }

        private class DarkZoneVisual
        {
            public DarkZoneModel Model;
            public int DisplayNumber;
            public bool IsMultiZone;
            public Color AccentColor;
            public GameObject OverlayRoot;
            public CanvasGroup OverlayCanvasGroup;
            public List<Image> OverlayFills = new List<Image>();
            public Text OverlayText;
            public Image SwitchFrame;
            public Text SwitchLabel;
        }

        [SerializeField] private RectTransform _boardViewport;

        private RectTransform _roadRect;
        private RectTransform _gridRoot;
        private RectTransform _floorLayer;
        private RectTransform _elevatorLayer;
        private RectTransform _switchLayer;
        private RectTransform _obstacleLayer;
        private RectTransform _carLayer;
        private RectTransform _darkOverlayLayer;

        private readonly Dictionary<int, CarView> _boardCarViews = new Dictionary<int, CarView>();
        private readonly Dictionary<GridPos, GameObject> _crateObjects = new Dictionary<GridPos, GameObject>();
        private readonly Dictionary<int, TunnelVisual> _tunnelVisuals = new Dictionary<int, TunnelVisual>();
        private readonly Dictionary<int, ElevatorVisual> _elevatorVisuals = new Dictionary<int, ElevatorVisual>();
        private readonly Dictionary<int, DarkZoneVisual> _darkZoneVisuals = new Dictionary<int, DarkZoneVisual>();

        private int _width;
        private int _height;
        private float _cellSize;
        private float _cellGap = 4f;
        private float _carPadding = 5f;
        private Action<int> _onCarClicked;

        public void ConfigureReferences(RectTransform boardViewport)
        {
            _boardViewport = boardViewport;
        }

        public void BuildBoard(BoardState board, Action<int> onCarClicked)
        {
            ClearBoard();

            _width = board.Width;
            _height = board.Height;
            _onCarClicked = onCarClicked;

            float availW = _boardViewport.rect.width > 10f ? _boardViewport.rect.width : 960f;
            float availH = _boardViewport.rect.height > 10f ? _boardViewport.rect.height : 1080f;

            // Leave compact margin for side walls and bottom exit lane
            float roadMargin = 38f;
            float maxGridW = availW - roadMargin * 2f;
            float maxGridH = availH - roadMargin * 2f;

            float cellW = (maxGridW - _cellGap * (_width - 1)) / _width;
            float cellH = (maxGridH - _cellGap * (_height - 1)) / _height;
            _cellSize = Mathf.Clamp(Mathf.Min(cellW, cellH), 64f, 174f);

            float gridPixelW = _width * _cellSize + (_width - 1) * _cellGap;
            float gridPixelH = _height * _cellSize + (_height - 1) * _cellGap;

            // 1. Seamless Asphalt Parking Lot Enclosure: solid concrete walls on Top/Left/Right, open EXIT road at Bottom
            float wallThickness = 16f;
            float stripeThickness = 4f;
            float exitLaneHeight = Mathf.Clamp(_cellSize * 0.44f, 38f, 52f);
            float gridBoxW = gridPixelW + 20f;
            float gridBoxH = gridPixelH + 20f;

            _roadRect = CreateSolidRect("ParkingLotAsphalt", _boardViewport, VisualPalette.RoadColor);
            _roadRect.sizeDelta = new Vector2(gridBoxW + wallThickness * 2f, gridBoxH + wallThickness + exitLaneHeight);

            // Top concrete wall + yellow inner curb stripe
            var topWall = CreateSolidRect("WallCurb_Top", _roadRect, VisualPalette.WallColor);
            topWall.anchorMin = new Vector2(0f, 1f);
            topWall.anchorMax = new Vector2(1f, 1f);
            topWall.pivot = new Vector2(0.5f, 1f);
            topWall.sizeDelta = new Vector2(0f, wallThickness);
            topWall.anchoredPosition = Vector2.zero;

            var topStripe = CreateSolidRect("CurbStripe_Top", _roadRect, new Color(0.95f, 0.78f, 0.25f, 0.55f));
            topStripe.anchorMin = new Vector2(0f, 1f);
            topStripe.anchorMax = new Vector2(1f, 1f);
            topStripe.pivot = new Vector2(0.5f, 1f);
            topStripe.offsetMin = new Vector2(wallThickness, -(wallThickness + stripeThickness));
            topStripe.offsetMax = new Vector2(-wallThickness, -wallThickness);

            // Left concrete wall + yellow inner curb stripe
            var leftWall = CreateSolidRect("WallCurb_Left", _roadRect, VisualPalette.WallColor);
            leftWall.anchorMin = new Vector2(0f, 0f);
            leftWall.anchorMax = new Vector2(0f, 1f);
            leftWall.pivot = new Vector2(0f, 0.5f);
            leftWall.offsetMin = new Vector2(0f, exitLaneHeight);
            leftWall.offsetMax = new Vector2(wallThickness, 0f);

            var leftStripe = CreateSolidRect("CurbStripe_Left", _roadRect, new Color(0.95f, 0.78f, 0.25f, 0.55f));
            leftStripe.anchorMin = new Vector2(0f, 0f);
            leftStripe.anchorMax = new Vector2(0f, 1f);
            leftStripe.pivot = new Vector2(0f, 0.5f);
            leftStripe.offsetMin = new Vector2(wallThickness, exitLaneHeight);
            leftStripe.offsetMax = new Vector2(wallThickness + stripeThickness, -wallThickness);

            // Right concrete wall + yellow inner curb stripe
            var rightWall = CreateSolidRect("WallCurb_Right", _roadRect, VisualPalette.WallColor);
            rightWall.anchorMin = new Vector2(1f, 0f);
            rightWall.anchorMax = new Vector2(1f, 1f);
            rightWall.pivot = new Vector2(1f, 0.5f);
            rightWall.offsetMin = new Vector2(-wallThickness, exitLaneHeight);
            rightWall.offsetMax = new Vector2(0f, 0f);

            var rightStripe = CreateSolidRect("CurbStripe_Right", _roadRect, new Color(0.95f, 0.78f, 0.25f, 0.55f));
            rightStripe.anchorMin = new Vector2(1f, 0f);
            rightStripe.anchorMax = new Vector2(1f, 1f);
            rightStripe.pivot = new Vector2(1f, 0.5f);
            rightStripe.offsetMin = new Vector2(-(wallThickness + stripeThickness), exitLaneHeight);
            rightStripe.offsetMax = new Vector2(-wallThickness, -wallThickness);

            // Bottom open EXIT road strip with subtle painted crosswalk dashes
            var exitRoadBg = CreateSolidRect("ExitRoadStrip", _roadRect, new Color(0.12f, 0.15f, 0.20f, 1f));
            exitRoadBg.anchorMin = new Vector2(0f, 0f);
            exitRoadBg.anchorMax = new Vector2(1f, 0f);
            exitRoadBg.pivot = new Vector2(0.5f, 0f);
            exitRoadBg.sizeDelta = new Vector2(0f, exitLaneHeight);
            exitRoadBg.anchoredPosition = Vector2.zero;

            var exitDashedDivider = CreateSolidRect("ExitDivider", _roadRect, new Color(1f, 0.85f, 0.35f, 0.32f));
            exitDashedDivider.anchorMin = new Vector2(0f, 0f);
            exitDashedDivider.anchorMax = new Vector2(1f, 0f);
            exitDashedDivider.pivot = new Vector2(0.5f, 0f);
            exitDashedDivider.offsetMin = new Vector2(wallThickness, exitLaneHeight - 3f);
            exitDashedDivider.offsetMax = new Vector2(-wallThickness, exitLaneHeight);

            Text exitLabel = CreateLabel("ExitLaneLabel", exitRoadBg, "v   EXIT ROAD   v", 20, new Color(1f, 0.85f, 0.35f, 0.80f));
            Stretch(exitLabel.rectTransform, 0f);

            // 2. Inner Seamless Asphalt Grid Container (no dark tile box look!)
            _gridRoot = CreateSolidRect("GridRoot", _roadRect, VisualPalette.RoadColor);
            _gridRoot.sizeDelta = new Vector2(gridBoxW, gridBoxH);
            _gridRoot.anchoredPosition = new Vector2(0f, (exitLaneHeight - wallThickness) * 0.5f);

            _floorLayer = CreateLayer("FloorLayer", _gridRoot);
            _elevatorLayer = CreateLayer("ElevatorLayer", _gridRoot);
            _switchLayer = CreateLayer("SwitchLayer", _gridRoot);
            _obstacleLayer = CreateLayer("ObstacleLayer", _gridRoot);
            _carLayer = CreateLayer("CarLayer", _gridRoot);
            _darkOverlayLayer = CreateLayer("DarkOverlayLayer", _gridRoot);

            BuildElevators(board);
            BuildLightSwitches(board);
            BuildObstacles(board);
            BuildCars(board);
            BuildDarkZoneOverlays(board);
        }

        public void ClearBoard()
        {
            StopAllCoroutines();
            _boardCarViews.Clear();
            _crateObjects.Clear();
            _tunnelVisuals.Clear();
            _elevatorVisuals.Clear();
            _darkZoneVisuals.Clear();

            if (_boardViewport != null)
            {
                for (int i = _boardViewport.childCount - 1; i >= 0; i--)
                {
                    Destroy(_boardViewport.GetChild(i).gameObject);
                }
            }
        }

        public bool TryGetCarView(int carId, out CarView view)
        {
            return _boardCarViews.TryGetValue(carId, out view);
        }

        public CarView DetachCarView(int carId)
        {
            if (_boardCarViews.TryGetValue(carId, out CarView view))
            {
                _boardCarViews.Remove(carId);
                return view;
            }
            return null;
        }

        public List<Vector3> BuildWorldExitWaypoints(IReadOnlyList<GridPos> exitPath)
        {
            var points = new List<Vector3>(exitPath.Count + 4);
            for (int i = 0; i < exitPath.Count; i++)
            {
                points.Add(GridToWorldPos(exitPath[i]));
            }

            if (exitPath.Count == 0)
            {
                return points;
            }

            GridPos exitCell = exitPath[exitPath.Count - 1];
            float gridHalfW = (_width * _cellSize + (_width - 1) * _cellGap) * 0.5f;
            float gridHalfH = (_height * _cellSize + (_height - 1) * _cellGap) * 0.5f;
            float outerOffset = Mathf.Clamp(_cellSize * 0.48f, 38f, 54f);

            float leftLaneX = -(gridHalfW + outerOffset);
            float rightLaneX = gridHalfW + outerOffset;
            float topLaneY = gridHalfH + outerOffset;
            float bottomLaneY = -(gridHalfH + outerOffset);

            Vector2 exitLocal = GridToLocalPos(exitCell);

            if (exitCell.Y == _height - 1)
            {
                // Standard bottom exit: pull straight onto the bottom exit road
                points.Add(_gridRoot.TransformPoint(new Vector2(exitLocal.x, bottomLaneY)));
            }
            else if (exitCell.X == 0)
            {
                // Left wall ColorGate: drive out through left wall, then turn down to bottom exit road
                points.Add(_gridRoot.TransformPoint(new Vector2(leftLaneX, exitLocal.y)));
                points.Add(_gridRoot.TransformPoint(new Vector2(leftLaneX, bottomLaneY)));
            }
            else if (exitCell.X == _width - 1)
            {
                // Right wall ColorGate: drive out through right wall, then turn down to bottom exit road
                points.Add(_gridRoot.TransformPoint(new Vector2(rightLaneX, exitLocal.y)));
                points.Add(_gridRoot.TransformPoint(new Vector2(rightLaneX, bottomLaneY)));
            }
            else
            {
                // Top wall ColorGate: drive out through top wall, follow nearer side down to bottom exit road
                bool goLeft = exitCell.X * 2 < _width;
                float sideX = goLeft ? leftLaneX : rightLaneX;
                points.Add(_gridRoot.TransformPoint(new Vector2(exitLocal.x, topLaneY)));
                points.Add(_gridRoot.TransformPoint(new Vector2(sideX, topLaneY)));
                points.Add(_gridRoot.TransformPoint(new Vector2(sideX, bottomLaneY)));
            }

            return points;
        }

        public void ApplyMoveVisuals(BoardState board, MoveResult move)
        {
            // 1. Break crates and spawn any hidden cars revealed inside them
            for (int i = 0; i < move.BrokenCrates.Count; i++)
            {
                GridPos cratePos = move.BrokenCrates[i];
                if (_crateObjects.TryGetValue(cratePos, out GameObject crateGo))
                {
                    _crateObjects.Remove(cratePos);
                    StartCoroutine(BreakCrateRoutine(crateGo));
                }
            }
            for (int i = 0; i < move.SpawnedFromCrates.Count; i++)
            {
                CarModel revealedCar = move.SpawnedFromCrates[i];
                CarView view = SpawnCarView(revealedCar);
                view.PlaySpawnPopIn(0.08f);
            }

            // 2. Spawn cars from tunnels (staggered if a rotating tunnel chains spawns) and sequence clockwise rotations
            for (int i = 0; i < move.SpawnedFromTunnels.Count; i++)
            {
                CarModel spawned = move.SpawnedFromTunnels[i];
                CarView view = SpawnCarView(spawned);
                view.PlaySpawnPopIn(0.05f + i * 0.18f);
            }
            if (move.RotatedTunnels.Count > 0)
            {
                var rotationsByTunnel = new Dictionary<int, List<TunnelRotationResult>>();
                for (int i = 0; i < move.RotatedTunnels.Count; i++)
                {
                    TunnelRotationResult rot = move.RotatedTunnels[i];
                    if (!rotationsByTunnel.TryGetValue(rot.TunnelId, out List<TunnelRotationResult> list))
                    {
                        list = new List<TunnelRotationResult>();
                        rotationsByTunnel[rot.TunnelId] = list;
                    }
                    list.Add(rot);
                }

                foreach (KeyValuePair<int, List<TunnelRotationResult>> entry in rotationsByTunnel)
                {
                    if (_tunnelVisuals.TryGetValue(entry.Key, out TunnelVisual tVis) && tVis.ArrowRect != null)
                    {
                        if (tVis.RotateCoroutine != null)
                        {
                            StopCoroutine(tVis.RotateCoroutine);
                        }
                        tVis.RotateCoroutine = StartCoroutine(RotateTunnelArrowSequenceRoutine(tVis, entry.Value));
                    }
                }
            }
            RefreshTunnelCounts();

            // 3. Trigger elevators (drop & raise new floor!)
            for (int i = 0; i < move.TriggeredElevators.Count; i++)
            {
                ElevatorTriggerResult trig = move.TriggeredElevators[i];
                if (_elevatorVisuals.TryGetValue(trig.ElevatorId, out ElevatorVisual elevVis))
                {
                    StartCoroutine(ElevatorCycleRoutine(elevVis, trig));
                }
                else
                {
                    for (int c = 0; c < trig.SpawnedCars.Count; c++)
                    {
                        SpawnCarView(trig.SpawnedCars[c]).PlaySpawnPopIn(0.12f);
                    }
                }
            }

            // 4. Light up dark zones
            for (int i = 0; i < move.LitDarkZones.Count; i++)
            {
                DarkZoneLitResult lit = move.LitDarkZones[i];
                if (_darkZoneVisuals.TryGetValue(lit.DarkZoneId, out DarkZoneVisual dzVis))
                {
                    StartCoroutine(TurnLightsOnRoutine(dzVis));
                }
            }

            // 5. Refresh movability & mystery reveal across all board cars
            RefreshAllCarVisuals();
        }

        public void PulseLightSwitchesForDarkCar(BoardState board, int carId)
        {
            if (!board.TryGetCarById(carId, out CarModel car))
            {
                return;
            }

            for (int i = 0; i < board.DarkZones.Count; i++)
            {
                DarkZoneModel zone = board.DarkZones[i];
                if (!zone.IsLit && zone.Contains(car.Position)
                    && _darkZoneVisuals.TryGetValue(zone.Id, out DarkZoneVisual vis))
                {
                    StartCoroutine(PulseSwitchRoutine(vis));
                }
            }
        }

        public void RefreshAllCarVisuals()
        {
            foreach (CarView view in _boardCarViews.Values)
            {
                if (view != null)
                {
                    view.RefreshVisual();
                }
            }
        }

        private void BuildElevators(BoardState board)
        {
            float exposedHalf = _cellSize * 0.5f + 5f;
            float connectedHalf = (_cellSize + _cellGap) * 0.5f + 0.5f;
            const float borderThickness = 4f;

            for (int i = 0; i < board.Elevators.Count; i++)
            {
                ElevatorModel elev = board.Elevators[i];
                if (elev.Cells.Count == 0)
                {
                    continue;
                }

                var cellSet = new HashSet<GridPos>(elev.Cells);
                Vector2 center = ComputeCellsLocalCenter(elev.Cells);

                var platformGo = new GameObject($"Elevator_{elev.Id}", typeof(RectTransform));
                platformGo.transform.SetParent(_elevatorLayer, false);
                var platform = platformGo.GetComponent<RectTransform>();
                platform.anchorMin = new Vector2(0.5f, 0.5f);
                platform.anchorMax = new Vector2(0.5f, 0.5f);
                platform.pivot = new Vector2(0.5f, 0.5f);
                platform.anchoredPosition = center;
                platform.sizeDelta = Vector2.zero;

                var fills = new List<Image>(elev.Cells.Count);
                var borderParent = new GameObject("Borders", typeof(RectTransform));
                borderParent.transform.SetParent(platform, false);
                var borderParentRect = borderParent.GetComponent<RectTransform>();
                borderParentRect.anchorMin = new Vector2(0.5f, 0.5f);
                borderParentRect.anchorMax = new Vector2(0.5f, 0.5f);
                borderParentRect.anchoredPosition = Vector2.zero;
                borderParentRect.sizeDelta = Vector2.zero;

                GridPos badgeCell = elev.Cells[0];
                for (int c = 0; c < elev.Cells.Count; c++)
                {
                    GridPos cell = elev.Cells[c];
                    if (cell.Y < badgeCell.Y || (cell.Y == badgeCell.Y && cell.X > badgeCell.X))
                    {
                        badgeCell = cell;
                    }

                    bool connUp = cellSet.Contains(cell.Up);
                    bool connDown = cellSet.Contains(cell.Down);
                    bool connLeft = cellSet.Contains(cell.Left);
                    bool connRight = cellSet.Contains(cell.Right);

                    float leftExt = connLeft ? connectedHalf : exposedHalf;
                    float rightExt = connRight ? connectedHalf : exposedHalf;
                    float topExt = connUp ? connectedHalf : exposedHalf;
                    float bottomExt = connDown ? connectedHalf : exposedHalf;

                    Vector2 cellLocal = GridToLocalPos(cell) - center;
                    Vector2 fillCenter = cellLocal + new Vector2((rightExt - leftExt) * 0.5f, (topExt - bottomExt) * 0.5f);
                    Vector2 fillSize = new Vector2(leftExt + rightExt, topExt + bottomExt);

                    RectTransform fillRect = CreateSolidRect($"Cell_{cell.X}_{cell.Y}", platform, VisualPalette.ElevatorPlatformColor);
                    fillRect.anchoredPosition = fillCenter;
                    fillRect.sizeDelta = fillSize;
                    fills.Add(fillRect.GetComponent<Image>());

                    AddExposedCellBorders(
                        borderParentRect,
                        fillCenter,
                        fillSize,
                        connUp,
                        connDown,
                        connLeft,
                        connRight,
                        borderThickness,
                        VisualPalette.ElevatorBorderColor);
                }

                borderParentRect.SetAsLastSibling();

                // Floor badge anchored to top-right-most cell of the elevator shape
                Vector2 badgeCellLocal = GridToLocalPos(badgeCell) - center;
                var badgeBg = CreatePanel("FloorBadge", platform, new Color(0.08f, 0.14f, 0.22f, 0.94f), true);
                badgeBg.pivot = new Vector2(1f, 1f);
                badgeBg.anchoredPosition = badgeCellLocal + new Vector2(exposedHalf - 4f, exposedHalf - 4f);
                badgeBg.sizeDelta = new Vector2(Mathf.Min(92f, _cellSize * 0.92f), 26f);

                Text badgeText = CreateLabel("BadgeText", badgeBg, FormatElevatorBadge(elev.RemainingFloors), 15, VisualPalette.ElevatorBorderColor);
                Stretch(badgeText.rectTransform, 2f);

                _elevatorVisuals[elev.Id] = new ElevatorVisual
                {
                    Model = elev,
                    PlatformRect = platform,
                    PlatformFills = fills,
                    FloorBadgeText = badgeText
                };
            }
        }

        private void BuildLightSwitches(BoardState board)
        {
            bool isMultiZone = board.DarkZones.Count > 1;
            for (int i = 0; i < board.DarkZones.Count; i++)
            {
                DarkZoneModel zone = board.DarkZones[i];
                int displayNumber = i + 1;
                Color accentColor = VisualPalette.GetDarkZoneAccentColor(i);

                var switchGo = new GameObject($"LightSwitch_{zone.Id}", typeof(RectTransform), typeof(Image));
                switchGo.transform.SetParent(_switchLayer, false);
                var rect = switchGo.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(_cellSize + 8f, _cellSize + 8f);
                rect.anchoredPosition = GridToLocalPos(zone.SwitchPos);

                var frame = switchGo.GetComponent<Image>();
                frame.sprite = ProceduralSpriteLibrary.BorderFrame;
                frame.type = Image.Type.Sliced;
                frame.fillCenter = false;
                frame.color = zone.IsLit ? VisualPalette.SwitchLitColor : accentColor;
                frame.raycastTarget = false;

                var tagBg = CreatePanel("SwitchTag", rect, new Color(0.10f, 0.12f, 0.16f, 0.92f), true);
                tagBg.anchorMin = new Vector2(0.5f, 0f);
                tagBg.anchorMax = new Vector2(0.5f, 0f);
                tagBg.pivot = new Vector2(0.5f, 0.5f);
                tagBg.anchoredPosition = new Vector2(0f, -2f);
                tagBg.sizeDelta = new Vector2(_cellSize * 0.88f, 24f);

                string switchText = zone.IsLit
                    ? (isMultiZone ? $"ON #{displayNumber}" : "LIGHT ON")
                    : (isMultiZone ? $"SW #{displayNumber}" : "LIGHT SW");
                Text label = CreateLabel("Text", tagBg, switchText, 13, frame.color);
                Stretch(label.rectTransform, 1f);

                _darkZoneVisuals[zone.Id] = new DarkZoneVisual
                {
                    Model = zone,
                    DisplayNumber = displayNumber,
                    IsMultiZone = isMultiZone,
                    AccentColor = accentColor,
                    SwitchFrame = frame,
                    SwitchLabel = label
                };
            }
        }

        private void BuildObstacles(BoardState board)
        {
            // Walls (seamlessly merge adjacent wall cells with zero gap between connected neighbors)
            var wallSet = new HashSet<GridPos>(board.Walls);
            float exposedHalf = (_cellSize - 2f) * 0.5f;
            float connectedHalf = (_cellSize + _cellGap) * 0.5f + 0.5f;

            foreach (GridPos wallPos in board.Walls)
            {
                bool connUp = wallSet.Contains(wallPos.Up);
                bool connDown = wallSet.Contains(wallPos.Down);
                bool connLeft = wallSet.Contains(wallPos.Left);
                bool connRight = wallSet.Contains(wallPos.Right);

                int mask = (connUp ? 1 : 0)
                    | (connDown ? 2 : 0)
                    | (connLeft ? 4 : 0)
                    | (connRight ? 8 : 0);

                float leftExt = connLeft ? connectedHalf : exposedHalf;
                float rightExt = connRight ? connectedHalf : exposedHalf;
                float topExt = connUp ? connectedHalf : exposedHalf;
                float bottomExt = connDown ? connectedHalf : exposedHalf;

                var img = CreateImage(
                    $"Wall_{wallPos.X}_{wallPos.Y}",
                    _obstacleLayer,
                    ProceduralSpriteLibrary.GetConnectedWallSprite(mask),
                    Color.white,
                    false);
                img.rectTransform.sizeDelta = new Vector2(leftExt + rightExt, topExt + bottomExt);
                img.rectTransform.anchoredPosition = GridToLocalPos(wallPos)
                    + new Vector2((rightExt - leftExt) * 0.5f, (topExt - bottomExt) * 0.5f);
            }

            // Crates
            foreach (GridPos cratePos in board.Crates)
            {
                var img = CreateImage($"Crate_{cratePos.X}_{cratePos.Y}", _obstacleLayer, ProceduralSpriteLibrary.Crate, Color.white, false);
                img.rectTransform.sizeDelta = new Vector2(_cellSize - 4f, _cellSize - 4f);
                img.rectTransform.anchoredPosition = GridToLocalPos(cratePos);

                if (board.CrateHasHiddenCar(cratePos))
                {
                    Text qMark = CreateLabel("HiddenMark", img.rectTransform, "?", 28, new Color(1f, 0.96f, 0.85f, 0.95f));
                    Stretch(qMark.rectTransform, 4f);
                    var shadow = qMark.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = new Color(0.20f, 0.12f, 0.05f, 0.85f);
                    shadow.effectDistance = new Vector2(1.5f, -1.5f);
                }

                _crateObjects[cratePos] = img.gameObject;
            }

            // Tunnels
            for (int i = 0; i < board.Tunnels.Count; i++)
            {
                TunnelModel tunnel = board.Tunnels[i];
                var body = CreatePanel($"Tunnel_{tunnel.Id}", _obstacleLayer, VisualPalette.TunnelColor, true);
                body.sizeDelta = new Vector2(_cellSize - 2f, _cellSize - 2f);
                body.anchoredPosition = GridToLocalPos(tunnel.Position);

                Color borderColor = tunnel.RotateClockwiseOnSpawn
                    ? new Color(0.96f, 0.72f, 0.22f, 0.92f)
                    : new Color(0.55f, 0.65f, 0.80f, 0.7f);
                var border = CreateImage("Border", body, ProceduralSpriteLibrary.BorderFrame, borderColor, true);
                border.fillCenter = false;
                Stretch(border.rectTransform, 0f);

                Color arrowColor = tunnel.RotateClockwiseOnSpawn
                    ? new Color(0.32f, 0.92f, 0.98f, 1f)
                    : new Color(0.95f, 0.78f, 0.25f, 0.95f);
                var arrow = CreateImage("Arrow", body, ProceduralSpriteLibrary.ArrowUp, arrowColor, false);
                arrow.rectTransform.sizeDelta = new Vector2(_cellSize * 0.36f, _cellSize * 0.36f);
                arrow.rectTransform.anchoredPosition = new Vector2(0f, _cellSize * 0.16f);
                arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, DirectionToZAngle(tunnel.SpawnDirection));

                Text countText = CreateLabel("Count", body, tunnel.RemainingCount.ToString(), 24, Color.white);
                countText.rectTransform.anchorMin = new Vector2(0f, 0f);
                countText.rectTransform.anchorMax = new Vector2(1f, 0.45f);
                countText.rectTransform.offsetMin = Vector2.zero;
                countText.rectTransform.offsetMax = Vector2.zero;

                _tunnelVisuals[tunnel.Id] = new TunnelVisual
                {
                    Model = tunnel,
                    ArrowRect = arrow.rectTransform,
                    CountText = countText
                };
            }

            // Color Gates
            foreach (ColorGateModel gate in board.ColorGates)
            {
                Color gateColor = VisualPalette.GetCarColor(gate.AllowedColor);
                Color bgTint = new Color(gateColor.r, gateColor.g, gateColor.b, 0.24f);

                var panel = CreatePanel($"ColorGate_{gate.Position.X}_{gate.Position.Y}_{gate.AllowedColor}", _obstacleLayer, bgTint, true);
                panel.sizeDelta = new Vector2(_cellSize - 2f, _cellSize - 2f);
                panel.anchoredPosition = GridToLocalPos(gate.Position);

                var border = CreateImage("Frame", panel, ProceduralSpriteLibrary.BorderFrame, gateColor, true);
                border.fillCenter = false;
                Stretch(border.rectTransform, 0f);

                // Gate bar stripe across middle
                var bar = CreatePanel("Bar", panel, gateColor, true);
                bar.anchorMin = new Vector2(0.08f, 0.42f);
                bar.anchorMax = new Vector2(0.92f, 0.58f);
                bar.offsetMin = Vector2.zero;
                bar.offsetMax = Vector2.zero;

                Text label = CreateLabel("GateLabel", panel, $"EXIT {VisualPalette.GetColorShortCode(gate.AllowedColor)}", 15, Color.white);
                Stretch(label.rectTransform, 4f);

                // If the ColorGate sits on Left, Right, or Top wall, render a colored wall cutout portal on the enclosure
                if (gate.Position.Y < _height - 1 && board.IsBorderCell(gate.Position))
                {
                    AddWallCutoutForColorGate(panel, gate.Position, gateColor);
                }
            }
        }

        private void AddWallCutoutForColorGate(RectTransform gatePanel, GridPos pos, Color gateColor)
        {
            var portal = CreateSolidRect("WallPortalCutout", gatePanel, gateColor);
            var arrow = CreateImage("PortalArrow", gatePanel, ProceduralSpriteLibrary.ArrowUp, Color.white, false);
            float arrowSize = _cellSize * 0.28f;
            arrow.rectTransform.sizeDelta = new Vector2(arrowSize, arrowSize);

            if (pos.X == 0)
            {
                portal.anchorMin = new Vector2(0f, 0.10f);
                portal.anchorMax = new Vector2(0f, 0.90f);
                portal.pivot = new Vector2(1f, 0.5f);
                portal.sizeDelta = new Vector2(26f, 0f);
                portal.anchoredPosition = new Vector2(-4f, 0f);
                arrow.rectTransform.anchoredPosition = new Vector2(-17f, 0f);
                arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);
            }
            else if (pos.X == _width - 1)
            {
                portal.anchorMin = new Vector2(1f, 0.10f);
                portal.anchorMax = new Vector2(1f, 0.90f);
                portal.pivot = new Vector2(0f, 0.5f);
                portal.sizeDelta = new Vector2(26f, 0f);
                portal.anchoredPosition = new Vector2(4f, 0f);
                arrow.rectTransform.anchoredPosition = new Vector2(17f, 0f);
                arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
            }
            else if (pos.Y == 0)
            {
                portal.anchorMin = new Vector2(0.10f, 1f);
                portal.anchorMax = new Vector2(0.90f, 1f);
                portal.pivot = new Vector2(0.5f, 0f);
                portal.sizeDelta = new Vector2(0f, 26f);
                portal.anchoredPosition = new Vector2(0f, 4f);
                arrow.rectTransform.anchoredPosition = new Vector2(0f, 17f);
                arrow.rectTransform.localEulerAngles = Vector3.zero;
            }
        }

        private void BuildCars(BoardState board)
        {
            foreach (CarModel car in board.BoardCars)
            {
                SpawnCarView(car);
            }
        }

        private void BuildDarkZoneOverlays(BoardState board)
        {
            bool isMultiZone = board.DarkZones.Count > 1;
            float exposedHalf = _cellSize * 0.5f + 4f;
            float connectedHalf = (_cellSize + _cellGap) * 0.5f + 0.5f;
            const float borderThickness = 4f;

            for (int i = 0; i < board.DarkZones.Count; i++)
            {
                DarkZoneModel zone = board.DarkZones[i];
                if (zone.Cells.Count == 0)
                {
                    continue;
                }

                int displayNumber = i + 1;
                Color accentColor = VisualPalette.GetDarkZoneAccentColor(i);
                Color frameColor = new Color(accentColor.r, accentColor.g, accentColor.b, isMultiZone ? 0.86f : 0.55f);

                var cellSet = new HashSet<GridPos>(zone.Cells);
                Vector2 center = ComputeCellsLocalCenter(zone.Cells);

                var overlayGo = new GameObject($"DarkZone_{zone.Id}", typeof(RectTransform), typeof(CanvasGroup));
                overlayGo.transform.SetParent(_darkOverlayLayer, false);
                var overlayRect = overlayGo.GetComponent<RectTransform>();
                overlayRect.anchorMin = new Vector2(0.5f, 0.5f);
                overlayRect.anchorMax = new Vector2(0.5f, 0.5f);
                overlayRect.pivot = new Vector2(0.5f, 0.5f);
                overlayRect.anchoredPosition = center;
                overlayRect.sizeDelta = Vector2.zero;

                var canvasGroup = overlayGo.GetComponent<CanvasGroup>();
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;

                var fills = new List<Image>(zone.Cells.Count);
                var borderParentGo = new GameObject("Borders", typeof(RectTransform));
                borderParentGo.transform.SetParent(overlayRect, false);
                var borderParentRect = borderParentGo.GetComponent<RectTransform>();
                borderParentRect.anchorMin = new Vector2(0.5f, 0.5f);
                borderParentRect.anchorMax = new Vector2(0.5f, 0.5f);
                borderParentRect.anchoredPosition = Vector2.zero;
                borderParentRect.sizeDelta = Vector2.zero;

                GridPos labelAnchorCell = zone.Cells[0];
                float bestDistSq = float.MaxValue;

                for (int c = 0; c < zone.Cells.Count; c++)
                {
                    GridPos cell = zone.Cells[c];
                    Vector2 cellLocal = GridToLocalPos(cell) - center;
                    float distSq = cellLocal.sqrMagnitude;
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        labelAnchorCell = cell;
                    }

                    bool connUp = cellSet.Contains(cell.Up);
                    bool connDown = cellSet.Contains(cell.Down);
                    bool connLeft = cellSet.Contains(cell.Left);
                    bool connRight = cellSet.Contains(cell.Right);

                    float leftExt = connLeft ? connectedHalf : exposedHalf;
                    float rightExt = connRight ? connectedHalf : exposedHalf;
                    float topExt = connUp ? connectedHalf : exposedHalf;
                    float bottomExt = connDown ? connectedHalf : exposedHalf;

                    Vector2 fillCenter = cellLocal + new Vector2((rightExt - leftExt) * 0.5f, (topExt - bottomExt) * 0.5f);
                    Vector2 fillSize = new Vector2(leftExt + rightExt, topExt + bottomExt);

                    RectTransform fillRect = CreateSolidRect($"DarkCell_{cell.X}_{cell.Y}", overlayRect, VisualPalette.DarkZoneOverlayColor);
                    fillRect.anchoredPosition = fillCenter;
                    fillRect.sizeDelta = fillSize;
                    fills.Add(fillRect.GetComponent<Image>());

                    AddExposedCellBorders(
                        borderParentRect,
                        fillCenter,
                        fillSize,
                        connUp,
                        connDown,
                        connLeft,
                        connRight,
                        borderThickness,
                        frameColor);
                }

                borderParentRect.SetAsLastSibling();

                // Anchor label on the widest horizontal run containing the cell closest to centroid
                int runMinX = labelAnchorCell.X;
                int runMaxX = labelAnchorCell.X;
                while (cellSet.Contains(new GridPos(runMinX - 1, labelAnchorCell.Y))) runMinX--;
                while (cellSet.Contains(new GridPos(runMaxX + 1, labelAnchorCell.Y))) runMaxX++;
                Vector2 runLeft = GridToLocalPos(new GridPos(runMinX, labelAnchorCell.Y)) - center;
                Vector2 runRight = GridToLocalPos(new GridPos(runMaxX, labelAnchorCell.Y)) - center;
                Vector2 labelCenter = (runLeft + runRight) * 0.5f;
                int runCells = runMaxX - runMinX + 1;
                float labelW = runCells * _cellSize + (runCells - 1) * _cellGap - 8f;

                string overlayLabel = isMultiZone
                    ? $"DARK #{displayNumber}\nSW #{displayNumber}"
                    : "LIGHTS OFF\nCLEAR SW";
                Color textColor = new Color(accentColor.r, accentColor.g, accentColor.b, 0.95f);
                int fontSize = runCells >= 2 ? 19 : 14;
                Text text = CreateLabel("DarkLabel", overlayRect, overlayLabel, fontSize, textColor);
                text.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                text.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                text.rectTransform.anchoredPosition = labelCenter;
                text.rectTransform.sizeDelta = new Vector2(labelW, _cellSize);

                if (zone.IsLit)
                {
                    overlayGo.SetActive(false);
                }

                if (_darkZoneVisuals.TryGetValue(zone.Id, out DarkZoneVisual dzVis))
                {
                    dzVis.OverlayRoot = overlayGo;
                    dzVis.OverlayCanvasGroup = canvasGroup;
                    dzVis.OverlayFills = fills;
                    dzVis.OverlayText = text;
                }
            }
        }

        private Vector2 ComputeCellsLocalCenter(IReadOnlyList<GridPos> cells)
        {
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < cells.Count; i++)
            {
                sum += GridToLocalPos(cells[i]);
            }
            return sum / Mathf.Max(1, cells.Count);
        }

        private static void AddExposedCellBorders(
            RectTransform parent,
            Vector2 fillCenter,
            Vector2 fillSize,
            bool connUp,
            bool connDown,
            bool connLeft,
            bool connRight,
            float thickness,
            Color borderColor)
        {
            float halfW = fillSize.x * 0.5f;
            float halfH = fillSize.y * 0.5f;

            if (!connUp)
            {
                RectTransform edge = CreateSolidRect("EdgeTop", parent, borderColor);
                edge.anchoredPosition = new Vector2(fillCenter.x, fillCenter.y + halfH - thickness * 0.5f);
                edge.sizeDelta = new Vector2(fillSize.x, thickness);
            }

            if (!connDown)
            {
                RectTransform edge = CreateSolidRect("EdgeBottom", parent, borderColor);
                edge.anchoredPosition = new Vector2(fillCenter.x, fillCenter.y - halfH + thickness * 0.5f);
                edge.sizeDelta = new Vector2(fillSize.x, thickness);
            }

            if (!connLeft)
            {
                RectTransform edge = CreateSolidRect("EdgeLeft", parent, borderColor);
                edge.anchoredPosition = new Vector2(fillCenter.x - halfW + thickness * 0.5f, fillCenter.y);
                edge.sizeDelta = new Vector2(thickness, fillSize.y);
            }

            if (!connRight)
            {
                RectTransform edge = CreateSolidRect("EdgeRight", parent, borderColor);
                edge.anchoredPosition = new Vector2(fillCenter.x + halfW - thickness * 0.5f, fillCenter.y);
                edge.sizeDelta = new Vector2(thickness, fillSize.y);
            }
        }

        private CarView SpawnCarView(CarModel car)
        {
            float carSize = _cellSize - _carPadding * 2f;
            CarView view = CarView.Create(_carLayer, car, GridToLocalPos(car.Position), carSize, _onCarClicked);
            _boardCarViews[car.Id] = view;
            return view;
        }

        private void RefreshTunnelCounts()
        {
            foreach (TunnelVisual vis in _tunnelVisuals.Values)
            {
                if (vis.CountText != null)
                {
                    vis.CountText.text = vis.Model.RemainingCount.ToString();
                    vis.CountText.color = vis.Model.RemainingCount > 0 ? Color.white : new Color(0.6f, 0.65f, 0.72f, 0.6f);
                }
            }
        }

        private Vector2 GridToLocalPos(GridPos pos)
        {
            float gridPixelW = _width * _cellSize + (_width - 1) * _cellGap;
            float gridPixelH = _height * _cellSize + (_height - 1) * _cellGap;

            float x = -gridPixelW * 0.5f + _cellSize * 0.5f + pos.X * (_cellSize + _cellGap);
            // Invert Y so (0, 0) is top-left and +Y moves down
            float y = gridPixelH * 0.5f - _cellSize * 0.5f - pos.Y * (_cellSize + _cellGap);
            return new Vector2(x, y);
        }

        private Vector3 GridToWorldPos(GridPos pos)
        {
            return _gridRoot.TransformPoint(GridToLocalPos(pos));
        }

        private static float DirectionToZAngle(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return 0f;
                case Direction.Left: return 90f;
                case Direction.Down: return 180f;
                case Direction.Right: return -90f;
                default: return 0f;
            }
        }

        private static string FormatElevatorBadge(int remainingFloors)
        {
            return remainingFloors > 0 ? $"ELEV x{remainingFloors}" : "ELEV 0";
        }

        private IEnumerator RotateTunnelArrowSequenceRoutine(TunnelVisual tVis, List<TunnelRotationResult> steps)
        {
            RectTransform arrowRect = tVis.ArrowRect;
            if (arrowRect == null) yield break;

            const float stepDuration = 0.20f;
            for (int s = 0; s < steps.Count; s++)
            {
                Direction fromDir = steps[s].PreviousDirection;
                Direction toDir = steps[s].NewDirection;

                int cwSteps = 0;
                Direction cursor = fromDir;
                while (cursor != toDir && cwSteps < 4)
                {
                    cursor = cursor.RotateClockwise();
                    cwSteps++;
                }

                float startZ = DirectionToZAngle(fromDir);
                float endZ = startZ - cwSteps * 90f;
                float elapsed = 0f;

                while (elapsed < stepDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / stepDuration);
                    float ease = 1f - Mathf.Pow(1f - t, 3f);
                    float z = Mathf.Lerp(startZ, endZ, ease);
                    arrowRect.localEulerAngles = new Vector3(0f, 0f, z);
                    yield return null;
                }

                arrowRect.localEulerAngles = new Vector3(0f, 0f, DirectionToZAngle(toDir));
            }

            tVis.RotateCoroutine = null;
        }

        private IEnumerator BreakCrateRoutine(GameObject crateGo)
        {
            if (crateGo == null) yield break;

            float elapsed = 0f;
            const float duration = 0.2f;
            Transform t = crateGo.transform;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float p = Mathf.Clamp01(elapsed / duration);
                t.localScale = Vector3.one * (1f - p);
                t.localEulerAngles = new Vector3(0f, 0f, p * 35f);
                yield return null;
            }

            Destroy(crateGo);
        }

        private IEnumerator ElevatorCycleRoutine(ElevatorVisual vis, ElevatorTriggerResult trig)
        {
            // Platform dips down to fetch the underground floor
            float elapsed = 0f;
            const float dipDuration = 0.18f;
            Color dipTarget = new Color(0.10f, 0.14f, 0.20f, 1f);
            while (elapsed < dipDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dipDuration);
                vis.PlatformRect.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.90f, t);
                SetImagesColor(vis.PlatformFills, Color.Lerp(VisualPalette.ElevatorPlatformColor, dipTarget, t));
                yield return null;
            }

            // Spawn the new wave of cars as the platform rises back up
            if (vis.FloorBadgeText != null)
            {
                vis.FloorBadgeText.text = FormatElevatorBadge(trig.RemainingFloorsAfter);
            }

            for (int c = 0; c < trig.SpawnedCars.Count; c++)
            {
                CarView carView = SpawnCarView(trig.SpawnedCars[c]);
                carView.PlaySpawnPopIn(c * 0.03f);
            }

            elapsed = 0f;
            const float riseDuration = 0.22f;
            while (elapsed < riseDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / riseDuration);
                vis.PlatformRect.localScale = Vector3.Lerp(Vector3.one * 0.90f, Vector3.one, t);
                SetImagesColor(vis.PlatformFills, Color.Lerp(VisualPalette.ElevatorBorderColor, VisualPalette.ElevatorPlatformColor, t));
                yield return null;
            }

            vis.PlatformRect.localScale = Vector3.one;
            SetImagesColor(vis.PlatformFills, VisualPalette.ElevatorPlatformColor);
            RefreshAllCarVisuals();
        }

        private IEnumerator TurnLightsOnRoutine(DarkZoneVisual vis)
        {
            if (vis.SwitchFrame != null)
            {
                vis.SwitchFrame.color = VisualPalette.SwitchLitColor;
            }
            if (vis.SwitchLabel != null)
            {
                vis.SwitchLabel.text = vis.IsMultiZone ? $"ON #{vis.DisplayNumber}" : "LIGHT ON";
                vis.SwitchLabel.color = VisualPalette.SwitchLitColor;
            }

            if (vis.OverlayRoot == null || vis.OverlayCanvasGroup == null) yield break;

            // Brief warm light flash then fade out
            SetImagesColor(vis.OverlayFills, new Color(1f, 0.97f, 0.78f, 0.72f));
            if (vis.OverlayText != null)
            {
                vis.OverlayText.text = vis.IsMultiZone ? $"ZONE #{vis.DisplayNumber} LIT!" : "LIGHTS ON!";
            }

            float elapsed = 0f;
            const float duration = 0.35f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                vis.OverlayCanvasGroup.alpha = Mathf.Lerp(1f, 0f, t);
                yield return null;
            }

            vis.OverlayCanvasGroup.alpha = 0f;
            vis.OverlayRoot.SetActive(false);
            RefreshAllCarVisuals();
        }

        private static void SetImagesColor(List<Image> images, Color color)
        {
            if (images == null)
            {
                return;
            }
            for (int i = 0; i < images.Count; i++)
            {
                if (images[i] != null)
                {
                    images[i].color = color;
                }
            }
        }

        private IEnumerator PulseSwitchRoutine(DarkZoneVisual vis)
        {
            if (vis.SwitchFrame == null) yield break;

            RectTransform rect = vis.SwitchFrame.rectTransform;
            float elapsed = 0f;
            const float duration = 0.36f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float s = 1f + Mathf.Sin(t * Mathf.PI * 3f) * 0.14f;
                rect.localScale = Vector3.one * s;
                yield return null;
            }
            rect.localScale = Vector3.one;
        }

        private static RectTransform CreateLayer(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            Stretch(rect, 0f);
            return rect;
        }

        private static RectTransform CreateSolidRect(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rect;
        }

        private static RectTransform CreatePanel(string name, Transform parent, Color color, bool sliced)
        {
            var img = CreateImage(name, parent, ProceduralSpriteLibrary.RoundedRect, color, sliced);
            return img.rectTransform;
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color, bool sliced)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Text CreateLabel(string name, Transform parent, string text, int fontSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = ProceduralSpriteLibrary.DefaultFont;
            txt.text = text;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private static void Stretch(RectTransform rect, float padding)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }
    }
}
