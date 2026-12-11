using UnityEngine;// Подключаем основные классы Unity: объекты, камеры, цвета
using UnityEngine.Rendering;// Подключаем события начала и конца отрисовки камеры
using UnityEngine.UI;// Подключаем Image для цветной плашки на экране

[DisallowMultipleComponent]// Запрещаем добавлять второй такой же скрипт на один объект
[DefaultExecutionOrder(100)]// Выполняем этот скрипт позже скриптов с обычным порядком 0
public class UnderwaterEffect : MonoBehaviour// Скрипт подводного эффекта, который можно добавить на объект
{// Начало скрипта
    [Header("Underwater")]// Заголовок раздела настроек в инспекторе
    public GameObject overlay;// Объект с полупрозрачной цветной плашкой на весь экран
    public Color waterColor = new Color(0.02f, 0.16f, 0.28f, 1f);// Цвет дальнего тумана: красный, зелёный, синий и непрозрачность
    public Color overlayColor = new Color(0.08f, 0.28f, 0.55f, 0.12f);// Цвет плашки; последнее число 0.12 задаёт слабую непрозрачность
    [Min(1f)] public float visibility = 32f;// Расстояние, на котором туман полностью скрывает мир; в инспекторе минимум 1

    private Movement movement;// Скрипт игрока: из него берём текущую камеру и проверку воды
    private Image image;// Компонент Image на объекте плашки, через него меняем цвет
    private Camera renderingCamera;// Камера, для которой мы временно включили водяной туман
    private bool oldFog, changed;// oldFog — был ли включён туман; changed — меняли ли мы настройки
    private FogMode oldMode;// Сохранённый способ расчёта обычного тумана
    private Color oldFogColor, oldBackground;// Сохранённые цвета обычного тумана и фона камеры
    private float oldStart, oldEnd, oldDensity, oldFar;// Сохраняем начало, конец и плотность тумана, а также дальность камеры
    private CameraClearFlags oldClear;// Сохранённый режим заполнения фона камеры

