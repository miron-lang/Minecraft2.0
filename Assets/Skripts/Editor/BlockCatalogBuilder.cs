// Подключаем Array, Enum и сравнение строк.
using System;
// Подключаем List и HashSet.
using System.Collections.Generic;
// Подключаем API редактора. Поэтому файл находится в папке Editor.
using UnityEditor;
// Подключаем интерфейс обработки подготовки сборки игры.
using UnityEditor.Build;
// Подключаем тип отчёта о сборке.
using UnityEditor.Build.Reporting;
using UnityEditor.VersionControl;
// Подключаем GameObject, ScriptableObject и Debug.
using UnityEngine;

[InitializeOnLoad]
public class BlockCatalogBuilder : AssetPostprocessor, IPreprocessBuildWithReport
{
    // Указываем путь сохранённого каталога. Resources позволяет загрузить его в игре.
    private const string CatalogPath = "Assets/Resources/BlockCatalog.asset";
    // Запоминаем, запланировано ли обновление, чтобы не запускать его много раз подряд.
    private static bool queued;
    // Задаём порядок вызова перед сборкой. Здесь используется обычный приоритет 0.
    public int callbackOrder => 0;

    // После загрузки класса планируем обновление каталога.
    static BlockCatalogBuilder() { QueueRebuild(); }

    // Добавляем команду ручного обновления в верхнее меню Unity.
    [MenuItem("Tools/Blocks/Rebuild Catalog")]

    public static void Rebuild()
    {
        // Проверяем существование папки для каталога.
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");// Создаём папку Resources внутри Assets.

        // Пытаемся загрузить ранее сохранённый каталог.
        BlockCatalog catalog = AssetDatabase.LoadAssetAtPath<BlockCatalog>(CatalogPath);
        // Если ресурса ещё нет, создаём его.
        if (catalog == null)
        {
            // Создаём объект каталога в памяти редактора.
            catalog = ScriptableObject.CreateInstance<BlockCatalog>();
            // Сохраняем его как ресурс .asset.
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        // Ищем все префабы в папке блоков и её подпапках.
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Blocks" });
        // Сортируем идентификаторы, чтобы порядок записей был стабильным.
        Array.Sort(guids, StringComparer.Ordinal);
        // Создаём список новых записей каталога.
        var entries = new List<BlockCatalog.Entry>();
        // Запоминаем уже найденные типы для проверки дубликатов.
        var found = new HashSet<BlockType>();
        // Перебираем все найденные префабы.

        foreach (string guid in guids)
        {
            // Переводим GUID в путь и загружаем префаб как ресурс.
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            // Пробуем найти тип по имени префаба без учёта регистра. Воздух пропускаем.
            if (!Enum.TryParse(prefab.name, true, out BlockType type) || type == BlockType.Air)
                continue;// Переходим к следующему префабу.

            // Add вернёт false, если такой тип уже встречался.
            if (!found.Add(type))
            {
                // Предупреждаем о двух префабах для одного типа.
                Debug.LogWarning($"Повторное имя блока {prefab.name}, проверь префабы.", prefab);
                // Переходим к следующему префабу.
                continue;
            }
            // Добавляем соответствие типа блока и префаба.
            entries.Add(new BlockCatalog.Entry { type = type, prefab = prefab });
        }

        // Сравниваем количество старых и новых записей.
        bool changed = catalog.entries.Length != entries.Count;
        // Если количество совпало, сравниваем записи до первого отличия.
        for (int i = 0; !changed && i < entries.Count; i++)
            // Проверяем, изменился ли тип блока в записи.
            changed = catalog.entries[i].type != entries[i].type ||
                // Также проверяем, изменился ли префаб.
                catalog.entries[i].prefab != entries[i].prefab;
        // Если каталог уже актуален, повторное сохранение не требуется.
        if (!changed)
            return;// Завершаем текущий метод.

        // Заменяем записи каталога собранным массивом.
        catalog.entries = entries.ToArray();
        // Сообщаем редактору, что ресурс изменён и требует сохранения.
        EditorUtility.SetDirty(catalog);
        // Сохраняем изменённые ресурсы на диск.
        AssetDatabase.SaveAssets();
    }

    // Планируем отложенное обновление после текущей обработки ресурсов.
    private static void QueueRebuild()
    {
        // Проверяем, не было ли обновление уже запланировано.
        if (queued) return;

        // Завершаем текущий метод.
        // Помечаем обновление как запланированное.
        queued = true;
        // Добавляем действие на ближайший отложенный вызов редактора. Это лямбда-функция.
        EditorApplication.delayCall += () =>
        {
            // Снимаем отметку перед выполнением отложенного действия.
            queued = false;
            // Обновляем ресурс только вне Play и вне перехода в Play.
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
                Rebuild();// Собираем каталог заново.
        };
    }

    // Unity передаёт пути импортированных и удалённых ресурсов.
    private static void OnPostprocessAllAssets(string[] imported, string[] deleted,
        // Также получаем новые и прежние пути перемещённых ресурсов.
        string[] moved, string[] movedFrom)
    {
        // Проверяем пути импортированных ресурсов.
        foreach (string path in imported)
            if (path.StartsWith("Assets/Prefabs/Blocks/", StringComparison.Ordinal))
                QueueRebuild();// Планируем одно обновление для группы изменений.
        // Изменения внутри папки блоков требуют обновить каталог.

        // Проверяем пути удалённых ресурсов.
        foreach (string path in deleted)
            // Изменения внутри папки блоков требуют обновить каталог.
            if (path.StartsWith("Assets/Prefabs/Blocks/", StringComparison.Ordinal))
                QueueRebuild();// Планируем одно обновление для группы изменений.

        // Проверяем новые пути перемещённых ресурсов.
        foreach (string path in moved)
            // Изменения внутри папки блоков требуют обновить каталог.
            if (path.StartsWith("Assets/Prefabs/Blocks/", StringComparison.Ordinal))
                QueueRebuild();// Планируем одно обновление для группы изменений.

        // Проверяем прежние пути перемещённых ресурсов.
        foreach (string path in movedFrom)
            // Изменения внутри папки блоков требуют обновить каталог.

            if (path.StartsWith("Assets/Prefabs/Blocks/", StringComparison.Ordinal))
                QueueRebuild();// Планируем одно обновление для группы изменений.
    }

    // Перед сборкой игры убеждаемся, что каталог содержит актуальные префабы.
    public void OnPreprocessBuild(BuildReport report) { Rebuild(); }
}