using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed class NumberBubbleMotion : MonoBehaviour
    {
        Button button;
        RectTransform hitArea, artwork;
        Camera eventCamera;
        bool nearby;
        float elapsed, amount, startAmount;
        const float SpringDuration = .36f;

        void Awake()
        {
            button = GetComponent<Button>();
            hitArea = (RectTransform)transform;
            Canvas canvas = GetComponentInParent<Canvas>().rootCanvas;
            eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

            Image hitImage = (Image)button.targetGraphic;
            var visual = new GameObject("Bubble artwork", typeof(RectTransform), typeof(Image));
            artwork = (RectTransform)visual.transform;
            artwork.SetParent(hitArea, false);
            artwork.anchorMin = Vector2.zero;
            artwork.anchorMax = Vector2.one;
            artwork.offsetMin = artwork.offsetMax = Vector2.zero;
            Image bubble = visual.GetComponent<Image>();
            bubble.sprite = hitImage.sprite;
            bubble.preserveAspect = hitImage.preserveAspect;
            bubble.color = hitImage.color;
            bubble.raycastTarget = false;
            button.GetComponentInChildren<Text>(true).transform.SetParent(artwork, false);
            hitImage.color = Color.clear;
            button.targetGraphic = bubble;
        }

        void Update()
        {
            bool close = MouseIsNear();
            if (close != nearby)
            {
                nearby = close;
                startAmount = amount;
                elapsed = 0;
            }

            if (elapsed >= SpringDuration) return;
            elapsed = Mathf.Min(elapsed + Time.unscaledDeltaTime, SpringDuration);
            float t = elapsed / SpringDuration;
            float spring = 1f - (1f - t) * (1f - t) * Mathf.Cos(t * Mathf.PI * 2.6f);
            amount = Mathf.LerpUnclamped(startAmount, nearby ? 1f : 0f, spring);
            artwork.localScale = new Vector3(1 + amount * .065f, 1 + amount * .105f, 1);
            artwork.anchoredPosition = Vector2.up * (amount * hitArea.rect.height * .04f);
        }

        bool MouseIsNear()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !button.IsInteractable() ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(hitArea, mouse.position.ReadValue(), eventCamera, out Vector2 point))
                return false;

            Rect rect = hitArea.rect;
            float range = Mathf.Min(rect.width, rect.height) * (nearby ? .66f : .62f);
            return (point - rect.center).sqrMagnitude <= range * range;
        }

        void OnDisable()
        {
            nearby = false;
            elapsed = SpringDuration;
            amount = 0;
            artwork.localScale = Vector3.one;
            artwork.anchoredPosition = Vector2.zero;
        }
    }
}