    void OnEnable()// Unity вызывает эту функцию при включении скрипта: находим плашку и подключаем события камеры
    {// Начало подготовки эффекта
        movement = GetComponent<Movement>();// Ищем Movement на том же объекте, где стоит этот скрипт
        if (overlay == null)// Если плашку ещё не назначили
        {// Начинаем искать её в интерфейсе
            GameObject ui = GameObject.Find("UI");// Ищем активный объект с именем UI
            if (ui != null)// Продолжаем, только если нашли UI
            {// Начало работы с найденным интерфейсом
                Transform existing = ui.transform.Find("UnderWater");// Ищем внутри UI дочерний объект UnderWater
                if (existing != null) overlay = existing.gameObject;// Если он есть, используем готовую плашку
                else// Если готовой плашки нет
                {// Создаём новую плашку
                    overlay = new GameObject("UnderWater", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));// Создаём объект с размером для UI, отрисовкой и картинкой
                    overlay.transform.SetParent(ui.transform, false);// Помещаем плашку внутрь UI, используя координаты интерфейса
                    RectTransform rect = overlay.GetComponent<RectTransform>();// Получаем настройки положения и размера плашки
                    rect.anchorMin = Vector2.zero;// Привязываем нижний левый угол к нижнему левому углу UI
                    rect.anchorMax = Vector2.one;// Привязываем верхний правый угол к верхнему правому углу UI
                    rect.offsetMin = rect.offsetMax = Vector2.zero;// Убираем отступы: плашка занимает весь родительский прямоугольник
                    overlay.transform.SetAsFirstSibling();// Ставим плашку первой, чтобы хотбар и крестик рисовались поверх неё
                }// Закончили создавать плашку
            }// Закончили работу с найденным UI
        }// Закончили поиск плашки
        if (overlay != null) overlay.SetActive(false);// Сначала скрываем плашку, дальше её включит проверка воды
        RenderPipelineManager.beginCameraRendering += BeginCamera;// Просим Unity вызывать BeginCamera перед отрисовкой каждой камеры
        RenderPipelineManager.endCameraRendering += EndCamera;// Просим Unity вызывать EndCamera после отрисовки каждой камеры
    }// Конец OnEnable

    void LateUpdate()// Каждый кадр после Update проверяем положение камеры и включаем или убираем плашку
    {// Начало обновления плашки
        if (overlay == null) return;// Если плашки нет, выходим из этой функции
        if (image == null || image.gameObject != overlay) image = overlay.GetComponent<Image>();// Получаем Image, если ещё не получили его или сменили плашку
        if (image != null)// Если у плашки есть компонент Image
        {// Настраиваем её вид и поведение
            image.color = overlayColor;// Применяем цвет и непрозрачность из инспектора
            image.raycastTarget = false;// Плашка не должна перехватывать нажатия на кнопки интерфейса
        }// Закончили настройки Image
        Camera camera = movement != null ? movement.currentCamera : null;// Если Movement найден, берём его текущую камеру, иначе получаем null
        bool underwater = movement != null// Сначала убеждаемся, что Movement существует
            && movement.isActiveAndEnabled// И что Movement и его объект включены
            && camera != null// И что текущая камера существует
            && movement.IsWaterAt(camera.transform.position);// Проверяем, находится ли именно камера внутри блока воды
        if (overlay.activeSelf != underwater) overlay.SetActive(underwater);// Меняем состояние плашки только при необходимости: под водой включаем, снаружи выключаем
    }// Конец LateUpdate

    void BeginCamera(ScriptableRenderContext context, Camera camera)// Перед отрисовкой включаем водяной туман; camera — отрисовываемая камера, context — данные отрисовки, здесь они не нужны
    {// Начало подготовки камеры
        if (movement == null// Если нет Movement
            || !movement.isActiveAndEnabled// Или Movement выключен
            || camera != movement.currentCamera// Или сейчас рисуется другая камера
            || !movement.IsWaterAt(camera.transform.position)) return;// Или эта камера не под водой — выходим, ничего не меняя
        renderingCamera = camera;// Запоминаем камеру, для которой применяем эффект
        oldFog = RenderSettings.fog;// Запоминаем, был ли включён обычный туман
        oldMode = RenderSettings.fogMode;// Запоминаем обычный режим тумана
        oldFogColor = RenderSettings.fogColor;// Запоминаем обычный цвет тумана
        oldStart = RenderSettings.fogStartDistance;// Запоминаем расстояние начала обычного тумана
        oldEnd = RenderSettings.fogEndDistance;// Запоминаем расстояние полного скрытия объектов обычным линейным туманом
        oldDensity = RenderSettings.fogDensity;// Запоминаем плотность обычного тумана для нелинейных режимов
        oldClear = camera.clearFlags;// Запоминаем, как камера заполняла фон
        oldBackground = camera.backgroundColor;// Запоминаем прежний цвет фона камеры
        oldFar = camera.farClipPlane;// Запоминаем прежнюю дальнюю границу видимости камеры
        changed = true;// Отмечаем, что настройки теперь потребуется вернуть
        RenderSettings.fog = true;// Включаем туман
        RenderSettings.fogMode = FogMode.Linear;// Выбираем режим, где сила тумана равномерно растёт с расстоянием
        RenderSettings.fogColor = waterColor;// Задаём туману цвет воды
        RenderSettings.fogStartDistance = 0f;// Туман начинает усиливаться сразу от камеры
        RenderSettings.fogEndDistance = Mathf.Max(1f, visibility);// На расстоянии visibility мир скрыт туманом; не даём расстоянию стать меньше 1
        camera.clearFlags = CameraClearFlags.SolidColor;// Вместо скайбокса заполняем фон одним цветом
        camera.backgroundColor = waterColor;// Фон тоже делаем цвета воды
        camera.farClipPlane = Mathf.Min(oldFar, Mathf.Max(camera.nearClipPlane + 0.01f, visibility * 1.1f));// Ограничиваем дальность чуть дальше тумана, но не дальше прежнего значения; внутренняя Max оставляет запас после ближней границы
    }// Конец BeginCamera: теперь Unity может нарисовать кадр с водяным туманом

    void EndCamera(ScriptableRenderContext context, Camera camera)// Unity вызывает после отрисовки камеры; возвращаем обычные настройки
    {// Начало завершения эффекта для этой камеры
        if (camera == renderingCamera) RestoreFog();// Возвращаем настройки только после камеры, для которой их меняли
    }// Конец EndCamera

    void RestoreFog()// Возвращает туман и камеру к состоянию, которое было до подводного эффекта
    {// Начало восстановления настроек
        if (!changed) return;// Если ничего не меняли, возвращать нечего
        RenderSettings.fog = oldFog;// Возвращаем прежнее включение или выключение тумана
        RenderSettings.fogMode = oldMode;// Возвращаем прежний режим тумана
        RenderSettings.fogColor = oldFogColor;// Возвращаем прежний цвет тумана
        RenderSettings.fogStartDistance = oldStart;// Возвращаем прежнее начало тумана
        RenderSettings.fogEndDistance = oldEnd;// Возвращаем прежний конец тумана
        RenderSettings.fogDensity = oldDensity;// Возвращаем прежнюю плотность тумана
        if (renderingCamera != null)// Если камера ещё существует
        {// Восстанавливаем её личные настройки
            renderingCamera.clearFlags = oldClear;// Возвращаем прежний способ заполнения фона
            renderingCamera.backgroundColor = oldBackground;// Возвращаем прежний цвет фона
            renderingCamera.farClipPlane = oldFar;// Возвращаем прежнюю дальность видимости
        }// Закончили восстановление камеры
        renderingCamera = null;// Забываем камеру, потому что эффект для её кадра уже закончен
        changed = false;// Отмечаем, что все сохранённые настройки возвращены
    }// Конец RestoreFog

    void OnDisable()// Unity вызывает при отключении скрипта: убираем эффект и отключаем события
    {// Начало отключения эффекта
        RenderPipelineManager.beginCameraRendering -= BeginCamera;// Больше не вызываем BeginCamera по событию начала отрисовки
        RenderPipelineManager.endCameraRendering -= EndCamera;// Больше не вызываем EndCamera по событию конца отрисовки
        RestoreFog();// На случай отключения посреди кадра сразу возвращаем обычные настройки
        if (overlay != null) overlay.SetActive(false);// Скрываем цветную плашку, если она существует
    }// Конец OnDisable
}// Конец скрипта UnderwaterEffect
