using System;
using System.Collections.Generic;
using CarMatch.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CarMatch.UI
{
    public class GameHUD : MonoBehaviour
    {
        [Header("Top Bar")]
        [SerializeField] private Text _levelTitleText;
        [SerializeField] private Text _remainingCarsText;
        [SerializeField] private Button _levelsButton;
        [SerializeField] private Button _restartButton;

        [Header("Result Popup")]
        [SerializeField] private GameObject _resultOverlay;
        [SerializeField] private Text _resultTitleText;
        [SerializeField] private Text _resultSubtitleText;
        [SerializeField] private Button _primaryResultButton;
        [SerializeField] private Text _primaryResultButtonText;
        [SerializeField] private Button _secondaryResultButton;
        [SerializeField] private Text _secondaryResultButtonText;

        [Header("Level Select Overlay")]
        [SerializeField] private GameObject _levelSelectOverlay;
        [SerializeField] private RectTransform _levelListContainer;
        [SerializeField] private Button _closeLevelSelectButton;

        public event Action OnRestartClicked;
        public event Action OnNextLevelClicked;
        public event Action<int> OnLevelSelected;

        private bool _isWinPopup;
        private bool _hasNextLevel;
        private Font _font;

        public void ConfigureReferences(
            Text levelTitleText,
            Text remainingCarsText,
            Button levelsButton,
            Button restartButton,
            GameObject resultOverlay,
            Text resultTitleText,
            Text resultSubtitleText,
            Button primaryResultButton,
            Text primaryResultButtonText,
            Button secondaryResultButton,
            Text secondaryResultButtonText,
            GameObject levelSelectOverlay,
            RectTransform levelListContainer,
            Button closeLevelSelectButton)
        {
            _levelTitleText = levelTitleText;
            _remainingCarsText = remainingCarsText;
            _levelsButton = levelsButton;
            _restartButton = restartButton;
            _resultOverlay = resultOverlay;
            _resultTitleText = resultTitleText;
            _resultSubtitleText = resultSubtitleText;
            _primaryResultButton = primaryResultButton;
            _primaryResultButtonText = primaryResultButtonText;
            _secondaryResultButton = secondaryResultButton;
            _secondaryResultButtonText = secondaryResultButtonText;
            _levelSelectOverlay = levelSelectOverlay;
            _levelListContainer = levelListContainer;
            _closeLevelSelectButton = closeLevelSelectButton;
        }

        private void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null)
            {
                _font = Font.CreateDynamicFontFromOSFont("Arial", 24);
            }

            if (_levelsButton != null)
            {
                _levelsButton.onClick.AddListener(OpenLevelSelect);
            }

            if (_restartButton != null)
            {
                _restartButton.onClick.AddListener(() => OnRestartClicked?.Invoke());
            }

            if (_closeLevelSelectButton != null)
            {
                _closeLevelSelectButton.onClick.AddListener(CloseLevelSelect);
            }

            if (_primaryResultButton != null)
            {
                _primaryResultButton.onClick.AddListener(HandlePrimaryResultClick);
            }

            if (_secondaryResultButton != null)
            {
                _secondaryResultButton.onClick.AddListener(HandleSecondaryResultClick);
            }

            HidePopups();
        }

        public void PopulateLevelList(IReadOnlyList<LevelData> levels, int currentIndex)
        {
            if (_levelListContainer == null)
            {
                return;
            }

            for (int i = _levelListContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(_levelListContainer.GetChild(i).gameObject);
            }

            for (int i = 0; i < levels.Count; i++)
            {
                int index = i;
                LevelData level = levels[i];

                var btnGo = new GameObject($"LevelBtn_{level.levelId}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                btnGo.transform.SetParent(_levelListContainer, false);

                var layoutElem = btnGo.GetComponent<LayoutElement>();
                layoutElem.preferredHeight = 96f;
                layoutElem.flexibleWidth = 1f;

                var img = btnGo.GetComponent<Image>();
                img.color = index == currentIndex
                    ? new Color(0.20f, 0.56f, 0.86f, 1f)
                    : new Color(0.18f, 0.23f, 0.31f, 1f);

                var btn = btnGo.GetComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() =>
                {
                    CloseLevelSelect();
                    OnLevelSelected?.Invoke(index);
                });

                var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                textGo.transform.SetParent(btnGo.transform, false);
                var textRect = textGo.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = new Vector2(20f, 8f);
                textRect.offsetMax = new Vector2(-20f, -8f);

                var label = textGo.GetComponent<Text>();
                label.font = _font;
                label.text = $"LEVEL {level.levelId}  -  {level.levelName}";
                label.fontSize = 28;
                label.fontStyle = FontStyle.Bold;
                label.alignment = TextAnchor.MiddleLeft;
                label.color = Color.white;
                label.raycastTarget = false;
            }
        }

        public void UpdateHeader(LevelData level, int remainingCars)
        {
            if (_levelTitleText != null && level != null)
            {
                _levelTitleText.text = $"LEVEL {level.levelId}";
            }

            UpdateRemainingCars(remainingCars);
        }

        public void UpdateRemainingCars(int remainingCars)
        {
            if (_remainingCarsText != null)
            {
                _remainingCarsText.text = $"CARS: {remainingCars}";
            }
        }

        public void ShowWin(LevelData level, bool hasNextLevel)
        {
            _isWinPopup = true;
            _hasNextLevel = hasNextLevel;

            if (_resultOverlay != null)
            {
                _resultOverlay.SetActive(true);
            }

            if (_resultTitleText != null)
            {
                _resultTitleText.text = "LEVEL COMPLETE!";
                _resultTitleText.color = new Color(0.18f, 0.82f, 0.48f, 1f);
            }

            if (_resultSubtitleText != null)
            {
                _resultSubtitleText.text = hasNextLevel
                    ? $"Cleared Level {level.levelId} ({level.levelName})!"
                    : "All levels completed! Great parking control!";
            }

            if (_primaryResultButton != null)
            {
                _primaryResultButton.gameObject.SetActive(true);
                _primaryResultButtonText.text = hasNextLevel ? "NEXT LEVEL" : "PLAY AGAIN";
            }

            if (_secondaryResultButton != null)
            {
                _secondaryResultButton.gameObject.SetActive(hasNextLevel);
                _secondaryResultButtonText.text = "REPLAY";
            }
        }

        public void ShowLose(GameStatus status)
        {
            _isWinPopup = false;
            _hasNextLevel = false;

            if (_resultOverlay != null)
            {
                _resultOverlay.SetActive(true);
            }

            if (_resultTitleText != null)
            {
                _resultTitleText.text = "GAME OVER";
                _resultTitleText.color = new Color(0.92f, 0.30f, 0.26f, 1f);
            }

            if (_resultSubtitleText != null)
            {
                _resultSubtitleText.text = status == GameStatus.LostDeadlock
                    ? "No car has a clear exit path!"
                    : "Holding tray is full (7/7) with no match!";
            }

            if (_primaryResultButton != null)
            {
                _primaryResultButton.gameObject.SetActive(true);
                _primaryResultButtonText.text = "RETRY";
            }

            if (_secondaryResultButton != null)
            {
                _secondaryResultButton.gameObject.SetActive(false);
            }
        }

        public void HidePopups()
        {
            if (_resultOverlay != null)
            {
                _resultOverlay.SetActive(false);
            }

            if (_levelSelectOverlay != null)
            {
                _levelSelectOverlay.SetActive(false);
            }
        }

        public void OpenLevelSelect()
        {
            if (_levelSelectOverlay != null)
            {
                _levelSelectOverlay.SetActive(true);
            }
        }

        public void CloseLevelSelect()
        {
            if (_levelSelectOverlay != null)
            {
                _levelSelectOverlay.SetActive(false);
            }
        }

        private void HandlePrimaryResultClick()
        {
            HidePopups();
            if (_isWinPopup && _hasNextLevel)
            {
                OnNextLevelClicked?.Invoke();
            }
            else
            {
                OnRestartClicked?.Invoke();
            }
        }

        private void HandleSecondaryResultClick()
        {
            HidePopups();
            OnRestartClicked?.Invoke();
        }
    }
}
