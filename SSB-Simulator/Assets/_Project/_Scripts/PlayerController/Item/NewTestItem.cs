using UnityEngine;

public class NewTestItem : ItemBase
{
    [Header("Item Config")]
    [SerializeField] private string itemName;
    [SerializeField] private ItemType itemType;
    [SerializeField] private Sprite itemSprite;

    protected override void Awake()
    {
        base.Awake();
    }

    public override string ItemName => itemName;

    public override Sprite ItemSprite => itemSprite;

    public override ItemType Type => itemType;
}