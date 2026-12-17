using System;
using System.Collections.Generic;
using System.IO;
using CarMatch.Core;
using CarMatch.Data;
using CarMatch.Gameplay;
using UnityEditor;
using UnityEngine;

namespace CarMatch.Editor
{
    public class LevelDesignerWindow : EditorWindow
    {
        private enum PaintTool
        {
            Select,
            Car,
            Wall,
            Crate,
            Tunnel,
            ColorGate,
            Erase,
            PaintElevatorCells,
            MoveElevator,
            PaintDarkZoneCells,
            MoveDarkZone,
            PickDarkSwitch
        }

        private const string LevelsFolderAssetPath = "Assets/Resources/Levels";
        private static readonly CarColor[] AllColors =
        {
            CarColor.Red,
            CarColor.Blue,
            CarColor.Green,
            CarColor.Yellow,
            CarColor.Purple,
            CarColor.Orange
        };

        private static readonly string[] DirectionNames = { "Up", "Down", "Left", "Right" };

        private LevelData _level;
        private string _currentFilePath = string.Empty;
        private bool _isDirty;

        private PaintTool _activeTool = PaintTool.Select;
        private CarColor _brushColor = CarColor.Red;
        private bool _brushMystery;
        private int _brushCrateHiddenColorIndex = 1; // 0 = Empty, 1..6 = CarColor
        private Direction _brushTunnelDirection = Direction.Down;
        private bool _brushTunnelRotate;

        private bool _hasSelectedCell;
        private GridPos _selectedCell;
        private int _activeZoneIndex = -1;

        // Layer visibility toggles
        private bool _showMovablePreview = true;
        private bool _showElevatorsLayer = true;
        private bool _showDarkZonesLayer = true;

        // Collapsible section foldouts
        private bool _foldLevelSettings = true;
        private bool _foldPaintTool = true;
        private bool _foldColorBalance = true;
        private bool _foldSelectedCell = true;
        private bool _foldElevators = true;
        private bool _foldDarkZones = true;
        private bool _foldValidation = true;
        private readonly Dictionary<int, bool> _elevatorItemFoldouts = new Dictionary<int, bool>();
        private readonly Dictionary<int, bool> _darkZoneItemFoldouts = new Dictionary<int, bool>();

        // Grid interaction state
        private bool _isDraggingPaint;
        private bool _dragEraseMode;
        private GridPos _lastDraggedCell = new GridPos(-1, -1);

        // Undo / Redo snapshot history
        private const int MaxUndoHistory = 100;
        private readonly List<string> _undoStack = new List<string>();
        private readonly List<string> _redoStack = new List<string>();
        private string _lastCommittedSnapshot = string.Empty;
        private bool _pendingDragUndoCommit;

        // Validation & Solver
        private int _solverBudget = LevelSolver.DefaultMaxStates;
        private LevelSolveResult _lastSolveResult;
        private bool _solveResultStale;
        private string _statusMessage = "Ready. Design a level, run Validate & Solve, then Save JSON.";
        private MessageType _statusMessageType = MessageType.Info;

        private Vector2 _leftScroll;
        private Vector2 _centerScroll;
        private Vector2 _rightScroll;

        private readonly HashSet<GridPos> _movablePreviewCells = new HashSet<GridPos>();
        private readonly Dictionary<CarColor, int> _colorCounts = new Dictionary<CarColor, int>();

        private GUIStyle _cellLabelStyle;
        private GUIStyle _smallBadgeStyle;
        private GUIStyle _centeredMiniStyle;
        private GUIStyle _foldoutHeaderStyle;
        private GUIStyle _bannerLabelStyle;

        [MenuItem("Tools/Car Match/Level Designer")]
        public static void ShowWindow()
        {
            LevelDesignerWindow window = GetWindow<LevelDesignerWindow>("Car Match Designer");
            window.minSize = new Vector2(1060f, 680f);
            window.Show();
        }

        private void OnEnable()
        {
            _activeTool = PaintTool.Select;
            _activeZoneIndex = -1;

            if (_level == null)
            {
                CreateNewLevel();
            }
            else if (string.IsNullOrEmpty(_lastCommittedSnapshot))
            {
                EnsureLevelInitialized();
                _lastCommittedSnapshot = CaptureSnapshot();
            }

            RefreshMovablePreview();
        }

        private void EnsureStyles()
        {
            if (_cellLabelStyle == null)
            {
                _cellLabelStyle = new GUIStyle(EditorStyles.boldLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 15,
                    normal = { textColor = Color.white }
                };
            }

            if (_smallBadgeStyle == null)
            {
                _smallBadgeStyle = new GUIStyle(EditorStyles.miniBoldLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 10,
                    normal = { textColor = Color.white }
                };
            }

            if (_centeredMiniStyle == null)
            {
                _centeredMiniStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.MiddleCenter
                };
            }

            if (_foldoutHeaderStyle == null)
            {
                _foldoutHeaderStyle = new GUIStyle(EditorStyles.foldout)
                {
                    fontStyle = FontStyle.Bold,
                    fontSize = 12
                };
            }

            if (_bannerLabelStyle == null)
            {
                _bannerLabelStyle = new GUIStyle(EditorStyles.miniBoldLabel)
                {
                    alignment = TextAnchor.MiddleLeft,
                    wordWrap = true,
                    normal = { textColor = Color.white }
                };
            }
        }

        private void OnGUI()
        {
            EnsureStyles();
            EnsureLevelInitialized();
            HandleGlobalEvents();

            DrawTopToolbar();

            EditorGUILayout.BeginHorizontal();
            DrawLeftPanel();
            DrawCenterGridPanel();
            DrawRightInspectorPanel();
            EditorGUILayout.EndHorizontal();

            DrawStatusBar();
        }

        private void HandleGlobalEvents()
        {
            Event evt = Event.current;
            if (evt == null)
            {
                return;
            }

            if (evt.type == EventType.MouseUp && (_isDraggingPaint || _pendingDragUndoCommit))
            {
                _isDraggingPaint = false;
                _lastDraggedCell = new GridPos(-1, -1);
                if (_pendingDragUndoCommit)
                {
                    _pendingDragUndoCommit = false;
                    CommitUndoSnapshotIfChanged();
                }
            }

            if (evt.type == EventType.KeyDown && !EditorGUIUtility.editingTextField && (evt.control || evt.command))
            {
                if (evt.keyCode == KeyCode.Z && !evt.shift)
                {
                    PerformUndo();
                    evt.Use();
                }
                else if (evt.keyCode == KeyCode.Y || (evt.keyCode == KeyCode.Z && evt.shift))
                {
                    PerformRedo();
                    evt.Use();
                }
            }
        }

        private void EnsureLevelInitialized()
        {
            if (_level == null)
            {
                CreateNewLevel();
            }

            _level.cars ??= new List<CarSpawnData>();
            _level.walls ??= new List<CellCoordData>();
            _level.crates ??= new List<CrateSpawnData>();
            _level.tunnels ??= new List<TunnelSpawnData>();
            _level.elevators ??= new List<ElevatorSpawnData>();
            _level.darkZones ??= new List<DarkZoneSpawnData>();
            _level.colorGates ??= new List<ColorGateSpawnData>();

            for (int i = 0; i < _level.elevators.Count; i++)
            {
                EnsureElevatorCellsPopulated(_level.elevators[i]);
            }

            for (int i = 0; i < _level.darkZones.Count; i++)
            {
                EnsureDarkZoneCellsPopulated(_level.darkZones[i]);
            }
        }

        private void DrawTopToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (GUILayout.Button("New", EditorStyles.toolbarButton, GUILayout.Width(48f)))
            {
                if (!_isDirty || EditorUtility.DisplayDialog(
                    "New Level",
                    "Discard unsaved changes and create a new level?",
                    "Create New",
                    "Cancel"))
                {
                    CreateNewLevel();
                }
            }

            if (GUILayout.Button("Load Level...", EditorStyles.toolbarDropDown, GUILayout.Width(96f)))
            {
                ShowLoadExistingLevelsMenu();
            }

            if (GUILayout.Button("Open...", EditorStyles.toolbarButton, GUILayout.Width(58f)))
            {
                OpenJsonFromDisk();
            }

            GUILayout.Space(6f);

            GUI.enabled = _undoStack.Count > 0;
            if (GUILayout.Button(new GUIContent($"Undo ({_undoStack.Count})", "Undo (Ctrl+Z)"), EditorStyles.toolbarButton, GUILayout.Width(68f)))
            {
                PerformUndo();
            }
            GUI.enabled = _redoStack.Count > 0;
            if (GUILayout.Button(new GUIContent($"Redo ({_redoStack.Count})", "Redo (Ctrl+Y)"), EditorStyles.toolbarButton, GUILayout.Width(68f)))
            {
                PerformRedo();
            }
            GUI.enabled = true;

            GUILayout.Space(8f);

            GUI.backgroundColor = new Color(0.35f, 0.72f, 1f);
            if (GUILayout.Button("Validate & Solve", EditorStyles.toolbarButton, GUILayout.Width(116f)))
            {
                RunValidateAndSolve();
            }

            GUI.backgroundColor = new Color(0.35f, 0.85f, 0.48f);
            string saveLabel = $"Save level_{Mathf.Max(1, _level.levelId):D2}.json";
            if (GUILayout.Button(saveLabel, EditorStyles.toolbarButton, GUILayout.Width(134f)))
            {
                SaveToLevelsFolder();
            }

            GUI.backgroundColor = Color.white;
            if (GUILayout.Button("Save As...", EditorStyles.toolbarButton, GUILayout.Width(72f)))
            {
                SaveJsonAs();
            }

            GUILayout.FlexibleSpace();

            string fileText = !string.IsNullOrEmpty(_currentFilePath) ? Path.GetFileName(_currentFilePath) : "Unsaved";
            GUILayout.Label(_isDirty ? fileText + " *" : fileText, EditorStyles.miniLabel);

