using GOAP;
using UnityEngine;

public class TestItem : ItemBase
{
    [Header("Item Config")]
    [SerializeField] private Sprite _itemSprite;

    public override string ItemName => "TestItem";
    public override Sprite ItemSprite => _itemSprite;

    public override void OnDrop(GoapAgent agent)
    {
        gameObject.transform.SetParent(null);
        gameObject.transform.position = agent.BotController.transform.position;
        agent.GetPlayer().RemoveItem(this);
        Debug.Log($"{ItemName} dropped by {agent.name}");
    }

    public override void OnPickedUp(GoapAgent agent)
    {
        Debug.Log($"{ItemName} picked up by {agent.name}");
        agent.GetPlayer().AddItem(this);
        gameObject.transform.SetParent(agent.ItemHoldTransform);
        gameObject.transform.localPosition = Vector3.zero;
    }
}