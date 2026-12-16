using System.Collections.Generic;
using CarMatch.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CarMatch.Gameplay
{
    public class TrayView : MonoBehaviour
    {
        [SerializeField] private RectTransform _trayPanel;
        [SerializeField] private RectTransform _slotsContainer;
        [SerializeField] private Image _dangerBorder;

        private readonly List<RectTransform> _slotRects = new List<RectTransform>();
        private readonly Dictionary<int, CarView> _arrivedCars = new Dictionary<int, CarView>();
        private readonly HashSet<int> _inFlightCars = new HashSet<int>();

        private int _capacity = 7;
        private float _carSlotSize = 104f;
        private bool _dangerActive;

        public float CarSlotSize => _carSlotSize;

        public void ConfigureReferences(RectTransform trayPanel, RectTransform slotsContainer, Image dangerBorder)
        {
            _trayPanel = trayPanel;
            _slotsContainer = slotsContainer;
            _dangerBorder = dangerBorder;
        }

        public void BuildTray(int capacity)
        {
            ClearTray();
            _capacity = Mathf.Max(3, capacity);

            if (_dangerBorder != null)
            {
                _dangerBorder.sprite = ProceduralSpriteLibrary.BorderFrame;
                _dangerBorder.type = Image.Type.Sliced;
                _dangerBorder.fillCenter = false;
                _dangerBorder.transform.SetAsLastSibling();
            }

            float containerWidth = _slotsContainer.rect.width > 10f ? _slotsContainer.rect.width : 940f;
            float spacing = 12f;
            float slotSize = Mathf.Min(116f, (containerWidth - spacing * (_capacity - 1)) / _capacity);
            _carSlotSize = slotSize * 0.86f;

            float totalWidth = _capacity * slotSize + (_capacity - 1) * spacing;
            float startX = -totalWidth * 0.5f + slotSize * 0.5f;

            for (int i = 0; i < _capacity; i++)
            {
                var slotGo = new GameObject($"TraySlot_{i}", typeof(RectTransform), typeof(Image));
                slotGo.transform.SetParent(_slotsContainer, false);

                var rect = slotGo.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(slotSize, slotSize);
                rect.anchoredPosition = new Vector2(startX + i * (slotSize + spacing), 0f);

                var img = slotGo.GetComponent<Image>();
                img.sprite = ProceduralSpriteLibrary.RoundedRect;
                img.type = Image.Type.Sliced;
                img.color = VisualPalette.TraySlotColor;
                img.raycastTarget = false;

                _slotRects.Add(rect);
            }

            SetDangerState(false);
        }

        public void ClearTray()
        {
            foreach (CarView car in _arrivedCars.Values)
            {
                if (car != null)
                {
                    Destroy(car.gameObject);
                }
            }
            _arrivedCars.Clear();
            _inFlightCars.Clear();

            for (int i = _slotsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(_slotsContainer.GetChild(i).gameObject);
            }
            _slotRects.Clear();
            SetDangerState(false);
        }

        public Vector3 GetSlotWorldPosition(int slotIndex)
        {
            if (_slotRects.Count == 0)
            {
                return _slotsContainer.position;
            }

            int clamped = Mathf.Clamp(slotIndex, 0, _slotRects.Count - 1);
            return _slotRects[clamped].position;
        }

        public void RegisterInFlight(int carId)
        {
            _inFlightCars.Add(carId);
        }

        public void RegisterArrived(CarView carView)
        {
            _inFlightCars.Remove(carView.CarId);
            _arrivedCars[carView.CarId] = carView;
            carView.transform.SetParent(_slotsContainer, true);
            carView.transform.SetAsLastSibling();
        }

        public void PopMatchedCars(IReadOnlyList<TrayMatchResult> matches)
        {
            for (int i = 0; i < matches.Count; i++)
            {
                IReadOnlyList<int> ids = matches[i].ClearedCarIds;
                for (int j = 0; j < ids.Count; j++)
                {
                    int carId = ids[j];
                    _inFlightCars.Remove(carId);
                    if (_arrivedCars.TryGetValue(carId, out CarView view))
                    {
                        _arrivedCars.Remove(carId);
                        if (view != null)
                        {
                            view.PlayMatchPopAndDestroy();
                        }
                    }
                }
            }
        }

        public void SyncTrayLayout(TrayController tray)
        {
            for (int i = 0; i < tray.Items.Count; i++)
            {
                int carId = tray.Items[i].CarId;
                if (_arrivedCars.TryGetValue(carId, out CarView view) && view != null)
                {
                    view.SlideInTray(GetSlotWorldPosition(i), _carSlotSize);
                }
            }

            SetDangerState(tray.Count >= tray.Capacity - 1);
        }

        private void SetDangerState(bool active)
        {
            _dangerActive = active;
            if (_dangerBorder != null)
            {
                _dangerBorder.enabled = active;
            }
        }

        private void Update()
        {
            if (_dangerActive && _dangerBorder != null)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 7f);
                Color c = VisualPalette.TrayDangerColor;
                c.a = pulse;
                _dangerBorder.color = c;
            }
        }
    }
}