            EditorGUILayout.EndHorizontal();
        }

        private void DrawLeftPanel()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(272f));
            _leftScroll = EditorGUILayout.BeginScrollView(
                _leftScroll,
                false,
                false,
                GUIStyle.none,
                GUI.skin.verticalScrollbar,
                GUIStyle.none);

            float prevLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 86f;

            // 1. Level Settings (collapsible)
            _foldLevelSettings = DrawSectionHeader("Level Settings", _foldLevelSettings);
            if (_foldLevelSettings)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                int newId = EditorGUILayout.IntField("Level ID", _level.levelId);
                if (newId != _level.levelId)
                {
                    _level.levelId = Mathf.Max(1, newId);
                    MarkEdited();
                }

                string newName = EditorGUILayout.TextField("Name", _level.levelName ?? string.Empty);
                if (newName != _level.levelName)
                {
                    _level.levelName = newName;
                    MarkEdited();
                }

                int newWidth = DrawCompactStepper("Width", _level.width, 2, 7);
                int newHeight = DrawCompactStepper("Height", _level.height, 2, 7);
                if (newWidth != _level.width || newHeight != _level.height)
                {
                    ResizeBoard(newWidth, newHeight);
                }

                int newTray = DrawCompactStepper("Tray Slots", _level.trayCapacity, 3, 9);
                if (newTray != _level.trayCapacity)
                {
                    _level.trayCapacity = newTray;
                    MarkEdited();
                }

                GUILayout.Space(2f);
                if (GUILayout.Button("Clear All Entities"))
                {
                    if (EditorUtility.DisplayDialog(
                        "Clear Board",
                        "Remove all cars, walls, crates, tunnels, gates, elevators, and dark zones?",
                        "Clear",
                        "Cancel"))
                    {
                        ClearAllEntities();
                    }
                }

                EditorGUILayout.EndVertical();
            }

            GUILayout.Space(4f);

            // 2. Paint Tool (collapsible)
            _foldPaintTool = DrawSectionHeader("Paint Tool", _foldPaintTool);
            if (_foldPaintTool)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                DrawToolButtonRow(PaintTool.Select, "Select", PaintTool.Car, "Car");
                DrawToolButtonRow(PaintTool.Wall, "Wall", PaintTool.Crate, "Crate");
                DrawToolButtonRow(PaintTool.Tunnel, "Tunnel", PaintTool.ColorGate, "Color Gate");
                DrawToolButton(PaintTool.Erase, "Erase Cell Entity");

                GUILayout.Space(4f);
                DrawToolOptions();

                EditorGUILayout.EndVertical();
            }

            GUILayout.Space(4f);

            // 3. Color Balance (collapsible)
            DrawColorBalanceSection();

            EditorGUIUtility.labelWidth = prevLabelWidth;
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private bool DrawSectionHeader(string title, bool expanded, Action drawRightButton = null)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            expanded = EditorGUILayout.Foldout(expanded, title, true, _foldoutHeaderStyle);
            if (drawRightButton != null)
            {
                GUILayout.FlexibleSpace();
                drawRightButton();
            }
            EditorGUILayout.EndHorizontal();
            return expanded;
        }

        private int DrawCompactStepper(string label, int value, int min, int max)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(label);
            GUI.enabled = value > min;
            if (GUILayout.Button("-", GUILayout.Width(26f)))
            {
                value = Mathf.Max(min, value - 1);
            }
            GUI.enabled = true;
            GUILayout.Label(value.ToString(), _centeredMiniStyle, GUILayout.Width(28f));
            GUI.enabled = value < max;
            if (GUILayout.Button("+", GUILayout.Width(26f)))
            {
                value = Mathf.Min(max, value + 1);
            }
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
            return value;
        }

        private void DrawToolButtonRow(PaintTool leftTool, string leftLabel, PaintTool rightTool, string rightLabel)
        {
            EditorGUILayout.BeginHorizontal();
            DrawToolButton(leftTool, leftLabel);
            DrawToolButton(rightTool, rightLabel);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawToolButton(PaintTool tool, string label)
        {
            bool selected = _activeTool == tool;
            Color prevBg = GUI.backgroundColor;
            if (selected)
            {
                GUI.backgroundColor = new Color(0.35f, 0.72f, 1f);
            }

            if (GUILayout.Button(label, GUILayout.Height(23f), GUILayout.MinWidth(0f)))
            {
                _activeTool = tool;
                _activeZoneIndex = -1;
            }

            GUI.backgroundColor = prevBg;
        }

        private void DrawToolOptions()
        {
            switch (_activeTool)
            {
                case PaintTool.Car:
                    EditorGUILayout.LabelField("Car Color", EditorStyles.miniBoldLabel);
                    DrawColorSwatchPicker(ref _brushColor);
                    _brushMystery = EditorGUILayout.Toggle("Mystery (?)", _brushMystery);
                    break;

                case PaintTool.Crate:
                    EditorGUILayout.LabelField("Hidden Car Inside Crate", EditorStyles.miniBoldLabel);
                    string[] crateOptions = { "None (Empty)", "Red", "Blue", "Green", "Yellow", "Purple", "Orange" };
                    _brushCrateHiddenColorIndex = EditorGUILayout.Popup(_brushCrateHiddenColorIndex, crateOptions);
                    break;

                case PaintTool.Tunnel:
                    EditorGUILayout.LabelField("Tunnel Settings", EditorStyles.miniBoldLabel);
                    _brushTunnelDirection = (Direction)EditorGUILayout.Popup("Direction", (int)_brushTunnelDirection, DirectionNames);
                    _brushTunnelRotate = EditorGUILayout.Toggle("Rotate CW", _brushTunnelRotate);
                    break;

                case PaintTool.ColorGate:
                    EditorGUILayout.LabelField("Gate Allowed Color", EditorStyles.miniBoldLabel);
                    DrawColorSwatchPicker(ref _brushColor);
                    break;

                case PaintTool.PaintElevatorCells:
                    EditorGUILayout.HelpBox($"Painting Elevator #{_activeZoneIndex + 1} shape on grid.\nLeft-Drag: Add | Right-Drag: Remove", MessageType.Info);
                    break;

                case PaintTool.MoveElevator:
                    EditorGUILayout.HelpBox($"Dragging Elevator #{_activeZoneIndex + 1} on grid.", MessageType.Info);
                    break;

                case PaintTool.PaintDarkZoneCells:
                    EditorGUILayout.HelpBox($"Painting Dark Zone #{_activeZoneIndex + 1} shape on grid.\nLeft-Drag: Add | Right-Drag: Remove", MessageType.Info);
                    break;

                case PaintTool.MoveDarkZone:
                    EditorGUILayout.HelpBox($"Dragging Dark Zone #{_activeZoneIndex + 1} on grid.", MessageType.Info);
                    break;

                case PaintTool.PickDarkSwitch:
                    EditorGUILayout.HelpBox($"Click any grid cell to place Switch #{_activeZoneIndex + 1}.", MessageType.Info);
                    break;

                default:
                    EditorGUILayout.LabelField("Tip: Right-click any cell to erase.", EditorStyles.miniLabel);
                    break;
            }
        }

        private void DrawColorSwatchPicker(ref CarColor selectedColor)
        {
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < AllColors.Length; i++)
            {
                CarColor color = AllColors[i];
                Color prevBg = GUI.backgroundColor;
                GUI.backgroundColor = VisualPalette.GetCarColor(color);
                string label = selectedColor == color
                    ? $"[{VisualPalette.GetColorShortCode(color)}]"
                    : VisualPalette.GetColorShortCode(color);
                if (GUILayout.Button(label, GUILayout.Height(23f), GUILayout.MinWidth(26f)))
                {
                    selectedColor = color;
                }
                GUI.backgroundColor = prevBg;
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawColorBalanceSection()
        {
            ComputeColorCounts(out int totalCars);
            string title = $"Color Balance ({totalCars} cars / {totalCars / 3}x3)";
            _foldColorBalance = DrawSectionHeader(title, _foldColorBalance);
            if (!_foldColorBalance)
            {
                return;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            bool allDivisible = totalCars >= 3;
            for (int i = 0; i < AllColors.Length; i++)
            {
                CarColor color = AllColors[i];
                _colorCounts.TryGetValue(color, out int count);
                int rem = count % 3;
                if (rem != 0)
                {
                    allDivisible = false;
                }

                EditorGUILayout.BeginHorizontal();
                Rect swatchRect = GUILayoutUtility.GetRect(12f, 12f, GUILayout.Width(12f));
                swatchRect.y += 3f;
                EditorGUI.DrawRect(swatchRect, VisualPalette.GetCarColor(color));

                EditorGUILayout.LabelField(color.ToString(), GUILayout.Width(54f));
                EditorGUILayout.LabelField(count.ToString(), EditorStyles.boldLabel, GUILayout.Width(26f));

                Color prevColor = GUI.color;
                if (count == 0)
                {
                    GUI.color = Color.gray;
                    EditorGUILayout.LabelField("-", EditorStyles.miniLabel, GUILayout.MinWidth(0f));
                }
                else if (rem == 0)
                {
                    GUI.color = new Color(0.35f, 0.9f, 0.45f);
                    EditorGUILayout.LabelField($"OK ({count / 3}x3)", EditorStyles.miniBoldLabel, GUILayout.MinWidth(0f));
                }
                else
                {
                    GUI.color = new Color(1f, 0.45f, 0.4f);
                    EditorGUILayout.LabelField($"need +{3 - rem}", EditorStyles.miniBoldLabel, GUILayout.MinWidth(0f));
                }
                GUI.color = prevColor;
                EditorGUILayout.EndHorizontal();
            }

            if (totalCars == 0)
            {
                EditorGUILayout.HelpBox("Place at least 3 cars of one color.", MessageType.Warning);
            }
            else if (allDivisible)
            {
                EditorGUILayout.HelpBox("All car counts are divisible by 3.", MessageType.Info);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawCenterGridPanel()
        {
            EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

            // Compact Layer Visibility Bar
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label($"Grid {_level.width}x{_level.height}", EditorStyles.miniBoldLabel, GUILayout.Width(64f));
            _showElevatorsLayer = GUILayout.Toggle(_showElevatorsLayer, "Elevators", EditorStyles.toolbarButton, GUILayout.Width(72f));
            _showDarkZonesLayer = GUILayout.Toggle(_showDarkZonesLayer, "Dark Zones", EditorStyles.toolbarButton, GUILayout.Width(80f));
            bool newPreview = GUILayout.Toggle(_showMovablePreview, "Movable", EditorStyles.toolbarButton, GUILayout.Width(66f));
            if (newPreview != _showMovablePreview)
            {
                _showMovablePreview = newPreview;
                RefreshMovablePreview();
            }
            GUILayout.FlexibleSpace();
            GUILayout.Label("LMB: Paint | RMB: Erase", EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();

            // Active Zone Editing Banner (prevents accidental edits!)
            DrawActiveZoneBanner();

            _centerScroll = EditorGUILayout.BeginScrollView(_centerScroll);

            float cellSize = Mathf.Clamp(420f / Mathf.Max(_level.width, _level.height), 48f, 74f);
            float coordMargin = 24f;
            float wallThickness = 10f;
            float exitBannerHeight = 26f;

            float boardPixelWidth = _level.width * cellSize;
            float boardPixelHeight = _level.height * cellSize;
            float totalWidth = coordMargin + wallThickness * 2f + boardPixelWidth + 16f;
            float totalHeight = coordMargin + wallThickness + boardPixelHeight + exitBannerHeight + 16f;

            Rect areaRect = GUILayoutUtility.GetRect(totalWidth, totalHeight, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            float originX = areaRect.x + Mathf.Max(8f, (areaRect.width - (coordMargin + wallThickness * 2f + boardPixelWidth)) * 0.5f) + coordMargin + wallThickness;
            float originY = areaRect.y + Mathf.Max(8f, (areaRect.height - (coordMargin + wallThickness + boardPixelHeight + exitBannerHeight)) * 0.5f) + coordMargin + wallThickness;

            // Coordinate headers
            for (int x = 0; x < _level.width; x++)
            {
                Rect labelRect = new Rect(originX + x * cellSize, originY - wallThickness - coordMargin + 2f, cellSize, coordMargin - 2f);
                GUI.Label(labelRect, x.ToString(), _centeredMiniStyle);
            }

            for (int y = 0; y < _level.height; y++)
            {
                Rect labelRect = new Rect(originX - wallThickness - coordMargin, originY + y * cellSize, coordMargin - 2f, cellSize);
                GUI.Label(labelRect, y.ToString(), _centeredMiniStyle);
            }

            // Outer walls (Top, Left, Right) + Asphalt floor
            Color borderWallColor = new Color(0.28f, 0.34f, 0.45f);
            EditorGUI.DrawRect(new Rect(originX - wallThickness, originY - wallThickness, boardPixelWidth + wallThickness * 2f, wallThickness), borderWallColor);
            EditorGUI.DrawRect(new Rect(originX - wallThickness, originY, wallThickness, boardPixelHeight), borderWallColor);
            EditorGUI.DrawRect(new Rect(originX + boardPixelWidth, originY, wallThickness, boardPixelHeight), borderWallColor);

            Rect floorRect = new Rect(originX, originY, boardPixelWidth, boardPixelHeight);
            EditorGUI.DrawRect(floorRect, VisualPalette.RoadColor);

            // Exit banner
            Rect exitRect = new Rect(originX, originY + boardPixelHeight, boardPixelWidth, exitBannerHeight);
            EditorGUI.DrawRect(exitRect, new Color(0.11f, 0.14f, 0.19f));
            EditorGUI.DrawRect(new Rect(originX, originY + boardPixelHeight, boardPixelWidth, 2f), new Color(0.95f, 0.78f, 0.25f));
            Color prevColor = GUI.color;
            GUI.color = new Color(0.95f, 0.78f, 0.25f);
            GUI.Label(exitRect, "v   EXIT ROAD   v", _smallBadgeStyle);
            GUI.color = prevColor;

            // Grid lines
            Color gridLineColor = new Color(1f, 1f, 1f, 0.06f);
            for (int x = 1; x < _level.width; x++)
            {
                EditorGUI.DrawRect(new Rect(originX + x * cellSize, originY, 1f, boardPixelHeight), gridLineColor);
            }
            for (int y = 1; y < _level.height; y++)
            {
                EditorGUI.DrawRect(new Rect(originX, originY + y * cellSize, boardPixelWidth, 1f), gridLineColor);
            }

            // Elevators layer (polyomino merged cells!)
            bool forceShowElevators = _activeTool == PaintTool.PaintElevatorCells || _activeTool == PaintTool.MoveElevator;
            if (_showElevatorsLayer || forceShowElevators)
            {
                DrawElevatorsOnGrid(originX, originY, cellSize);
            }

            // Cell entities
            for (int y = 0; y < _level.height; y++)
            {
                for (int x = 0; x < _level.width; x++)
                {
                    Rect cellRect = new Rect(originX + x * cellSize, originY + y * cellSize, cellSize, cellSize);
                    DrawCellEntity(x, y, cellRect);
                }
            }

            // Dark Zones layer (polyomino merged cells!)
            bool forceShowDarkZones = _activeTool == PaintTool.PaintDarkZoneCells
                || _activeTool == PaintTool.MoveDarkZone
                || _activeTool == PaintTool.PickDarkSwitch;
            if (_showDarkZonesLayer || forceShowDarkZones)
            {
                DrawDarkZonesOnGrid(originX, originY, cellSize);
            }

            // Selected cell outline
            if (_hasSelectedCell && _selectedCell.X >= 0 && _selectedCell.X < _level.width && _selectedCell.Y >= 0 && _selectedCell.Y < _level.height)
            {
                Rect selRect = new Rect(originX + _selectedCell.X * cellSize, originY + _selectedCell.Y * cellSize, cellSize, cellSize);
                DrawOutline(selRect, new Color(1f, 0.85f, 0.2f), 2.5f);
            }

            // Mouse handling
            HandleGridInput(originX, originY, cellSize, floorRect);

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawActiveZoneBanner()
        {
            if (!IsZoneToolActive())
            {
                return;
            }

            Color bannerColor;
            string text;
            switch (_activeTool)
            {
                case PaintTool.PaintElevatorCells:
                    bannerColor = new Color(0.14f, 0.42f, 0.68f);
                    text = $"PAINT ELEVATOR #{_activeZoneIndex + 1} SHAPE  |  Left-Drag: Add Cells  |  Right-Drag: Remove Cells";
                    break;
                case PaintTool.MoveElevator:
                    bannerColor = new Color(0.14f, 0.52f, 0.65f);
                    text = $"DRAG TO MOVE ELEVATOR #{_activeZoneIndex + 1}  |  Click & drag anywhere on grid to slide";
                    break;
                case PaintTool.PaintDarkZoneCells:
                    bannerColor = new Color(0.42f, 0.22f, 0.62f);
                    text = $"PAINT DARK ZONE #{_activeZoneIndex + 1} SHAPE  |  Left-Drag: Add Cells  |  Right-Drag: Remove Cells";
                    break;
                case PaintTool.MoveDarkZone:
                    bannerColor = new Color(0.50f, 0.25f, 0.58f);
                    text = $"DRAG TO MOVE DARK ZONE #{_activeZoneIndex + 1}  |  Click & drag anywhere on grid to slide";
                    break;
                case PaintTool.PickDarkSwitch:
                    bannerColor = new Color(0.62f, 0.46f, 0.08f);
                    text = $"PICK SWITCH FOR DARK ZONE #{_activeZoneIndex + 1}  |  Click target cell on grid";
                    break;
                default:
                    return;
            }

            Color prevBg = GUI.backgroundColor;
            GUI.backgroundColor = bannerColor;
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            GUI.backgroundColor = Color.white;
            GUILayout.Label(text, _bannerLabelStyle);
            if (GUILayout.Button("Done", GUILayout.Width(54f)))
            {
                _activeTool = PaintTool.Select;
                _activeZoneIndex = -1;
            }
            EditorGUILayout.EndHorizontal();
            GUI.backgroundColor = prevBg;
        }

        private bool IsZoneToolActive()
        {
            return _activeTool == PaintTool.PaintElevatorCells
                || _activeTool == PaintTool.MoveElevator
                || _activeTool == PaintTool.PaintDarkZoneCells
                || _activeTool == PaintTool.MoveDarkZone
                || _activeTool == PaintTool.PickDarkSwitch;
        }

        private void DrawElevatorsOnGrid(float originX, float originY, float cellSize)
        {
            for (int i = 0; i < _level.elevators.Count; i++)
            {
                ElevatorSpawnData elv = _level.elevators[i];
                List<GridPos> cells = elv.GetResolvedCells();
                if (cells.Count == 0)
                {
                    continue;
                }

                bool isActive = (_activeTool == PaintTool.PaintElevatorCells || _activeTool == PaintTool.MoveElevator) && _activeZoneIndex == i;
                bool connected = ZoneShapeHelper.AreCellsConnected(cells);
                Color fillColor = isActive ? new Color(0.22f, 0.44f, 0.65f, 0.68f) : new Color(0.16f, 0.30f, 0.44f, 0.52f);
                Color borderColor = !connected
                    ? new Color(1f, 0.3f, 0.3f)
                    : (isActive ? Color.white : VisualPalette.ElevatorBorderColor);

                DrawMergedZoneOnGrid(cells, originX, originY, cellSize, fillColor, borderColor, isActive ? 3f : 2.2f);

                // Badge on top-left-most cell
                GridPos anchor = GetTopLeftMostCell(cells);
                Rect badge = new Rect(originX + anchor.X * cellSize + 3f, originY + anchor.Y * cellSize + 2f, 54f, 14f);
                EditorGUI.DrawRect(badge, new Color(0.08f, 0.15f, 0.22f, 0.90f));
                Color prev = GUI.color;
                GUI.color = borderColor;
                GUI.Label(badge, $"ELV#{i + 1} {elv.floors?.Count ?? 0}F", _smallBadgeStyle);
                GUI.color = prev;
            }
        }

        private void DrawDarkZonesOnGrid(float originX, float originY, float cellSize)
        {
            for (int i = 0; i < _level.darkZones.Count; i++)
            {
                DarkZoneSpawnData zone = _level.darkZones[i];
                List<GridPos> cells = zone.GetResolvedCells();
                Color accent = VisualPalette.GetDarkZoneAccentColor(i);
                bool isActive = (_activeTool == PaintTool.PaintDarkZoneCells || _activeTool == PaintTool.MoveDarkZone || _activeTool == PaintTool.PickDarkSwitch) && _activeZoneIndex == i;

                if (cells.Count > 0)
                {
                    bool connected = ZoneShapeHelper.AreCellsConnected(cells);
                    Color fillColor = isActive ? new Color(0.06f, 0.08f, 0.16f, 0.62f) : new Color(0.04f, 0.05f, 0.10f, 0.46f);
                    Color borderColor = !connected ? new Color(1f, 0.3f, 0.3f) : accent;

                    DrawMergedZoneOnGrid(cells, originX, originY, cellSize, fillColor, borderColor, isActive ? 3f : 2.2f);

                    GridPos anchor = GetTopRightMostCell(cells);
                    Rect badge = new Rect(originX + (anchor.X + 1) * cellSize - 54f, originY + anchor.Y * cellSize + 2f, 52f, 14f);
                    EditorGUI.DrawRect(badge, new Color(0.08f, 0.10f, 0.16f, 0.92f));
                    Color prevBadge = GUI.color;
                    GUI.color = borderColor;
                    GUI.Label(badge, $"DARK #{i + 1}", _smallBadgeStyle);
                    GUI.color = prevBadge;
                }

                // Switch badge
                if (zone.switchX >= 0 && zone.switchX < _level.width && zone.switchY >= 0 && zone.switchY < _level.height)
                {
                    Rect swCell = new Rect(originX + zone.switchX * cellSize, originY + zone.switchY * cellSize, cellSize, cellSize);
                    DrawOutline(new Rect(swCell.x + 2f, swCell.y + 2f, swCell.width - 4f, swCell.height - 4f), accent, isActive ? 3f : 2f);
                    Rect swBadge = new Rect(swCell.x + 3f, swCell.yMax - 15f, swCell.width - 6f, 13f);
                    EditorGUI.DrawRect(swBadge, new Color(0.08f, 0.10f, 0.16f, 0.92f));
                    Color prev = GUI.color;
                    GUI.color = accent;
                    GUI.Label(swBadge, $"SW #{i + 1}", _smallBadgeStyle);
                    GUI.color = prev;
                }
            }
        }

        private static void DrawMergedZoneOnGrid(
            List<GridPos> cells,
            float originX,
            float originY,
            float cellSize,
            Color fillColor,
            Color borderColor,
            float borderThickness)
        {
            var cellSet = new HashSet<GridPos>(cells);
            for (int i = 0; i < cells.Count; i++)
            {
                GridPos c = cells[i];
                bool connUp = cellSet.Contains(c.Up);
                bool connDown = cellSet.Contains(c.Down);
                bool connLeft = cellSet.Contains(c.Left);
                bool connRight = cellSet.Contains(c.Right);

                float padL = connLeft ? 0f : 1.5f;
                float padR = connRight ? 0f : 1.5f;
                float padT = connUp ? 0f : 1.5f;
                float padB = connDown ? 0f : 1.5f;

                Rect r = new Rect(
                    originX + c.X * cellSize + padL,
                    originY + c.Y * cellSize + padT,
                    cellSize - padL - padR,
                    cellSize - padT - padB);

                EditorGUI.DrawRect(r, fillColor);

                if (!connUp) EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, borderThickness), borderColor);
                if (!connDown) EditorGUI.DrawRect(new Rect(r.x, r.yMax - borderThickness, r.width, borderThickness), borderColor);
                if (!connLeft) EditorGUI.DrawRect(new Rect(r.x, r.y, borderThickness, r.height), borderColor);
                if (!connRight) EditorGUI.DrawRect(new Rect(r.xMax - borderThickness, r.y, borderThickness, r.height), borderColor);
            }
        }

        private void DrawCellEntity(int x, int y, Rect cellRect)
        {
            if (HasWallAt(x, y))
            {
                float padL = HasWallAt(x - 1, y) ? 0f : 3f;
                float padR = HasWallAt(x + 1, y) ? 0f : 3f;
                float padT = HasWallAt(x, y - 1) ? 0f : 3f;
                float padB = HasWallAt(x, y + 1) ? 0f : 3f;
                Rect wallRect = new Rect(
                    cellRect.x + padL,
                    cellRect.y + padT,
                    cellRect.width - padL - padR,
                    cellRect.height - padT - padB);
                EditorGUI.DrawRect(wallRect, VisualPalette.WallColor);
                Color prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.35f);
                GUI.Label(cellRect, "W", _smallBadgeStyle);
                GUI.color = prev;
                return;
            }

            CarSpawnData car = FindCarAt(x, y);
            if (car != null)
            {
                CarColor color = CarColorParser.TryParse(car.color, out CarColor parsed) ? parsed : CarColor.Red;
                Color bodyColor = VisualPalette.GetCarColor(color);
                Rect carRect = new Rect(cellRect.x + 5f, cellRect.y + 5f, cellRect.width - 10f, cellRect.height - 10f);
                EditorGUI.DrawRect(carRect, bodyColor);

                if (_showMovablePreview && _movablePreviewCells.Contains(new GridPos(x, y)))
                {
                    DrawOutline(carRect, Color.white, 2.5f);
                }

                string text = VisualPalette.GetColorShortCode(color);
                if (car.isMystery)
                {
                    text += "?";
                }
                GUI.Label(carRect, text, _cellLabelStyle);
                return;
            }

            CrateSpawnData crate = FindCrateAt(x, y);
            if (crate != null)
            {
                Rect crateRect = new Rect(cellRect.x + 4f, cellRect.y + 4f, cellRect.width - 8f, cellRect.height - 8f);
                EditorGUI.DrawRect(crateRect, VisualPalette.CrateColor);
                DrawOutline(crateRect, new Color(0.45f, 0.28f, 0.14f), 2f);

                if (!string.IsNullOrWhiteSpace(crate.hiddenColor) && CarColorParser.TryParse(crate.hiddenColor, out CarColor hidden))
                {
                    Rect dot = new Rect(crateRect.center.x - 11f, crateRect.center.y - 11f, 22f, 22f);
                    EditorGUI.DrawRect(dot, VisualPalette.GetCarColor(hidden));
                    DrawOutline(dot, Color.white, 1f);
                    GUI.Label(dot, VisualPalette.GetColorShortCode(hidden), _smallBadgeStyle);
                }
                else
                {
                    GUI.Label(crateRect, "X", _cellLabelStyle);
                }
                return;
            }

            TunnelSpawnData tunnel = FindTunnelAt(x, y);
            if (tunnel != null)
            {
                Rect tunnelRect = new Rect(cellRect.x + 3f, cellRect.y + 3f, cellRect.width - 6f, cellRect.height - 6f);
                EditorGUI.DrawRect(tunnelRect, VisualPalette.TunnelColor);
                Color border = tunnel.rotateClockwiseOnSpawn ? new Color(0.95f, 0.65f, 0.2f) : new Color(0.55f, 0.64f, 0.78f);
                DrawOutline(tunnelRect, border, 2f);

                string arrow = GetDirectionGlyph(tunnel.spawnDirection);
                string spin = tunnel.rotateClockwiseOnSpawn ? " R" : string.Empty;
                int queueCount = tunnel.queue != null ? tunnel.queue.Count : 0;

                Color prev = GUI.color;
                GUI.color = new Color(1f, 0.85f, 0.25f);
                GUI.Label(new Rect(tunnelRect.x, tunnelRect.y + 2f, tunnelRect.width, tunnelRect.height * 0.52f), arrow + spin, _cellLabelStyle);
                GUI.color = Color.white;
                GUI.Label(new Rect(tunnelRect.x, tunnelRect.y + tunnelRect.height * 0.52f, tunnelRect.width, tunnelRect.height * 0.44f), $"Q:{queueCount}", _smallBadgeStyle);
                GUI.color = prev;
                return;
            }

            ColorGateSpawnData gate = FindColorGateAt(x, y);
            if (gate != null)
            {
                CarColor gateColor = CarColorParser.TryParse(gate.allowedColor, out CarColor parsed) ? parsed : CarColor.Red;
                Color c = VisualPalette.GetCarColor(gateColor);
                Rect gateRect = new Rect(cellRect.x + 4f, cellRect.y + 4f, cellRect.width - 8f, cellRect.height - 8f);
                EditorGUI.DrawRect(gateRect, new Color(c.r, c.g, c.b, 0.35f));
                DrawOutline(gateRect, c, 3f);
                GUI.Label(gateRect, $"G:{VisualPalette.GetColorShortCode(gateColor)}", _smallBadgeStyle);
            }
        }

        private void HandleGridInput(float originX, float originY, float cellSize, Rect floorRect)
        {
            Event evt = Event.current;
            if (evt == null)
            {
                return;
            }

            if (evt.type == EventType.MouseUp)
            {
                _isDraggingPaint = false;
                _lastDraggedCell = new GridPos(-1, -1);
                return;
            }

            if (evt.type != EventType.MouseDown && evt.type != EventType.MouseDrag)
            {
                return;
            }

            if (!floorRect.Contains(evt.mousePosition))
            {
                return;
            }

            int x = Mathf.FloorToInt((evt.mousePosition.x - originX) / cellSize);
            int y = Mathf.FloorToInt((evt.mousePosition.y - originY) / cellSize);
            if (x < 0 || x >= _level.width || y < 0 || y >= _level.height)
            {
                return;
            }

            GridPos cell = new GridPos(x, y);

            // Handle Zone Shape Painting & Moving cleanly without disturbing board entities
            if (_activeTool == PaintTool.PaintElevatorCells)
            {
                HandleZonePaintInput(evt, cell, isElevator: true);
                return;
            }

            if (_activeTool == PaintTool.PaintDarkZoneCells)
            {
                HandleZonePaintInput(evt, cell, isElevator: false);
                return;
            }

            if (_activeTool == PaintTool.MoveElevator || _activeTool == PaintTool.MoveDarkZone)
            {
                HandleZoneMoveDragInput(evt, cell, isElevator: _activeTool == PaintTool.MoveElevator);
                return;
            }

            if (evt.type == EventType.MouseDown)
            {
                GUI.FocusControl(null);
                _selectedCell = cell;
                _hasSelectedCell = true;

                if (evt.button == 1)
                {
                    _isDraggingPaint = true;
                    _dragEraseMode = true;
                    _lastDraggedCell = cell;
                    EraseCellEntity(x, y);
                    evt.Use();
                    Repaint();
                    return;
                }

                if (evt.button == 0)
                {
                    _dragEraseMode = false;
                    _isDraggingPaint = _activeTool == PaintTool.Car
                        || _activeTool == PaintTool.Wall
                        || _activeTool == PaintTool.Crate
                        || _activeTool == PaintTool.Erase;
                    _lastDraggedCell = cell;
                    ApplyToolAtCell(x, y);
                    evt.Use();
                    Repaint();
                }
            }
            else if (evt.type == EventType.MouseDrag && _isDraggingPaint && cell != _lastDraggedCell)
            {
                _lastDraggedCell = cell;
                _selectedCell = cell;
                _hasSelectedCell = true;

                if (_dragEraseMode)
                {
                    EraseCellEntity(x, y);
                }
                else
                {
                    ApplyToolAtCell(x, y);
                }

                evt.Use();
                Repaint();
            }
        }

        private void HandleZonePaintInput(Event evt, GridPos cell, bool isElevator)
        {
            if (evt.type == EventType.MouseDown && (evt.button == 0 || evt.button == 1))
            {
                GUI.FocusControl(null);
                _isDraggingPaint = true;
                _dragEraseMode = evt.button == 1;
                _lastDraggedCell = cell;
                ApplyZoneCellPaint(cell, isElevator, remove: _dragEraseMode);
                evt.Use();
                Repaint();
            }
            else if (evt.type == EventType.MouseDrag && _isDraggingPaint && cell != _lastDraggedCell)
            {
                _lastDraggedCell = cell;
                ApplyZoneCellPaint(cell, isElevator, remove: _dragEraseMode);
                evt.Use();
                Repaint();
            }
        }

        private void HandleZoneMoveDragInput(Event evt, GridPos cell, bool isElevator)
        {
            if (evt.type == EventType.MouseDown && evt.button == 0)
            {
                GUI.FocusControl(null);
                _isDraggingPaint = true;
                _lastDraggedCell = cell;
                evt.Use();
            }
            else if (evt.type == EventType.MouseDrag && _isDraggingPaint && cell != _lastDraggedCell)
            {
                int dx = cell.X - _lastDraggedCell.X;
                int dy = cell.Y - _lastDraggedCell.Y;
                _lastDraggedCell = cell;

                if (isElevator && _activeZoneIndex >= 0 && _activeZoneIndex < _level.elevators.Count)
                {
                    ShiftElevator(_level.elevators[_activeZoneIndex], dx, dy);
                }
                else if (!isElevator && _activeZoneIndex >= 0 && _activeZoneIndex < _level.darkZones.Count)
                {
                    ShiftDarkZone(_level.darkZones[_activeZoneIndex], dx, dy, moveSwitchToo: false);
                }

                evt.Use();
                Repaint();
            }
        }

        private void ApplyZoneCellPaint(GridPos cell, bool isElevator, bool remove)
        {
            if (isElevator)
            {
                if (_activeZoneIndex < 0 || _activeZoneIndex >= _level.elevators.Count)
                {
                    return;
                }

                ElevatorSpawnData elv = _level.elevators[_activeZoneIndex];
                EnsureElevatorCellsPopulated(elv);

                if (remove)
                {
                    if (elv.cells.Count <= 1)
                    {
                        return;
                    }
                    int removed = elv.cells.RemoveAll(c => c.x == cell.X && c.y == cell.Y);
                    if (removed > 0)
                    {
                        SyncElevatorBoundsAndFloorCars(elv);
                        MarkEdited();
                    }
                }
                else
                {
                    // Prevent overlapping another elevator
                    for (int i = 0; i < _level.elevators.Count; i++)
                    {
                        if (i == _activeZoneIndex) continue;
                        if (_level.elevators[i].GetResolvedCells().Contains(cell))
                        {
                            SetStatus($"Cell {cell} already belongs to Elevator #{i + 1}.", MessageType.Warning);
                            return;
                        }
                    }

                    if (!ContainsCellCoord(elv.cells, cell.X, cell.Y))
                    {
                        elv.cells.Add(new CellCoordData { x = cell.X, y = cell.Y });
                        SyncElevatorBoundsAndFloorCars(elv);
                        MarkEdited();
                    }
                }
            }
            else
            {
                if (_activeZoneIndex < 0 || _activeZoneIndex >= _level.darkZones.Count)
                {
                    return;
                }

                DarkZoneSpawnData zone = _level.darkZones[_activeZoneIndex];
                EnsureDarkZoneCellsPopulated(zone);

                if (remove)
                {
                    if (zone.cells.Count <= 1)
                    {
                        return;
                    }
                    int removed = zone.cells.RemoveAll(c => c.x == cell.X && c.y == cell.Y);
                    if (removed > 0)
                    {
                        SyncDarkZoneBounds(zone);
                        MarkEdited();
                    }
                }
                else
                {
                    for (int i = 0; i < _level.darkZones.Count; i++)
                    {
                        if (i == _activeZoneIndex) continue;
                        if (_level.darkZones[i].GetResolvedCells().Contains(cell))
                        {
                            SetStatus($"Cell {cell} already belongs to Dark Zone #{i + 1}.", MessageType.Warning);
                            return;
                        }
                    }

                    if (!ContainsCellCoord(zone.cells, cell.X, cell.Y))
                    {
                        zone.cells.Add(new CellCoordData { x = cell.X, y = cell.Y });
                        SyncDarkZoneBounds(zone);
                        MarkEdited();
                    }
                }
            }
        }

        private void ApplyToolAtCell(int x, int y)
        {
            switch (_activeTool)
            {
                case PaintTool.Select:
                    break;

                case PaintTool.Erase:
                    EraseCellEntity(x, y);
                    break;

                case PaintTool.Car:
                    EraseCellEntity(x, y);
                    _level.cars.Add(new CarSpawnData
                    {
                        x = x,
                        y = y,
                        color = _brushColor.ToString(),
                        isMystery = _brushMystery
                    });
                    MarkEdited();
                    break;

                case PaintTool.Wall:
                    EraseCellEntity(x, y);
                    _level.walls.Add(new CellCoordData { x = x, y = y });
                    MarkEdited();
                    break;

                case PaintTool.Crate:
                    EraseCellEntity(x, y);
                    string hidden = _brushCrateHiddenColorIndex > 0
                        ? AllColors[_brushCrateHiddenColorIndex - 1].ToString()
                        : string.Empty;
                    _level.crates.Add(new CrateSpawnData
                    {
                        x = x,
                        y = y,
                        hiddenColor = hidden
                    });
                    MarkEdited();
                    break;

                case PaintTool.Tunnel:
                    TunnelSpawnData existingTunnel = FindTunnelAt(x, y);
                    if (existingTunnel != null)
                    {
                        existingTunnel.spawnDirection = _brushTunnelDirection.ToString();
                        existingTunnel.rotateClockwiseOnSpawn = _brushTunnelRotate;
                    }
                    else
                    {
                        EraseCellEntity(x, y);
                        _level.tunnels.Add(new TunnelSpawnData
                        {
                            x = x,
                            y = y,
                            spawnDirection = _brushTunnelDirection.ToString(),
                            rotateClockwiseOnSpawn = _brushTunnelRotate,
                            queue = new List<string> { _brushColor.ToString() }
                        });
                    }
                    MarkEdited();
                    break;

                case PaintTool.ColorGate:
                    EraseCellEntity(x, y);
                    _level.colorGates.Add(new ColorGateSpawnData
                    {
                        x = x,
                        y = y,
                        allowedColor = _brushColor.ToString()
                    });
                    MarkEdited();
                    break;

                case PaintTool.PickDarkSwitch:
                    if (_activeZoneIndex >= 0 && _activeZoneIndex < _level.darkZones.Count)
                    {
                        _level.darkZones[_activeZoneIndex].switchX = x;
                        _level.darkZones[_activeZoneIndex].switchY = y;
                        _activeTool = PaintTool.Select;
                        _activeZoneIndex = -1;
                        MarkEdited();
                    }
                    break;
            }
        }

        private void DrawRightInspectorPanel()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(332f));
            _rightScroll = EditorGUILayout.BeginScrollView(
                _rightScroll,
                false,
                false,
                GUIStyle.none,
                GUI.skin.verticalScrollbar,
                GUIStyle.none);

            float prevLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 112f;

            // 1. Selected Cell Inspector (collapsible)
            DrawSelectedCellInspector();

            GUILayout.Space(4f);

            // 2. Elevators Manager (collapsible)
            DrawElevatorsInspector();

            GUILayout.Space(4f);

            // 3. Dark Zones Manager (collapsible)
            DrawDarkZonesInspector();

            GUILayout.Space(4f);

            // 4. Validation & Solver Results (collapsible)
            DrawValidationAndSolverPanel();

            EditorGUIUtility.labelWidth = prevLabelWidth;
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawSelectedCellInspector()
        {
            string title = _hasSelectedCell ? $"Selected Cell ({_selectedCell.X}, {_selectedCell.Y})" : "Selected Cell";
            _foldSelectedCell = DrawSectionHeader(title, _foldSelectedCell);
            if (!_foldSelectedCell)
            {
                return;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            if (!_hasSelectedCell)
            {
                EditorGUILayout.LabelField("Click any cell on the grid to inspect.", EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();
                return;
            }

            int x = _selectedCell.X;
            int y = _selectedCell.Y;

            CarSpawnData car = FindCarAt(x, y);
            if (car != null)
            {
                CarColor currentColor = CarColorParser.TryParse(car.color, out CarColor parsed) ? parsed : CarColor.Red;
                CarColor updatedColor = currentColor;
                EditorGUILayout.LabelField("Entity: Car", EditorStyles.boldLabel);
                DrawColorSwatchPicker(ref updatedColor);
                if (updatedColor != currentColor)
                {
                    car.color = updatedColor.ToString();
                    MarkEdited();
                }

                bool mystery = EditorGUILayout.Toggle("Mystery Car", car.isMystery);
                if (mystery != car.isMystery)
                {
                    car.isMystery = mystery;
                    MarkEdited();
                }

                if (GUILayout.Button("Delete Car"))
                {
                    _level.cars.Remove(car);
                    MarkEdited();
                }

                EditorGUILayout.EndVertical();
                return;
            }

            CrateSpawnData crate = FindCrateAt(x, y);
            if (crate != null)
            {
                EditorGUILayout.LabelField("Entity: Crate", EditorStyles.boldLabel);
                int idx = 0;
                if (!string.IsNullOrWhiteSpace(crate.hiddenColor) && CarColorParser.TryParse(crate.hiddenColor, out CarColor parsed))
                {
                    idx = Array.IndexOf(AllColors, parsed) + 1;
                }

                string[] crateOptions = { "None (Empty)", "Red", "Blue", "Green", "Yellow", "Purple", "Orange" };
                int newIdx = EditorGUILayout.Popup("Hidden Car", idx, crateOptions);
                if (newIdx != idx)
                {
                    crate.hiddenColor = newIdx > 0 ? AllColors[newIdx - 1].ToString() : string.Empty;
                    MarkEdited();
                }

                if (GUILayout.Button("Delete Crate"))
                {
                    _level.crates.Remove(crate);
                    MarkEdited();
                }

                EditorGUILayout.EndVertical();
                return;
            }

            TunnelSpawnData tunnel = FindTunnelAt(x, y);
            if (tunnel != null)
            {
                EditorGUILayout.LabelField("Entity: Tunnel", EditorStyles.boldLabel);
                Direction dir = DirectionParser.TryParse(tunnel.spawnDirection, out Direction parsedDir) ? parsedDir : Direction.Down;
                Direction newDir = (Direction)EditorGUILayout.Popup("Direction", (int)dir, DirectionNames);
                if (newDir != dir)
                {
                    tunnel.spawnDirection = newDir.ToString();
                    MarkEdited();
                }

                bool rotate = EditorGUILayout.Toggle("Rotate Clockwise", tunnel.rotateClockwiseOnSpawn);
                if (rotate != tunnel.rotateClockwiseOnSpawn)
                {
                    tunnel.rotateClockwiseOnSpawn = rotate;
                    MarkEdited();
                }

                tunnel.queue ??= new List<string>();
                EditorGUILayout.LabelField($"Queue ({tunnel.queue.Count}) - click color to add:", EditorStyles.miniBoldLabel);

                EditorGUILayout.BeginHorizontal();
                for (int i = 0; i < AllColors.Length; i++)
                {
                    CarColor c = AllColors[i];
                    Color prevBg = GUI.backgroundColor;
                    GUI.backgroundColor = VisualPalette.GetCarColor(c);
                    if (GUILayout.Button("+" + VisualPalette.GetColorShortCode(c), GUILayout.Height(22f), GUILayout.MinWidth(26f)))
                    {
                        tunnel.queue.Add(c.ToString());
                        MarkEdited();
                    }
                    GUI.backgroundColor = prevBg;
                }
                EditorGUILayout.EndHorizontal();

                for (int q = 0; q < tunnel.queue.Count; q++)
                {
                    EditorGUILayout.BeginHorizontal();
                    CarColor qColor = CarColorParser.TryParse(tunnel.queue[q], out CarColor qc) ? qc : CarColor.Red;
                    Rect sw = GUILayoutUtility.GetRect(12f, 14f, GUILayout.Width(12f));
                    sw.y += 2f;
                    EditorGUI.DrawRect(sw, VisualPalette.GetCarColor(qColor));
                    EditorGUILayout.LabelField($"#{q + 1} {tunnel.queue[q]}", GUILayout.MinWidth(60f));

                    GUI.enabled = q > 0;
                    if (GUILayout.Button("^", GUILayout.Width(22f)))
                    {
                        string tmp = tunnel.queue[q - 1];
                        tunnel.queue[q - 1] = tunnel.queue[q];
                        tunnel.queue[q] = tmp;
                        MarkEdited();
                    }
                    GUI.enabled = q < tunnel.queue.Count - 1;
                    if (GUILayout.Button("v", GUILayout.Width(22f)))
                    {
                        string tmp = tunnel.queue[q + 1];
                        tunnel.queue[q + 1] = tunnel.queue[q];
                        tunnel.queue[q] = tmp;
                        MarkEdited();
                    }
                    GUI.enabled = true;

                    if (GUILayout.Button("X", GUILayout.Width(22f)))
                    {
                        tunnel.queue.RemoveAt(q);
                        MarkEdited();
                        EditorGUILayout.EndHorizontal();
                        break;
                    }
                    EditorGUILayout.EndHorizontal();
                }

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Clear Queue"))
                {
                    tunnel.queue.Clear();
                    MarkEdited();
                }
                if (GUILayout.Button("Delete Tunnel"))
                {
                    _level.tunnels.Remove(tunnel);
                    MarkEdited();
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.EndVertical();
                return;
            }

            ColorGateSpawnData gate = FindColorGateAt(x, y);
            if (gate != null)
            {
                EditorGUILayout.LabelField("Entity: Color Gate", EditorStyles.boldLabel);
                CarColor currentColor = CarColorParser.TryParse(gate.allowedColor, out CarColor parsed) ? parsed : CarColor.Red;
                CarColor updatedColor = currentColor;
                DrawColorSwatchPicker(ref updatedColor);
                if (updatedColor != currentColor)
                {
                    gate.allowedColor = updatedColor.ToString();
                    MarkEdited();
                }

                if (GUILayout.Button("Delete Color Gate"))
                {
                    _level.colorGates.Remove(gate);
                    MarkEdited();
                }

                EditorGUILayout.EndVertical();
                return;
            }

            if (HasWallAt(x, y))
            {
                EditorGUILayout.LabelField("Entity: Wall", EditorStyles.boldLabel);
                if (GUILayout.Button("Delete Wall"))
                {
                    EraseCellEntity(x, y);
                }

                EditorGUILayout.EndVertical();
                return;
            }

            EditorGUILayout.LabelField("Empty Cell", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
        }

        private void DrawElevatorsInspector()
        {
            _foldElevators = DrawSectionHeader($"Elevators ({_level.elevators.Count})", _foldElevators, () =>
            {
                if (GUILayout.Button("+ Add", EditorStyles.toolbarButton, GUILayout.Width(48f)))
                {
                    AddNewElevator();
                }
            });

            if (!_foldElevators)
            {
                return;
            }

            if (_level.elevators.Count == 0)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField("No elevators. Click '+ Add' to create one.", EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();
                return;
            }

            for (int i = 0; i < _level.elevators.Count; i++)
            {
                ElevatorSpawnData elv = _level.elevators[i];
                EnsureElevatorCellsPopulated(elv);
                elv.floors ??= new List<ElevatorFloorData>();

                List<GridPos> cells = elv.GetResolvedCells();
                bool connected = ZoneShapeHelper.AreCellsConnected(cells);
                bool itemOpen = !_elevatorItemFoldouts.TryGetValue(i, out bool stored) || stored;

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                // Item header row
                EditorGUILayout.BeginHorizontal();
                itemOpen = EditorGUILayout.Foldout(itemOpen, $"Elevator #{i + 1} ({cells.Count}c, {elv.floors.Count}F)", true, EditorStyles.foldoutHeader);
                _elevatorItemFoldouts[i] = itemOpen;
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("X", GUILayout.Width(22f)))
                {
                    RemoveElevatorAt(i);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();

                if (!itemOpen)
                {
                    EditorGUILayout.EndVertical();
                    continue;
                }

                if (!connected)
                {
                    EditorGUILayout.HelpBox("Cells are disconnected! Paint cells so all tiles touch 4-directionally.", MessageType.Error);
                }

                // Interactive Shape Paint & Move Buttons
                bool isPainting = _activeTool == PaintTool.PaintElevatorCells && _activeZoneIndex == i;
                bool isMoving = _activeTool == PaintTool.MoveElevator && _activeZoneIndex == i;

                EditorGUILayout.BeginHorizontal();
                Color prevBg = GUI.backgroundColor;
                GUI.backgroundColor = isPainting ? new Color(0.35f, 0.78f, 1f) : Color.white;
                if (GUILayout.Button(isPainting ? "Painting..." : "Paint Shape", GUILayout.Height(22f)))
                {
                    ToggleZoneTool(PaintTool.PaintElevatorCells, i);
                }

                GUI.backgroundColor = isMoving ? new Color(0.35f, 0.85f, 0.72f) : Color.white;
                if (GUILayout.Button(isMoving ? "Dragging..." : "Drag Move", GUILayout.Height(22f)))
                {
                    ToggleZoneTool(PaintTool.MoveElevator, i);
                }
                GUI.backgroundColor = prevBg;
                EditorGUILayout.EndHorizontal();

                // Quick 1-click nudge arrows
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Nudge:", EditorStyles.miniLabel, GUILayout.Width(44f));
                if (GUILayout.Button("<", GUILayout.Width(26f))) ShiftElevator(elv, -1, 0);
                if (GUILayout.Button(">", GUILayout.Width(26f))) ShiftElevator(elv, 1, 0);
                if (GUILayout.Button("^", GUILayout.Width(26f))) ShiftElevator(elv, 0, -1);
                if (GUILayout.Button("v", GUILayout.Width(26f))) ShiftElevator(elv, 0, 1);
                GUILayout.FlexibleSpace();
                GUILayout.Label($"Box {elv.width}x{elv.height}", EditorStyles.miniLabel);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(3f);

                // Underground floors editor
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Floors ({elv.floors.Count})", EditorStyles.miniBoldLabel);
                if (GUILayout.Button("+ Floor", GUILayout.Width(58f)))
                {
                    elv.floors.Add(new ElevatorFloorData { cars = new List<ElevatorCarSpawnData>() });
                    MarkEdited();
                }
                EditorGUILayout.EndHorizontal();

                var cellSet = new HashSet<GridPos>(cells);
                for (int f = 0; f < elv.floors.Count; f++)
                {
                    ElevatorFloorData floor = elv.floors[f];
                    floor.cars ??= new List<ElevatorCarSpawnData>();

                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField($"Floor {f + 1} ({floor.cars.Count} cars)", EditorStyles.miniLabel);
                    if (GUILayout.Button("Fill", GUILayout.Width(36f)))
                    {
                        FillElevatorFloor(elv, floor, _brushColor);
                    }
                    if (GUILayout.Button("-", GUILayout.Width(22f)))
                    {
                        elv.floors.RemoveAt(f);
                        MarkEdited();
                        EditorGUILayout.EndHorizontal();
                        break;
                    }
                    EditorGUILayout.EndHorizontal();

                    DrawElevatorFloorMiniGrid(elv, floor, cellSet);
                }

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawElevatorFloorMiniGrid(ElevatorSpawnData elv, ElevatorFloorData floor, HashSet<GridPos> activeCells)
        {
            float miniSize = Mathf.Clamp(220f / Mathf.Max(1, elv.width), 20f, 26f);
            for (int ly = 0; ly < elv.height; ly++)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(6f);
                for (int lx = 0; lx < elv.width; lx++)
                {
                    GridPos worldPos = new GridPos(elv.x + lx, elv.y + ly);
                    Rect btnRect = GUILayoutUtility.GetRect(miniSize, miniSize, GUILayout.Width(miniSize), GUILayout.Height(miniSize));

                    if (!activeCells.Contains(worldPos))
                    {
                        // Blank cell outside non-rectangular L/T shape
                        continue;
                    }

                    ElevatorCarSpawnData existing = FindElevatorFloorCar(floor, lx, ly);
                    Color prevBg = GUI.backgroundColor;
                    string label = ".";
                    if (existing != null && CarColorParser.TryParse(existing.color, out CarColor c))
                    {
                        GUI.backgroundColor = VisualPalette.GetCarColor(c);
                        label = VisualPalette.GetColorShortCode(c);
                    }
                    else
                    {
                        GUI.backgroundColor = new Color(0.22f, 0.26f, 0.33f);
                    }

                    if (Event.current.type == EventType.MouseDown && Event.current.button == 1 && btnRect.Contains(Event.current.mousePosition))
                    {
                        if (existing != null)
                        {
                            floor.cars.Remove(existing);
                            MarkEdited();
                            Event.current.Use();
                            Repaint();
                        }
                    }
                    else if (GUI.Button(btnRect, label))
                    {
                        if (existing != null)
                        {
                            if (existing.color == _brushColor.ToString())
                            {
                                floor.cars.Remove(existing);
                            }
                            else
                            {
                                existing.color = _brushColor.ToString();
                            }
                        }
                        else
                        {
                            floor.cars.Add(new ElevatorCarSpawnData
                            {
                                localX = lx,
                                localY = ly,
                                color = _brushColor.ToString(),
                                isMystery = false
                            });
                        }
                        MarkEdited();
                    }

                    GUI.backgroundColor = prevBg;
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        private void DrawDarkZonesInspector()
        {
            _foldDarkZones = DrawSectionHeader($"Dark Zones ({_level.darkZones.Count})", _foldDarkZones, () =>
            {
                if (GUILayout.Button("+ Add", EditorStyles.toolbarButton, GUILayout.Width(48f)))
                {
                    AddNewDarkZone();
                }
            });

            if (!_foldDarkZones)
            {
                return;
            }

            if (_level.darkZones.Count == 0)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField("No dark zones. Click '+ Add' to create one.", EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();
                return;
            }

            for (int i = 0; i < _level.darkZones.Count; i++)
            {
                DarkZoneSpawnData zone = _level.darkZones[i];
                EnsureDarkZoneCellsPopulated(zone);

                List<GridPos> cells = zone.GetResolvedCells();
                bool connected = ZoneShapeHelper.AreCellsConnected(cells);
                Color accent = VisualPalette.GetDarkZoneAccentColor(i);
                bool itemOpen = !_darkZoneItemFoldouts.TryGetValue(i, out bool stored) || stored;

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                EditorGUILayout.BeginHorizontal();
                Rect swatch = GUILayoutUtility.GetRect(10f, 14f, GUILayout.Width(10f));
                swatch.y += 2f;
                EditorGUI.DrawRect(swatch, accent);

                itemOpen = EditorGUILayout.Foldout(itemOpen, $"Dark #{i + 1} ({cells.Count}c, SW {zone.switchX},{zone.switchY})", true, EditorStyles.foldoutHeader);
                _darkZoneItemFoldouts[i] = itemOpen;
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("X", GUILayout.Width(22f)))
                {
                    RemoveDarkZoneAt(i);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();

                if (!itemOpen)
                {
                    EditorGUILayout.EndVertical();
                    continue;
                }

                if (!connected)
                {
                    EditorGUILayout.HelpBox("Cells are disconnected! Paint cells so all tiles touch 4-directionally.", MessageType.Error);
                }

                bool isPainting = _activeTool == PaintTool.PaintDarkZoneCells && _activeZoneIndex == i;
                bool isMoving = _activeTool == PaintTool.MoveDarkZone && _activeZoneIndex == i;
                bool isPickingSw = _activeTool == PaintTool.PickDarkSwitch && _activeZoneIndex == i;

                EditorGUILayout.BeginHorizontal();
                Color prevBg = GUI.backgroundColor;
                GUI.backgroundColor = isPainting ? accent : Color.white;
                if (GUILayout.Button(isPainting ? "Painting..." : "Paint Shape", GUILayout.Height(22f)))
                {
                    ToggleZoneTool(PaintTool.PaintDarkZoneCells, i);
                }

                GUI.backgroundColor = isMoving ? new Color(0.35f, 0.85f, 0.72f) : Color.white;
                if (GUILayout.Button(isMoving ? "Dragging..." : "Drag Move", GUILayout.Height(22f)))
                {
                    ToggleZoneTool(PaintTool.MoveDarkZone, i);
                }

                GUI.backgroundColor = isPickingSw ? VisualPalette.SwitchColor : Color.white;
                if (GUILayout.Button(isPickingSw ? "Picking..." : "Pick SW", GUILayout.Height(22f)))
                {
                    ToggleZoneTool(PaintTool.PickDarkSwitch, i);
                }
                GUI.backgroundColor = prevBg;
                EditorGUILayout.EndHorizontal();

                // Quick 1-click nudge arrows
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Nudge:", EditorStyles.miniLabel, GUILayout.Width(44f));
                if (GUILayout.Button("<", GUILayout.Width(26f))) ShiftDarkZone(zone, -1, 0, false);
                if (GUILayout.Button(">", GUILayout.Width(26f))) ShiftDarkZone(zone, 1, 0, false);
                if (GUILayout.Button("^", GUILayout.Width(26f))) ShiftDarkZone(zone, 0, -1, false);
                if (GUILayout.Button("v", GUILayout.Width(26f))) ShiftDarkZone(zone, 0, 1, false);
                GUILayout.FlexibleSpace();
                GUILayout.Label($"SW ({zone.switchX},{zone.switchY})", EditorStyles.miniLabel);
                EditorGUILayout.EndHorizontal();

                bool lockDark = EditorGUILayout.Toggle("Lock Cars In Dark", zone.lockCarsWhileDark);
                if (lockDark != zone.lockCarsWhileDark)
                {
                    zone.lockCarsWhileDark = lockDark;
                    MarkEdited();
                }

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawValidationAndSolverPanel()
        {
            _foldValidation = DrawSectionHeader("Validation & Auto-Solver", _foldValidation);
            if (!_foldValidation)
            {
                return;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            _solverBudget = EditorGUILayout.IntField("Max States", Mathf.Clamp(_solverBudget, 500, 200000));

            GUI.backgroundColor = new Color(0.35f, 0.72f, 1f);
            if (GUILayout.Button("Run Validate & Solve", GUILayout.Height(25f)))
            {
                RunValidateAndSolve();
            }
            GUI.backgroundColor = Color.white;

            if (_lastSolveResult == null)
            {
                EditorGUILayout.HelpBox("Click 'Run Validate & Solve' to check rules and prove solvability.", MessageType.Info);
            }
            else
            {
                if (_solveResultStale)
                {
                    EditorGUILayout.HelpBox("Edited since last check. Re-run Validate & Solve.", MessageType.Warning);
                }

                MessageType summaryType = _lastSolveResult.IsSolvable
                    ? MessageType.Info
                    : (_lastSolveResult.HitSearchBudget ? MessageType.Warning : MessageType.Error);

                string prefix = _lastSolveResult.IsSolvable ? "[PASS] " : "[FAIL] ";
                EditorGUILayout.HelpBox(prefix + _lastSolveResult.Summary, summaryType);

                if (_lastSolveResult.Validation != null)
                {
                    for (int i = 0; i < _lastSolveResult.Validation.Errors.Count; i++)
                    {
                        EditorGUILayout.HelpBox(_lastSolveResult.Validation.Errors[i], MessageType.Error);
                    }

                    for (int i = 0; i < _lastSolveResult.Validation.Warnings.Count; i++)
                    {
                        EditorGUILayout.HelpBox(_lastSolveResult.Validation.Warnings[i], MessageType.Warning);
                    }
                }
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawStatusBar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            Color prev = GUI.color;
            if (_statusMessageType == MessageType.Error)
            {
                GUI.color = new Color(1f, 0.45f, 0.45f);
            }
            else if (_statusMessageType == MessageType.Warning)
            {
                GUI.color = new Color(1f, 0.85f, 0.35f);
            }
            else
            {
                GUI.color = new Color(0.65f, 0.92f, 0.72f);
            }

            GUILayout.Label(_statusMessage, EditorStyles.miniBoldLabel);
            GUI.color = prev;
            EditorGUILayout.EndHorizontal();
        }

        private void ToggleZoneTool(PaintTool tool, int zoneIndex)
        {
            if (_activeTool == tool && _activeZoneIndex == zoneIndex)
            {
                _activeTool = PaintTool.Select;
                _activeZoneIndex = -1;
            }
            else
            {
                _activeTool = tool;
                _activeZoneIndex = zoneIndex;
                if (tool == PaintTool.PaintElevatorCells || tool == PaintTool.MoveElevator)
                {
                    _showElevatorsLayer = true;
                }
                else
                {
                    _showDarkZonesLayer = true;
                }
            }
        }

        private void AddNewElevator()
        {
            int startX = _hasSelectedCell ? Mathf.Clamp(_selectedCell.X, 0, Mathf.Max(0, _level.width - 2)) : 0;
            int startY = _hasSelectedCell ? Mathf.Clamp(_selectedCell.Y, 0, Mathf.Max(0, _level.height - 2)) : 0;

            var cells = new List<CellCoordData>
            {
                new CellCoordData { x = startX, y = startY }
            };
            if (startX + 1 < _level.width)
            {
                cells.Add(new CellCoordData { x = startX + 1, y = startY });
            }

            var newElv = new ElevatorSpawnData
            {
                cells = cells,
                floors = new List<ElevatorFloorData>
                {
                    new ElevatorFloorData
                    {
                        cars = new List<ElevatorCarSpawnData>
                        {
                            new ElevatorCarSpawnData { localX = 0, localY = 0, color = _brushColor.ToString() }
                        }
                    }
                }
            };
            SyncElevatorBoundsAndFloorCars(newElv);
            _level.elevators.Add(newElv);

            int newIndex = _level.elevators.Count - 1;
            _foldElevators = true;
            _elevatorItemFoldouts[newIndex] = true;
            _activeTool = PaintTool.PaintElevatorCells;
            _activeZoneIndex = newIndex;
            _showElevatorsLayer = true;
            MarkEdited();
        }

        private void RemoveElevatorAt(int index)
        {
            _level.elevators.RemoveAt(index);
            if ((_activeTool == PaintTool.PaintElevatorCells || _activeTool == PaintTool.MoveElevator) && _activeZoneIndex == index)
            {
                _activeTool = PaintTool.Select;
                _activeZoneIndex = -1;
            }
            else if (_activeZoneIndex > index)
            {
                _activeZoneIndex--;
            }
            MarkEdited();
        }

        private void AddNewDarkZone()
        {
            int startX = _hasSelectedCell ? Mathf.Clamp(_selectedCell.X, 0, Mathf.Max(0, _level.width - 2)) : 0;
            int startY = _hasSelectedCell ? Mathf.Clamp(_selectedCell.Y, 0, Mathf.Max(0, _level.height - 2)) : 0;

            var cells = new List<CellCoordData>
            {
                new CellCoordData { x = startX, y = startY }
            };
            if (startX + 1 < _level.width)
            {
                cells.Add(new CellCoordData { x = startX + 1, y = startY });
            }

            int swX = startX > 0 ? 0 : Mathf.Min(_level.width - 1, startX + 2);
            int swY = Mathf.Clamp(_level.height - 1, 0, _level.height - 1);

            var newZone = new DarkZoneSpawnData
            {
                cells = cells,
                switchX = swX,
                switchY = swY,
                lockCarsWhileDark = true
            };
            SyncDarkZoneBounds(newZone);
            _level.darkZones.Add(newZone);

            int newIndex = _level.darkZones.Count - 1;
            _foldDarkZones = true;
            _darkZoneItemFoldouts[newIndex] = true;
            _activeTool = PaintTool.PaintDarkZoneCells;
            _activeZoneIndex = newIndex;
            _showDarkZonesLayer = true;
            MarkEdited();
        }

        private void RemoveDarkZoneAt(int index)
        {
            _level.darkZones.RemoveAt(index);
            if ((_activeTool == PaintTool.PaintDarkZoneCells || _activeTool == PaintTool.MoveDarkZone || _activeTool == PaintTool.PickDarkSwitch) && _activeZoneIndex == index)
            {
                _activeTool = PaintTool.Select;
                _activeZoneIndex = -1;
            }
            else if (_activeZoneIndex > index)
            {
                _activeZoneIndex--;
            }
            MarkEdited();
        }

        private void ShiftElevator(ElevatorSpawnData elv, int dx, int dy)
        {
            if (dx == 0 && dy == 0)
            {
                return;
            }

            EnsureElevatorCellsPopulated(elv);
            for (int i = 0; i < elv.cells.Count; i++)
            {
                int nx = elv.cells[i].x + dx;
                int ny = elv.cells[i].y + dy;
                if (nx < 0 || nx >= _level.width || ny < 0 || ny >= _level.height)
                {
                    return;
                }
            }

            for (int i = 0; i < elv.cells.Count; i++)
            {
                elv.cells[i].x += dx;
                elv.cells[i].y += dy;
            }

            // Shifting all cells uniformly keeps localX/localY identical; just shift x/y bounds
            elv.x += dx;
            elv.y += dy;
            MarkEdited();
        }

        private void ShiftDarkZone(DarkZoneSpawnData zone, int dx, int dy, bool moveSwitchToo)
        {
            if (dx == 0 && dy == 0)
            {
                return;
            }

            EnsureDarkZoneCellsPopulated(zone);
            for (int i = 0; i < zone.cells.Count; i++)
            {
                int nx = zone.cells[i].x + dx;
                int ny = zone.cells[i].y + dy;
                if (nx < 0 || nx >= _level.width || ny < 0 || ny >= _level.height)
                {
                    return;
                }
            }

            for (int i = 0; i < zone.cells.Count; i++)
            {
                zone.cells[i].x += dx;
                zone.cells[i].y += dy;
            }

            zone.x += dx;
            zone.y += dy;
            if (moveSwitchToo)
            {
                zone.switchX = Mathf.Clamp(zone.switchX + dx, 0, _level.width - 1);
                zone.switchY = Mathf.Clamp(zone.switchY + dy, 0, _level.height - 1);
            }
            MarkEdited();
        }

        private static void EnsureElevatorCellsPopulated(ElevatorSpawnData elv)
        {
            if (elv.cells == null)
            {
                elv.cells = new List<CellCoordData>();
            }

            if (elv.cells.Count == 0 && elv.width > 0 && elv.height > 0)
            {
                for (int dy = 0; dy < elv.height; dy++)
                {
                    for (int dx = 0; dx < elv.width; dx++)
                    {
                        elv.cells.Add(new CellCoordData { x = elv.x + dx, y = elv.y + dy });
                    }
                }
            }
        }

        private static void EnsureDarkZoneCellsPopulated(DarkZoneSpawnData zone)
        {
            if (zone.cells == null)
            {
                zone.cells = new List<CellCoordData>();
            }

            if (zone.cells.Count == 0 && zone.width > 0 && zone.height > 0)
            {
                for (int dy = 0; dy < zone.height; dy++)
                {
                    for (int dx = 0; dx < zone.width; dx++)
                    {
                        zone.cells.Add(new CellCoordData { x = zone.x + dx, y = zone.y + dy });
                    }
                }
            }
        }

        private static void SyncElevatorBoundsAndFloorCars(ElevatorSpawnData elv)
        {
            int oldOriginX = elv.x;
            int oldOriginY = elv.y;

            List<GridPos> resolved = elv.GetResolvedCells();
            if (resolved.Count == 0)
            {
                elv.width = 0;
                elv.height = 0;
                return;
            }

            ZoneShapeHelper.ComputeBounds(resolved, out GridPos newOrigin, out int newWidth, out int newHeight);
            var cellSet = new HashSet<GridPos>(resolved);

            if (elv.floors != null)
            {
                for (int f = 0; f < elv.floors.Count; f++)
                {
                    List<ElevatorCarSpawnData> cars = elv.floors[f]?.cars;
                    if (cars == null) continue;
                    for (int c = cars.Count - 1; c >= 0; c--)
                    {
                        GridPos worldPos = new GridPos(oldOriginX + cars[c].localX, oldOriginY + cars[c].localY);
                        if (!cellSet.Contains(worldPos))
                        {
                            cars.RemoveAt(c);
                        }
                        else
                        {
                            cars[c].localX = worldPos.X - newOrigin.X;
                            cars[c].localY = worldPos.Y - newOrigin.Y;
                        }
                    }
                }
            }

            elv.x = newOrigin.X;
            elv.y = newOrigin.Y;
            elv.width = newWidth;
            elv.height = newHeight;
        }

        private static void SyncDarkZoneBounds(DarkZoneSpawnData zone)
        {
            List<GridPos> resolved = zone.GetResolvedCells();
            if (resolved.Count == 0)
            {
                zone.width = 0;
                zone.height = 0;
                return;
            }

            ZoneShapeHelper.ComputeBounds(resolved, out GridPos origin, out int width, out int height);
            zone.x = origin.X;
            zone.y = origin.Y;
            zone.width = width;
            zone.height = height;
        }

        private static bool ContainsCellCoord(List<CellCoordData> list, int x, int y)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].x == x && list[i].y == y)
                {
                    return true;
                }
            }
            return false;
        }

        private static GridPos GetTopLeftMostCell(List<GridPos> cells)
        {
            GridPos best = cells[0];
            for (int i = 1; i < cells.Count; i++)
            {
                if (cells[i].Y < best.Y || (cells[i].Y == best.Y && cells[i].X < best.X))
                {
                    best = cells[i];
                }
            }
            return best;
        }

        private static GridPos GetTopRightMostCell(List<GridPos> cells)
        {
            GridPos best = cells[0];
            for (int i = 1; i < cells.Count; i++)
            {
                if (cells[i].Y < best.Y || (cells[i].Y == best.Y && cells[i].X > best.X))
                {
                    best = cells[i];
                }
            }
            return best;
        }

        private void CreateNewLevel()
        {
            int nextId = ComputeNextLevelId();
            _level = new LevelData
            {
                levelId = nextId,
                levelName = $"Level {nextId}",
                width = 5,
                height = 5,
                trayCapacity = 7
            };
            _currentFilePath = string.Empty;
            _isDirty = false;
            _hasSelectedCell = false;
            _activeZoneIndex = -1;
            _activeTool = PaintTool.Select;
            _lastSolveResult = null;
            _solveResultStale = false;
            ResetUndoHistory();
            RefreshMovablePreview();
            SetStatus($"Created new Level {nextId} (5x5).", MessageType.Info);
        }

        private int ComputeNextLevelId()
        {
            int maxId = 0;
            IReadOnlyList<LevelData> existing = LevelRepository.LoadAllLevels();
            for (int i = 0; i < existing.Count; i++)
            {
                if (existing[i].levelId > maxId)
                {
                    maxId = existing[i].levelId;
                }
            }
            return maxId + 1;
        }

        private void ShowLoadExistingLevelsMenu()
        {
            var menu = new GenericMenu();
            if (Directory.Exists(LevelsFolderAssetPath))
            {
                string[] files = Directory.GetFiles(LevelsFolderAssetPath, "*.json");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < files.Length; i++)
                {
                    string filePath = files[i];
                    string fileName = Path.GetFileName(filePath);
                    menu.AddItem(new GUIContent(fileName), false, () => LoadJsonFile(filePath));
                }

                if (files.Length == 0)
                {
                    menu.AddDisabledItem(new GUIContent("No JSON files in Assets/Resources/Levels"));
                }
            }
            else
            {
                menu.AddDisabledItem(new GUIContent("Folder Assets/Resources/Levels not found"));
            }

            menu.ShowAsContext();
        }

        private void OpenJsonFromDisk()
        {
            string defaultDir = Directory.Exists(LevelsFolderAssetPath) ? Path.GetFullPath(LevelsFolderAssetPath) : Application.dataPath;
            string path = EditorUtility.OpenFilePanel("Open Car Match Level JSON", defaultDir, "json");
            if (!string.IsNullOrEmpty(path))
            {
                LoadJsonFile(path);
            }
        }

        private void LoadJsonFile(string path)
        {
            try
            {
                string json = File.ReadAllText(path);
                LevelData parsed = LevelRepository.ParseLevelJson(json);
                if (parsed == null)
                {
                    SetStatus($"Failed to parse JSON: {path}", MessageType.Error);
                    return;
                }

                _level = parsed;
                EnsureLevelInitialized();
                _currentFilePath = path;
                _isDirty = false;
                _hasSelectedCell = false;
                _activeZoneIndex = -1;
                _activeTool = PaintTool.Select;
                _lastSolveResult = null;
                _solveResultStale = false;
                ResetUndoHistory();
                RefreshMovablePreview();
                SetStatus($"Loaded {Path.GetFileName(path)} (Level {_level.levelId}: {_level.levelName}).", MessageType.Info);
                Repaint();
            }
            catch (Exception ex)
            {
                SetStatus($"Error loading file: {ex.Message}", MessageType.Error);
            }
        }

        private void RunValidateAndSolve()
        {
            SortLevelCollections();
            _lastSolveResult = LevelSolver.Solve(_level, _solverBudget);
            _solveResultStale = false;
            _foldValidation = true;
            RefreshMovablePreview();

            if (_lastSolveResult.IsSolvable)
            {
                SetStatus(_lastSolveResult.Summary, MessageType.Info);
            }
            else
            {
                SetStatus(_lastSolveResult.Summary, _lastSolveResult.HitSearchBudget ? MessageType.Warning : MessageType.Error);
            }
        }

        private void SaveToLevelsFolder()
        {
            string fileName = $"level_{Mathf.Max(1, _level.levelId):D2}.json";
            string targetPath = Path.Combine(LevelsFolderAssetPath, fileName);

            if (File.Exists(targetPath) && !string.Equals(
                Path.GetFullPath(targetPath),
                string.IsNullOrEmpty(_currentFilePath) ? string.Empty : Path.GetFullPath(_currentFilePath),
                StringComparison.OrdinalIgnoreCase))
            {
                if (!EditorUtility.DisplayDialog(
                    "Overwrite Level File?",
                    $"{fileName} already exists in {LevelsFolderAssetPath}. Overwrite it?",
                    "Overwrite",
                    "Cancel"))
                {
                    return;
                }
            }

            SaveToPath(targetPath);
        }

        private void SaveJsonAs()
        {
            string defaultDir = Directory.Exists(LevelsFolderAssetPath) ? Path.GetFullPath(LevelsFolderAssetPath) : Application.dataPath;
            string defaultName = $"level_{Mathf.Max(1, _level.levelId):D2}.json";
            string path = EditorUtility.SaveFilePanel("Save Level JSON", defaultDir, defaultName, "json");
            if (!string.IsNullOrEmpty(path))
            {
                SaveToPath(path);
            }
        }

        private void SaveToPath(string path)
        {
            if (_lastSolveResult == null || _solveResultStale)
            {
                RunValidateAndSolve();
            }

            if (!_lastSolveResult.IsSolvable)
            {
                string warningBody = !_lastSolveResult.IsValid
                    ? "Level has validation errors:\n- " + string.Join("\n- ", _lastSolveResult.Validation.Errors)
                    : _lastSolveResult.Summary;

                bool saveAnyway = EditorUtility.DisplayDialog(
                    "Level Not Verified As Solvable",
                    warningBody + "\n\nDo you still want to export this JSON file?",
                    "Save Anyway",
                    "Cancel (Fix First)");

                if (!saveAnyway)
                {
                    return;
                }
            }

            try
            {
                SortLevelCollections();
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string json = JsonUtility.ToJson(_level, true);
                File.WriteAllText(path, json + "\n");
                _currentFilePath = path;
                _isDirty = false;

                AssetDatabase.Refresh();
                PingSavedAsset(path);
                SetStatus($"Saved {Path.GetFileName(path)} ({_lastSolveResult.Summary})", MessageType.Info);
            }
            catch (Exception ex)
            {
                SetStatus($"Failed to save JSON: {ex.Message}", MessageType.Error);
            }
        }

        private void PingSavedAsset(string fullOrRelativePath)
        {
            string fullPath = Path.GetFullPath(fullOrRelativePath).Replace('\\', '/');
            string projectAssetsPath = Path.GetFullPath(Application.dataPath).Replace('\\', '/');
            if (fullPath.StartsWith(projectAssetsPath, StringComparison.OrdinalIgnoreCase))
            {
                string assetPath = "Assets" + fullPath.Substring(projectAssetsPath.Length);
                UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath);
                if (asset != null)
                {
                    EditorGUIUtility.PingObject(asset);
                }
            }
        }

        private void ResizeBoard(int newWidth, int newHeight)
        {
            _level.width = newWidth;
            _level.height = newHeight;

            _level.cars.RemoveAll(c => c.x < 0 || c.x >= newWidth || c.y < 0 || c.y >= newHeight);
            _level.walls.RemoveAll(w => w.x < 0 || w.x >= newWidth || w.y < 0 || w.y >= newHeight);
            _level.crates.RemoveAll(c => c.x < 0 || c.x >= newWidth || c.y < 0 || c.y >= newHeight);
            _level.tunnels.RemoveAll(t => t.x < 0 || t.x >= newWidth || t.y < 0 || t.y >= newHeight);
            _level.colorGates.RemoveAll(g => g.x < 0 || g.x >= newWidth || g.y < 0 || g.y >= newHeight);

            for (int i = _level.elevators.Count - 1; i >= 0; i--)
            {
                ElevatorSpawnData elv = _level.elevators[i];
                EnsureElevatorCellsPopulated(elv);
                elv.cells.RemoveAll(c => c.x < 0 || c.x >= newWidth || c.y < 0 || c.y >= newHeight);
                if (elv.cells.Count == 0)
                {
                    _level.elevators.RemoveAt(i);
                    continue;
                }
                SyncElevatorBoundsAndFloorCars(elv);
            }

            for (int i = _level.darkZones.Count - 1; i >= 0; i--)
            {
                DarkZoneSpawnData zone = _level.darkZones[i];
                EnsureDarkZoneCellsPopulated(zone);
                zone.cells.RemoveAll(c => c.x < 0 || c.x >= newWidth || c.y < 0 || c.y >= newHeight);
                if (zone.cells.Count == 0)
                {
                    _level.darkZones.RemoveAt(i);
                    continue;
                }
                SyncDarkZoneBounds(zone);
                zone.switchX = Mathf.Clamp(zone.switchX, 0, newWidth - 1);
                zone.switchY = Mathf.Clamp(zone.switchY, 0, newHeight - 1);
            }

            MarkEdited();
        }

        private void ClearAllEntities()
        {
            _level.cars.Clear();
            _level.walls.Clear();
            _level.crates.Clear();
            _level.tunnels.Clear();
            _level.elevators.Clear();
            _level.darkZones.Clear();
            _level.colorGates.Clear();
            _activeZoneIndex = -1;
            if (IsZoneToolActive())
            {
                _activeTool = PaintTool.Select;
            }
            MarkEdited();
        }

        private void EraseCellEntity(int x, int y)
        {
            int removed = 0;
            removed += _level.cars.RemoveAll(c => c.x == x && c.y == y);
            removed += _level.walls.RemoveAll(w => w.x == x && w.y == y);
            removed += _level.crates.RemoveAll(c => c.x == x && c.y == y);
            removed += _level.tunnels.RemoveAll(t => t.x == x && t.y == y);
            removed += _level.colorGates.RemoveAll(g => g.x == x && g.y == y);
            if (removed > 0)
            {
                MarkEdited();
            }
        }

        private void MarkEdited()
        {
            _isDirty = true;
            _solveResultStale = true;
            RefreshMovablePreview();

            if (_isDraggingPaint)
            {
                _pendingDragUndoCommit = true;
            }
            else
            {
                CommitUndoSnapshotIfChanged();
            }
        }

        private string CaptureSnapshot()
        {
            return _level != null ? JsonUtility.ToJson(_level, false) : string.Empty;
        }

        private void ResetUndoHistory()
        {
            _undoStack.Clear();
            _redoStack.Clear();
            _pendingDragUndoCommit = false;
            _lastCommittedSnapshot = CaptureSnapshot();
        }

        private void CommitUndoSnapshotIfChanged()
        {
            string current = CaptureSnapshot();
            if (string.IsNullOrEmpty(_lastCommittedSnapshot))
            {
                _lastCommittedSnapshot = current;
                return;
            }

            if (string.Equals(current, _lastCommittedSnapshot, StringComparison.Ordinal))
            {
                return;
            }

            _undoStack.Add(_lastCommittedSnapshot);
            if (_undoStack.Count > MaxUndoHistory)
            {
                _undoStack.RemoveAt(0);
            }

            _redoStack.Clear();
            _lastCommittedSnapshot = current;
        }

        private void PerformUndo()
        {
            if (_pendingDragUndoCommit)
            {
                _pendingDragUndoCommit = false;
                _isDraggingPaint = false;
                CommitUndoSnapshotIfChanged();
            }

            if (_undoStack.Count == 0)
            {
                SetStatus("Nothing to undo.", MessageType.Info);
                return;
            }

            string current = CaptureSnapshot();
            string previous = _undoStack[_undoStack.Count - 1];
            _undoStack.RemoveAt(_undoStack.Count - 1);
            _redoStack.Add(current);

            RestoreSnapshot(previous);
            SetStatus($"Undo ({_undoStack.Count} left).", MessageType.Info);
        }

        private void PerformRedo()
        {
            if (_redoStack.Count == 0)
            {
                SetStatus("Nothing to redo.", MessageType.Info);
                return;
            }

            string current = CaptureSnapshot();
            string next = _redoStack[_redoStack.Count - 1];
            _redoStack.RemoveAt(_redoStack.Count - 1);
            _undoStack.Add(current);

            RestoreSnapshot(next);
            SetStatus($"Redo ({_redoStack.Count} left).", MessageType.Info);
        }

        private void RestoreSnapshot(string json)
        {
            LevelData restored = LevelRepository.ParseLevelJson(json);
            if (restored == null)
            {
                return;
            }

            _level = restored;
            EnsureLevelInitialized();
            _lastCommittedSnapshot = CaptureSnapshot();
            _isDirty = true;
            _solveResultStale = true;

            if ((_activeTool == PaintTool.PaintElevatorCells || _activeTool == PaintTool.MoveElevator)
                && (_activeZoneIndex < 0 || _activeZoneIndex >= _level.elevators.Count))
            {
                _activeTool = PaintTool.Select;
                _activeZoneIndex = -1;
            }
            else if ((_activeTool == PaintTool.PaintDarkZoneCells || _activeTool == PaintTool.MoveDarkZone || _activeTool == PaintTool.PickDarkSwitch)
                && (_activeZoneIndex < 0 || _activeZoneIndex >= _level.darkZones.Count))
            {
                _activeTool = PaintTool.Select;
                _activeZoneIndex = -1;
            }

            RefreshMovablePreview();
            Repaint();
        }

        private void RefreshMovablePreview()
        {
            _movablePreviewCells.Clear();
            if (!_showMovablePreview || _level == null || _level.width < 2 || _level.height < 2)
            {
                return;
            }

            try
            {
                var board = new BoardState(_level);
                foreach (CarModel car in board.BoardCars)
                {
                    if (car.IsMovable)
                    {
                        _movablePreviewCells.Add(car.Position);
                    }
                }
            }
            catch
            {
                // Ignore transient invalid editing states during live preview
            }
        }

        private void ComputeColorCounts(out int totalCars)
        {
            _colorCounts.Clear();
            totalCars = 0;

            for (int i = 0; i < _level.cars.Count; i++)
            {
                if (CarColorParser.TryParse(_level.cars[i].color, out CarColor c))
                {
                    IncrementColorCount(c);
                    totalCars++;
                }
            }

            for (int i = 0; i < _level.crates.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(_level.crates[i].hiddenColor)
                    && CarColorParser.TryParse(_level.crates[i].hiddenColor, out CarColor c))
                {
                    IncrementColorCount(c);
                    totalCars++;
                }
            }

            for (int i = 0; i < _level.tunnels.Count; i++)
            {
                List<string> queue = _level.tunnels[i].queue;
                if (queue == null) continue;
                for (int q = 0; q < queue.Count; q++)
                {
                    if (CarColorParser.TryParse(queue[q], out CarColor c))
                    {
                        IncrementColorCount(c);
                        totalCars++;
                    }
                }
            }

            for (int i = 0; i < _level.elevators.Count; i++)
            {
                List<ElevatorFloorData> floors = _level.elevators[i].floors;
                if (floors == null) continue;
                for (int f = 0; f < floors.Count; f++)
                {
                    List<ElevatorCarSpawnData> cars = floors[f]?.cars;
                    if (cars == null) continue;
                    for (int cIdx = 0; cIdx < cars.Count; cIdx++)
                    {
                        if (CarColorParser.TryParse(cars[cIdx].color, out CarColor c))
                        {
                            IncrementColorCount(c);
                            totalCars++;
                        }
                    }
                }
            }
        }

        private void IncrementColorCount(CarColor color)
        {
            _colorCounts.TryGetValue(color, out int current);
            _colorCounts[color] = current + 1;
        }

        private void SortLevelCollections()
        {
            _level.cars.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            _level.walls.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            _level.crates.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            _level.tunnels.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            _level.colorGates.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));

            for (int i = 0; i < _level.elevators.Count; i++)
            {
                ElevatorSpawnData elv = _level.elevators[i];
                EnsureElevatorCellsPopulated(elv);
                elv.cells.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
                SyncElevatorBoundsAndFloorCars(elv);
                if (elv.floors == null) continue;
                for (int f = 0; f < elv.floors.Count; f++)
                {
                    elv.floors[f]?.cars?.Sort((a, b) => a.localY != b.localY ? a.localY.CompareTo(b.localY) : a.localX.CompareTo(b.localX));
                }
            }

            for (int i = 0; i < _level.darkZones.Count; i++)
            {
                DarkZoneSpawnData zone = _level.darkZones[i];
                EnsureDarkZoneCellsPopulated(zone);
                zone.cells.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
                SyncDarkZoneBounds(zone);
            }
        }

        private void FillElevatorFloor(ElevatorSpawnData elv, ElevatorFloorData floor, CarColor color)
        {
            floor.cars.Clear();
            List<GridPos> cells = elv.GetResolvedCells();
            for (int i = 0; i < cells.Count; i++)
            {
                floor.cars.Add(new ElevatorCarSpawnData
                {
                    localX = cells[i].X - elv.x,
                    localY = cells[i].Y - elv.y,
                    color = color.ToString(),
                    isMystery = false
                });
            }
            MarkEdited();
        }

        private void SetStatus(string message, MessageType type)
        {
            _statusMessage = message;
            _statusMessageType = type;
        }

        private CarSpawnData FindCarAt(int x, int y)
        {
            for (int i = 0; i < _level.cars.Count; i++)
            {
                if (_level.cars[i].x == x && _level.cars[i].y == y) return _level.cars[i];
            }
            return null;
        }

        private bool HasWallAt(int x, int y)
        {
            for (int i = 0; i < _level.walls.Count; i++)
            {
                if (_level.walls[i].x == x && _level.walls[i].y == y) return true;
            }
            return false;
        }

        private CrateSpawnData FindCrateAt(int x, int y)
        {
            for (int i = 0; i < _level.crates.Count; i++)
            {
                if (_level.crates[i].x == x && _level.crates[i].y == y) return _level.crates[i];
            }
            return null;
        }

        private TunnelSpawnData FindTunnelAt(int x, int y)
        {
            for (int i = 0; i < _level.tunnels.Count; i++)
            {
                if (_level.tunnels[i].x == x && _level.tunnels[i].y == y) return _level.tunnels[i];
            }
            return null;
        }

        private ColorGateSpawnData FindColorGateAt(int x, int y)
        {
            for (int i = 0; i < _level.colorGates.Count; i++)
            {
                if (_level.colorGates[i].x == x && _level.colorGates[i].y == y) return _level.colorGates[i];
            }
            return null;
        }

        private static ElevatorCarSpawnData FindElevatorFloorCar(ElevatorFloorData floor, int localX, int localY)
        {
            if (floor?.cars == null) return null;
            for (int i = 0; i < floor.cars.Count; i++)
            {
                if (floor.cars[i].localX == localX && floor.cars[i].localY == localY) return floor.cars[i];
            }
            return null;
        }

        private static string GetDirectionGlyph(string directionName)
        {
            if (!DirectionParser.TryParse(directionName, out Direction dir)) return "?";
            switch (dir)
            {
                case Direction.Up: return "^";
                case Direction.Down: return "v";
                case Direction.Left: return "<";
                case Direction.Right: return ">";
                default: return "?";
            }
        }

        private static void DrawOutline(Rect rect, Color color, float thickness)
        {
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }
    }
}
