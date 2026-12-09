using UnityEngine.UI;
using UnityEngine;

public class HotBarSlot : MonoBehaviour
{
    [Header("Item")]
    public GameObject myGameobject;// Блок в слоте
    public BlockType myBlockType;

    [Header("Icon")]
    public Sprite mySprite;// Картинка этого блока
    [SerializeField] Image itemImage;// Картинка Item внутри слота

    void Awake()
    {
        if (itemImage == null || itemImage.transform == transform)
        {
            Transform item = transform.Find("Item");
            if (item != null && item.TryGetComponent(out Image image))
                itemImage = image;// Картинка лежит внутри ячейки
        }

        TryFindBlockType(out _);
    }

    void Update()
    {
        if (itemImage == null)
            return;

        itemImage.sprite = mySprite;
        itemImage.enabled = mySprite != null;// Пустой слот без картинки
    }

    public bool TryFindBlockType(out BlockType type)
    {
        type = BlockType.Air;

        bool found = myGameobject != null && System.Enum.TryParse(myGameobject.name, true, out type) && System.Enum.IsDefined(typeof(BlockType), type) && type != BlockType.Air;

        myBlockType = found ? type : BlockType.Air;

        return found;
    }

    private void OnValidate()
    {
        TryFindBlockType(out _);
    }
}
