using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public class Crosshair : MonoBehaviour
{
    [Header("Crosshair")]
    public Sprite sprite;// Картинка крестика
    [Min(1)] public int size = 16;// Размер прицела
    private float nextSpriteLoad;

    void OnEnable()
    {
        Apply();
    }

    void Update()
    {
        if (sprite != null || Time.unscaledTime < nextSpriteLoad) return;
        nextSpriteLoad = Time.unscaledTime + 0.5f;
        Apply();// Если картинка ещё импортировалась при запуске
    }

    void Apply()
    {
        if (sprite == null)
        {
            GameObject prefab = Resources.Load<GameObject>("Crosshair");
            if (prefab != null) sprite = prefab.GetComponent<Image>().sprite;
        }
        if (sprite == null) return;
        Image image = GetComponent<Image>();
        image.overrideSprite = null;
        image.sprite = sprite;// Меняем старый кружок на крестик
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.material = null;
        image.color = Color.white;
        image.enabled = true;
        gameObject.name = "Crosshair";
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.one * Mathf.Max(1, size);
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
    }

    public static void EnsureCrosshair()
    {
        if (!Application.isPlaying) return;
        Image target = null;
        foreach (Image image in FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (image.name == "Crosshair") { target = image; break; }
            Canvas canvas = image.canvas;
            RectTransform rect = image.rectTransform;
            if (canvas == null || canvas.name != "UI" || image.transform.parent != canvas.transform) continue;
            if (rect.anchorMin == new Vector2(0.5f, 0.5f) && rect.anchorMax == rect.anchorMin &&
                rect.anchoredPosition.sqrMagnitude < 0.01f && rect.sizeDelta.x <= 32f && rect.sizeDelta.y <= 32f)
                target = image;// Старый прицел в уже открытой сцене
        }
        if (target == null)
        {
            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (canvas.name != "UI" || !canvas.isRootCanvas) continue;
                GameObject prefab = Resources.Load<GameObject>("Crosshair");
                if (prefab != null) Instantiate(prefab, canvas.transform, false).name = "Crosshair";
                return;
            }
            return;
        }
        Crosshair crosshair = target.GetComponent<Crosshair>();
        if (crosshair == null) crosshair = target.gameObject.AddComponent<Crosshair>();
        crosshair.Apply();
    }
}
