using System.Collections.Generic;
using UnityEngine;
using System;

public class BlockCatalog : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public BlockType type;
        public GameObject prefab;
    }

    public Entry[] entries = Array.Empty<Entry>();

    // Группа треугольников одного материала, расположенных на одной стороне блока.
    public class Face
    {
        // Направление стороны. Нулевой вектор обозначает внутреннюю или наклонную поверхность.
        public Vector3Int direction;
        // Готовый материал из MeshRenderer префаба.
        public Material material;
        // Координаты вершин этой группы относительно центра блока.
        public Vector3[] vertices;
        // Готовые координаты текстуры, скопированные из меша префаба.
        public Vector2[] uv;
        // Индексы вершин треугольников этой группы.
        public int[] triangles;
    }

    // Один раз прочитанные данные префаба для многократного использования в чанках.
    public class Template
    {
        // Создаём список групп граней. readonly запрещает заменить сам список, но позволяет менять его содержимое.
        public readonly List<Face> faces = new List<Face>();
        // Может ли этот блок полностью закрывать соседние грани.
        public bool occludes;
    }

    // Кэш связывает тип блока с уже прочитанными данными.
    private readonly Dictionary<BlockType, Template> templates = new Dictionary<BlockType, Template>();// Создаём пустой словарь кэша.

    // Возвращаем подготовленные данные нужного типа блока.
    public Template GetTemplate(BlockType type)
    {
        // Проверяем, читали ли уже этот тип. Найденное значение записывается в cached.
        if (templates.TryGetValue(type, out Template cached))
            return cached;// Возвращаем данные из кэша без повторного чтения меша.

        // Перебираем записи сохранённого каталога.
        foreach (Entry entry in entries)
        {
            // Пропускаем другие типы и записи с отсутствующим префабом.
            if (entry.type != type || entry.prefab == null)
                continue;// Переходим к следующему элементу ближайшего цикла.

            // Читаем геометрию, UV и материалы найденного префаба.
            Template template = ReadPrefab(entry.prefab);
            // Сохраняем результат, чтобы читать каждый префаб только один раз.
            templates[type] = template;
            // Возвращаем подготовленные данные вызывающему методу.
            return template;
        }

        // Сообщаем, что для этого типа в каталоге отсутствует префаб.
        Debug.LogWarning($"Нет префаба для блока {type} в BlockCatalog.", this);
        // Запоминаем отсутствие данных, чтобы не повторять предупреждение при каждом блоке.
        templates[type] = null;
        // Сообщаем вызывающему коду, что шаблон получить не удалось.
        return null;
    }

    // Читаем готовые ресурсы одного префаба без создания его экземпляра в сцене.
    private Template ReadPrefab(GameObject prefab)
    {
        // Создаём контейнер результата.
        var template = new Template();
        // Каждая из шести сторон должна полностью закрывать соседний блок.
        // Храним суммарную площадь треугольников для шести сторон и дополнительной внутренней группы.
        float[] coveredArea = new float[7];
        // Сначала считаем материалы непрозрачными, затем проверяем их.
        bool opaque = true;

        foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>())
        {
            // Берём исходный меш без создания копии ресурса.
            Mesh mesh = filter.sharedMesh;
            // Получаем компонент, в котором назначены материалы этого меша.
            MeshRenderer renderer = filter.GetComponent<MeshRenderer>();

            if (mesh == null || renderer == null || !renderer.enabled)
                continue;// Переходим к следующему элементу ближайшего цикла.

            // Проверяем, разрешено ли читать вершины меша из C#.
            if (!mesh.isReadable)
            {
                // Выводим подсказку для меша, у которого отключён доступ к данным.
                Debug.LogWarning($"Включи Read/Write у меша {mesh.name} ({prefab.name}).", prefab);
                // Непрочитанный блок считаем не закрывающим соседей.
                opaque = false;
                // Переходим к следующему элементу ближайшего цикла.
                continue;
            }

            // Учитываем преобразования дочерних мешей и масштаб префаба.
            // Начинаем матрицу преобразования без переноса корня префаба.
            Matrix4x4 matrix = Matrix4x4.TRS(Vector3.zero,
                // Учитываем поворот и масштаб корня префаба.
                prefab.transform.localRotation, prefab.transform.localScale) *
                // Переводим вершины дочернего меша в систему координат корня префаба.
                prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            // Получаем исходные вершины меша.
            Vector3[] source = mesh.vertices;
            // Получаем исходные UV. По ним уже настроены верх, низ и бока блока.
            Vector2[] sourceUV = mesh.uv;
            // Выделяем массив для преобразованных вершин.
            var vertices = new Vector3[source.Length];

            for (int i = 0; i < source.Length; i++)
                vertices[i] = matrix.MultiplyPoint3x4(source[i]);// Применяем матрицу преобразования к очередной вершине.

            // Берём материалы всех подмешей исходного renderer.
            Material[] materials = renderer.sharedMaterials;
            // Обрабатываем каждую часть исходного меша со своим материалом.
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                // Если материалов нет, используем null. Иначе продолжаем выбор ниже.
                Material material = materials.Length == 0 ? null :
                    // Берём материал этого подмеша, ограничивая индекс последним доступным.
                    materials[Mathf.Min(submesh, materials.Length - 1)];
                // Без материала эту часть не добавляем.
                if (material == null)
                    continue;// Переходим к следующему элементу ближайшего цикла.

                // Прозрачные и вырезаемые поверхности не закрывают соседей.
                // Оставляем opaque=true только при очереди ниже AlphaTest. Это упрощённая проверка прозрачности.
                opaque &= material.renderQueue < 2450;
                // Создаём семь групп индексов треугольников по сторонам.
                var groups = new List<int>[7];
                // Перебираем все группы.
                for (int i = 0; i < groups.Length; i++)
                    groups[i] = new List<int>();// Для каждой группы создаём отдельный пустой список.

                // Читаем индексы треугольников текущего подмеша.
                int[] indices = mesh.GetTriangles(submesh);

                for (int i = 0; i < indices.Length; i += 3)
                {
                    // Получаем координаты первой вершины треугольника.
                    Vector3 a = vertices[indices[i]];
                    // Получаем координаты второй вершины.
                    Vector3 b = vertices[indices[i + 1]];
                    // Получаем координаты третьей вершины.
                    Vector3 c = vertices[indices[i + 2]];
                    // Определяем, на какой стороне единичного блока лежит треугольник.
                    int side = FindSide(a, b, c);
                    // Векторное произведение даёт удвоенную площадь. Делим её на два и накапливаем.

                    coveredArea[side] += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
                    // Записываем первый индекс треугольника в выбранную группу.
                    groups[side].Add(indices[i]);
                    // Записываем второй индекс.
                    groups[side].Add(indices[i + 1]);
                    // Записываем третий индекс.
                    groups[side].Add(indices[i + 2]);
                }

                // Собираем отдельные данные для каждой непустой группы.
                for (int side = 0; side < groups.Length; side++)
                {
                    // Проверяем, есть ли в группе треугольники.
                    if (groups[side].Count == 0)
                        continue;// Переходим к следующему элементу ближайшего цикла.

                    // Сопоставляем исходные индексы вершин новым индексам внутри группы.
                    var remap = new Dictionary<int, int>();
                    // Список уникальных вершин этой группы.
                    var faceVertices = new List<Vector3>();
                    // Список соответствующих UV.
                    var faceUV = new List<Vector2>();
                    // Список индексов треугольников с новой нумерацией.
                    var triangles = new List<int>();

                    // Перебираем исходные индексы выбранной группы.
                    foreach (int original in groups[side])
                    {
                        // Если эта вершина ещё не добавлена, создаём для неё новый индекс.
                        if (!remap.TryGetValue(original, out int index))
                        {
                            // Следующий индекс равен текущему количеству вершин.
                            index = faceVertices.Count;
                            // Запоминаем соответствие старого индекса новому.
                            remap.Add(original, index);
                            // Копируем координаты вершины.
                            faceVertices.Add(vertices[original]);
                            // Копируем её UV. Если в меше UV отсутствуют, используем нулевые координаты.
                            faceUV.Add(sourceUV.Length == source.Length ? sourceUV[original] : Vector2.zero);
                        }

                        // Добавляем новый индекс в последовательность треугольников.
                        triangles.Add(index);
                    }

                    // Создаём и добавляем в шаблон подготовленную группу.
                    template.faces.Add(new Face
                    {
                        // Сохраняем направление и материал группы.
                        direction = Directions[side],
                        material = material,
                        // Преобразуем списки вершин и UV в массивы.
                        vertices = faceVertices.ToArray(),
                        uv = faceUV.ToArray(),
                        // Преобразуем индексы треугольников в массив.
                        triangles = triangles.ToArray()
                    });
                }
            }
        }

        // Начальное решение о закрытии соседей зависит от материалов.
        template.occludes = opaque;
        // Проверяем площади всех шести внешних сторон.
        for (int side = 1; side < coveredArea.Length; side++)
            template.occludes &= Mathf.Abs(coveredArea[side] - 1f) < 0.001f;// Для закрытия соседей каждая сторона должна иметь площадь примерно 1 квадратный блок.

        // Возвращаем подготовленные данные вызывающему методу.
        return template;
    }

    // Нулевая группа содержит внутренние/наклонные поверхности, которые всегда видны.
    // Общий массив направлений групп, используемый всеми шаблонами.
    private static readonly Vector3Int[] Directions =
    {
        // Группы 0, 1, 2 обозначают внутренние поверхности, правую и левую стороны.
        Vector3Int.zero, Vector3Int.right, Vector3Int.left,
        // Группы 3–6 обозначают верх, низ, переднюю и заднюю стороны.
        Vector3Int.up, Vector3Int.down, Vector3Int.forward, Vector3Int.back
    };

    // Определяем сторону блока по трём вершинам треугольника.
    private static int FindSide(Vector3 a, Vector3 b, Vector3 c)
    {
        // Проверяем шесть внешних плоскостей блока.
        for (int side = 1; side < Directions.Length; side++)
        {
            // Берём нормаль проверяемой плоскости.
            Vector3 normal = Directions[side];
            // Проверяем, лежит ли первая вершина в плоскости на расстоянии 0.5 от центра.
            if (Mathf.Abs(Vector3.Dot(a, normal) - 0.5f) < 0.001f &&
                // Вторая вершина должна лежать в той же плоскости.
                Mathf.Abs(Vector3.Dot(b, normal) - 0.5f) < 0.001f &&
                // Третья вершина также должна лежать в ней. Допуск учитывает погрешность float.
                Mathf.Abs(Vector3.Dot(c, normal) - 0.5f) < 0.001f)
                // Возвращаем номер найденной внешней стороны.
                return side;
        }
        // Если внешняя сторона не найдена, относим треугольник к внутренней группе.
        return 0;
    }

    // При загрузке ресурса очищаем подготовленные данные, чтобы прочитать актуальные меши.
    private void OnEnable() { templates.Clear(); }
    // При изменении каталога в редакторе также очищаем кэш.
    private void OnValidate() { templates.Clear(); }
}