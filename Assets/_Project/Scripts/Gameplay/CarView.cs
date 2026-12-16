using System;
using System.Collections;
using System.Collections.Generic;
using CarMatch.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CarMatch.Gameplay
{
    public class CarView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private RectTransform _rectTransform;
        private Image _bodyImage;
        private Image _roofImage;
        private Image _outlineImage;
        private Image _headlightLeft;
        private Image _headlightRight;
        private Text _labelText;

        private CarModel _model;
        private Action<int> _onClicked;
        private bool _interactable = true;
        private bool _isHovered;
        private Coroutine _activeAnim;
        private Coroutine _shakeAnim;
        private Vector2 _restPos;

        public int CarId => _model != null ? _model.Id : -1;
        public CarColor CarColor => _model != null ? _model.Color : CarColor.Red;
        public RectTransform RectTransform => _rectTransform;

        public static CarView Create(Transform parent, CarModel model, Vector2 anchoredPos, float size, Action<int> onClicked)
        {
            var go = new GameObject($"Car_{model.Id}_{model.Color}", typeof(RectTransform), typeof(Image), typeof(CarView));
            go.transform.SetParent(parent, false);

            var view = go.GetComponent<CarView>();
            view.Initialize(model, anchoredPos, size, onClicked);
            return view;
        }

        private void Initialize(CarModel model, Vector2 anchoredPos, float size, Action<int> onClicked)
        {
            _model = model;
            _onClicked = onClicked;
            _rectTransform = GetComponent<RectTransform>();
            _rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _rectTransform.anchoredPosition = anchoredPos;
            _rectTransform.sizeDelta = new Vector2(size, size);
            _restPos = anchoredPos;

            // Body
            _bodyImage = GetComponent<Image>();
            _bodyImage.sprite = ProceduralSpriteLibrary.RoundedRect;
            _bodyImage.type = Image.Type.Sliced;
            _bodyImage.raycastTarget = true;

            // Roof / windshield accent
            var roofGo = new GameObject("Roof", typeof(RectTransform), typeof(Image));
            roofGo.transform.SetParent(transform, false);
            var roofRect = roofGo.GetComponent<RectTransform>();
            roofRect.anchorMin = new Vector2(0.18f, 0.22f);
            roofRect.anchorMax = new Vector2(0.82f, 0.78f);
            roofRect.offsetMin = Vector2.zero;
            roofRect.offsetMax = Vector2.zero;
            _roofImage = roofGo.GetComponent<Image>();
            _roofImage.sprite = ProceduralSpriteLibrary.RoundedRect;
            _roofImage.type = Image.Type.Sliced;
            _roofImage.raycastTarget = false;

            // Headlights (top-down subtle detail)
            _headlightLeft = CreateDot("HeadlightL", new Vector2(0.24f, 0.87f), new Vector2(0.11f, 0.08f));
            _headlightRight = CreateDot("HeadlightR", new Vector2(0.76f, 0.87f), new Vector2(0.11f, 0.08f));

            // Movable highlight outline (thin hollow frame around the car)
            var outlineGo = new GameObject("Outline", typeof(RectTransform), typeof(Image));
            outlineGo.transform.SetParent(transform, false);
            var outlineRect = outlineGo.GetComponent<RectTransform>();
            outlineRect.anchorMin = Vector2.zero;
            outlineRect.anchorMax = Vector2.one;
            outlineRect.offsetMin = new Vector2(-4f, -4f);
            outlineRect.offsetMax = new Vector2(4f, 4f);
            _outlineImage = outlineGo.GetComponent<Image>();
            _outlineImage.sprite = ProceduralSpriteLibrary.BorderFrame;
            _outlineImage.type = Image.Type.Sliced;
            _outlineImage.fillCenter = false;
            _outlineImage.color = new Color(1f, 1f, 1f, 0.92f);
            _outlineImage.raycastTarget = false;

            // Label (color code or '?' when hidden)
            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(transform, false);
            var labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            _labelText = labelGo.GetComponent<Text>();
            _labelText.font = ProceduralSpriteLibrary.DefaultFont;
            _labelText.alignment = TextAnchor.MiddleCenter;
            _labelText.fontStyle = FontStyle.Bold;
            _labelText.resizeTextForBestFit = true;
            _labelText.resizeTextMinSize = 12;
            _labelText.resizeTextMaxSize = 36;
            _labelText.color = new Color(1f, 1f, 1f, 0.95f);
            _labelText.raycastTarget = false;

            var shadow = labelGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);

            RefreshVisual();
        }

        private Image CreateDot(string name, Vector2 anchorCenter, Vector2 anchorSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorCenter - anchorSize * 0.5f;
            rect.anchorMax = anchorCenter + anchorSize * 0.5f;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = ProceduralSpriteLibrary.Circle;
            img.color = new Color(1f, 0.97f, 0.78f, 0.85f);
            img.raycastTarget = false;
            return img;
        }

        public void RefreshVisual()
        {
            if (_model == null)
            {
                return;
            }

            if (!_model.IsColorVisible)
            {
                _bodyImage.color = VisualPalette.MysteryCarColor;
                _roofImage.color = VisualPalette.GetBlockedTint(VisualPalette.MysteryCarColor);
                _outlineImage.enabled = false;
                _headlightLeft.enabled = false;
                _headlightRight.enabled = false;
                _labelText.text = "?";
                _labelText.color = new Color(0.92f, 0.95f, 1f, 0.95f);
                return;
            }

            Color baseColor = VisualPalette.GetCarColor(_model.Color);
            bool highlighted = _model.IsInTray || _model.IsMovable;

            _bodyImage.color = highlighted ? baseColor : VisualPalette.GetBlockedTint(baseColor);
            _roofImage.color = highlighted
                ? VisualPalette.GetRoofTint(baseColor)
                : VisualPalette.GetBlockedTint(VisualPalette.GetRoofTint(baseColor));
            _outlineImage.enabled = !_model.IsInTray && _model.IsMovable;
            _headlightLeft.enabled = true;
            _headlightRight.enabled = true;
            _headlightLeft.color = highlighted ? new Color(1f, 0.97f, 0.78f, 0.9f) : new Color(0.5f, 0.5f, 0.5f, 0.35f);
            _headlightRight.color = _headlightLeft.color;
            _labelText.text = VisualPalette.GetColorShortCode(_model.Color);
            _labelText.color = highlighted ? new Color(1f, 1f, 1f, 0.95f) : new Color(0.85f, 0.88f, 0.92f, 0.55f);
        }

        public void SetInteractable(bool interactable)
        {
            _interactable = interactable;
            _bodyImage.raycastTarget = interactable;
            if (!interactable && _isHovered)
            {
                _isHovered = false;
                transform.localScale = Vector3.one;
            }
        }

        public void PlaySpawnPopIn(float delay = 0f)
        {
            if (_activeAnim != null)
            {
                StopCoroutine(_activeAnim);
            }
            _activeAnim = StartCoroutine(SpawnPopRoutine(delay));
        }

        public void PlayBlockedShake()
        {
            if (_shakeAnim != null)
            {
                StopCoroutine(_shakeAnim);
                _rectTransform.anchoredPosition = _restPos;
            }
            _shakeAnim = StartCoroutine(BlockedShakeRoutine());
        }

        public void DriveToTray(
            Transform animationLayer,
            List<Vector3> worldWaypoints,
            Func<Vector3> getDynamicTrayWorldPos,
            float traySlotSize,
            Action onArrived)
        {
            SetInteractable(false);
            RefreshVisual();
            transform.SetParent(animationLayer, true);
            transform.SetAsLastSibling();

            if (_activeAnim != null)
            {
                StopCoroutine(_activeAnim);
            }
            _activeAnim = StartCoroutine(DriveToTrayRoutine(worldWaypoints, getDynamicTrayWorldPos, traySlotSize, onArrived));
        }

        public void SlideInTray(Vector3 targetWorldPos, float targetSize)
        {
            if (_activeAnim != null)
            {
                StopCoroutine(_activeAnim);
            }
            _activeAnim = StartCoroutine(SlideInTrayRoutine(targetWorldPos, targetSize));
        }

        public void PlayMatchPopAndDestroy()
        {
            SetInteractable(false);
            if (_activeAnim != null)
            {
                StopCoroutine(_activeAnim);
            }
            _activeAnim = StartCoroutine(MatchPopRoutine());
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_interactable || _model == null)
            {
                return;
            }

            _onClicked?.Invoke(_model.Id);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_interactable || _model == null || !_model.IsMovable)
            {
                return;
            }

            _isHovered = true;
            transform.localScale = Vector3.one * 1.07f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_isHovered)
            {
                _isHovered = false;
                transform.localScale = Vector3.one;
            }
        }

        private IEnumerator SpawnPopRoutine(float delay)
        {
            transform.localScale = Vector3.zero;
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            float elapsed = 0f;
            const float duration = 0.24f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scale = EaseOutBack(t);
                transform.localScale = Vector3.one * scale;
                yield return null;
            }

            transform.localScale = Vector3.one;
            _activeAnim = null;
        }

        private IEnumerator BlockedShakeRoutine()
        {
            const float duration = 0.22f;
            const float amplitude = 9f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float offsetX = Mathf.Sin(t * Mathf.PI * 5f) * amplitude * (1f - t);
                _rectTransform.anchoredPosition = _restPos + new Vector2(offsetX, 0f);
                yield return null;
            }

            _rectTransform.anchoredPosition = _restPos;
            _shakeAnim = null;
        }

        private IEnumerator DriveToTrayRoutine(
            List<Vector3> worldWaypoints,
            Func<Vector3> getDynamicTrayWorldPos,
            float traySlotSize,
            Action onArrived)
        {
            transform.localScale = Vector3.one * 1.04f;

            // Phase 1: Drive smoothly at uniform speed along BFS path and around the Outer Exit Road perimeter
            // Scale speed with canvas lossyScale so it feels consistent at any screen resolution
            float canvasScale = Mathf.Max(0.1f, transform.lossyScale.x);
            float driveSpeed = 1650f * canvasScale;

            for (int i = 1; i < worldWaypoints.Count; i++)
            {
                Vector3 from = transform.position;
                Vector3 to = worldWaypoints[i];
                Vector3 delta = to - from;
                float dist = delta.magnitude;
                if (dist < 0.001f)
                {
                    continue;
                }

                // Orient car nose (top/headlights) smoothly toward travel direction
                float targetAngle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 90f;
                Quaternion startRot = transform.rotation;
                Quaternion endRot = Quaternion.Euler(0f, 0f, targetAngle);

                float duration = Mathf.Max(0.03f, dist / driveSpeed);
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    transform.position = Vector3.Lerp(from, to, t);
                    transform.rotation = Quaternion.Slerp(startRot, endRot, Mathf.Clamp01(t * 2.5f));
                    yield return null;
                }

                transform.position = to;
                transform.rotation = endRot;
            }

            // Phase 2: Park smoothly from the bottom exit road into the dynamic reserved slot in the Holding Tray
            Vector3 startPos = transform.position;
            Quaternion parkStartRot = transform.rotation;
            Vector2 startSize = _rectTransform.sizeDelta;
            Vector2 targetSize = new Vector2(traySlotSize, traySlotSize);
            const float glideDuration = 0.20f;
            float glideElapsed = 0f;

            while (glideElapsed < glideDuration)
            {
                glideElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(glideElapsed / glideDuration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                Vector3 targetPos = getDynamicTrayWorldPos();
                transform.position = Vector3.Lerp(startPos, targetPos, ease);
                transform.rotation = Quaternion.Slerp(parkStartRot, Quaternion.identity, ease);
                _rectTransform.sizeDelta = Vector2.Lerp(startSize, targetSize, ease);
                transform.localScale = Vector3.Lerp(Vector3.one * 1.04f, Vector3.one, ease);
                yield return null;
            }

            transform.position = getDynamicTrayWorldPos();
            transform.rotation = Quaternion.identity;
            _rectTransform.sizeDelta = targetSize;
            transform.localScale = Vector3.one;
            _activeAnim = null;

            onArrived?.Invoke();
        }

        private IEnumerator SlideInTrayRoutine(Vector3 targetWorldPos, float targetSize)
        {
            Vector3 startPos = transform.position;
            Vector2 startSize = _rectTransform.sizeDelta;
            Vector2 endSize = new Vector2(targetSize, targetSize);
            const float duration = 0.14f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 2f);
                transform.position = Vector3.Lerp(startPos, targetWorldPos, ease);
                _rectTransform.sizeDelta = Vector2.Lerp(startSize, endSize, ease);
                yield return null;
            }

            transform.position = targetWorldPos;
            _rectTransform.sizeDelta = endSize;
            _activeAnim = null;
        }

        private IEnumerator MatchPopRoutine()
        {
            _bodyImage.color = Color.white;
            float elapsed = 0f;
            const float duration = 0.22f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scale = t < 0.35f
                    ? Mathf.Lerp(1f, 1.28f, t / 0.35f)
                    : Mathf.Lerp(1.28f, 0f, (t - 0.35f) / 0.65f);
                transform.localScale = Vector3.one * scale;
                yield return null;
            }

            Destroy(gameObject);
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
    }
}
