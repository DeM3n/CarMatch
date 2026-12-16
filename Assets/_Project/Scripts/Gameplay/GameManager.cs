using System.Collections.Generic;
using CarMatch.Core;
using CarMatch.Data;
using CarMatch.UI;
using UnityEngine;

namespace CarMatch.Gameplay
{
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private BoardView _boardView;
        [SerializeField] private TrayView _trayView;
        [SerializeField] private GameHUD _hud;
        [SerializeField] private RectTransform _animationLayer;

        private IReadOnlyList<LevelData> _levels;
        private int _currentLevelIndex;
        private GameSession _session;
        private int _sessionGeneration;

        public void ConfigureReferences(BoardView boardView, TrayView trayView, GameHUD hud, RectTransform animationLayer)
        {
            _boardView = boardView;
            _trayView = trayView;
            _hud = hud;
            _animationLayer = animationLayer;
        }

        private void Start()
        {
            _levels = LevelRepository.LoadAllLevels();
            if (_levels.Count == 0)
            {
                Debug.LogError("[GameManager] No levels found in Assets/Resources/Levels/.");
                return;
            }

            if (_hud != null)
            {
                _hud.OnRestartClicked += RestartCurrentLevel;
                _hud.OnNextLevelClicked += LoadNextLevel;
                _hud.OnLevelSelected += LoadLevelByIndex;
            }

            LoadLevelByIndex(0);
        }

        private void OnDestroy()
        {
            if (_hud != null)
            {
                _hud.OnRestartClicked -= RestartCurrentLevel;
                _hud.OnNextLevelClicked -= LoadNextLevel;
                _hud.OnLevelSelected -= LoadLevelByIndex;
            }
        }

        public void LoadLevelByIndex(int index)
        {
            if (_levels == null || _levels.Count == 0)
            {
                return;
            }

            _currentLevelIndex = Mathf.Clamp(index, 0, _levels.Count - 1);
            LevelData level = _levels[_currentLevelIndex];

            LevelValidationResult validation = LevelValidator.Validate(level);
            if (!validation.IsValid)
            {
                Debug.LogError($"[GameManager] Level {level.levelId} invalid: {string.Join("; ", validation.Errors)}");
            }

            // Clear any in-flight cars from a previous run/restart
            _sessionGeneration++;
            ClearAnimationLayer();

            _session = new GameSession(level);

            _boardView.BuildBoard(_session.Board, HandleCarClicked);
            _trayView.BuildTray(_session.Tray.Capacity);

            if (_hud != null)
            {
                _hud.HidePopups();
                _hud.PopulateLevelList(_levels, _currentLevelIndex);
                _hud.UpdateHeader(level, _session.TotalRemainingCars);
            }
        }

        public void RestartCurrentLevel()
        {
            LoadLevelByIndex(_currentLevelIndex);
        }

        public void LoadNextLevel()
        {
            if (_levels == null || _levels.Count == 0)
            {
                return;
            }

            int next = (_currentLevelIndex + 1) % _levels.Count;
            LoadLevelByIndex(next);
        }

        private void HandleCarClicked(int carId)
        {
            if (_session == null || _session.Status != GameStatus.Playing)
            {
                return;
            }

            MoveResult move = _session.TrySelectCar(carId);
            if (!move.Success)
            {
                if (_boardView.TryGetCarView(carId, out CarView blockedView))
                {
                    blockedView.PlayBlockedShake();
                }

                _boardView.PulseLightSwitchesForDarkCar(_session.Board, carId);
                return;
            }

            CarView carView = _boardView.DetachCarView(carId);
            List<Vector3> worldWaypoints = _boardView.BuildWorldExitWaypoints(move.ExitPath);

            // Apply board-side state changes immediately (crates, tunnels, elevators, dark zones, movability)
            _boardView.ApplyMoveVisuals(_session.Board, move);

            // Shift already-arrived tray cars to make room for the reserved slot
            _trayView.RegisterInFlight(carId);
            _trayView.SyncTrayLayout(_session.Tray);

            int capturedGen = _sessionGeneration;
            if (carView != null)
            {
                carView.DriveToTray(
                    _animationLayer,
                    worldWaypoints,
                    () => GetLiveTraySlotPosition(carId),
                    _trayView.CarSlotSize,
                    () => HandleCarArrived(capturedGen, carView));
            }
            else
            {
                HandleCarArrivedWithoutView(capturedGen, carId);
            }
        }

        private Vector3 GetLiveTraySlotPosition(int carId)
        {
            if (_session == null)
            {
                return _trayView.GetSlotWorldPosition(0);
            }

            int idx = _session.Tray.IndexOfCar(carId);
            if (idx < 0)
            {
                idx = Mathf.Max(0, _session.Tray.Count - 1);
            }
            return _trayView.GetSlotWorldPosition(idx);
        }

        private void HandleCarArrived(int generation, CarView carView)
        {
            if (generation != _sessionGeneration || _session == null || carView == null)
            {
                if (carView != null)
                {
                    Destroy(carView.gameObject);
                }
                return;
            }

            _trayView.RegisterArrived(carView);
            ArrivalResult arrival = _session.NotifyCarArrivedInTray(carView.CarId);

            if (arrival.Matches.Count > 0)
            {
                _trayView.PopMatchedCars(arrival.Matches);
            }

            _trayView.SyncTrayLayout(_session.Tray);
            _hud?.UpdateRemainingCars(_session.TotalRemainingCars);

            CheckEndGame(arrival.Status);
        }

        private void HandleCarArrivedWithoutView(int generation, int carId)
        {
            if (generation != _sessionGeneration || _session == null)
            {
                return;
            }

            ArrivalResult arrival = _session.NotifyCarArrivedInTray(carId);
            _trayView.SyncTrayLayout(_session.Tray);
            _hud?.UpdateRemainingCars(_session.TotalRemainingCars);
            CheckEndGame(arrival.Status);
        }

        private void CheckEndGame(GameStatus status)
        {
            if (_hud == null || status == GameStatus.Playing)
            {
                return;
            }

            if (status == GameStatus.Won)
            {
                bool hasNext = _currentLevelIndex + 1 < _levels.Count;
                _hud.ShowWin(_levels[_currentLevelIndex], hasNext);
            }
            else
            {
                _hud.ShowLose(status);
            }
        }

        private void ClearAnimationLayer()
        {
            if (_animationLayer == null)
            {
                return;
            }

            for (int i = _animationLayer.childCount - 1; i >= 0; i--)
            {
                Destroy(_animationLayer.GetChild(i).gameObject);
            }
        }
    }
}
