using UnityEngine;

[CreateAssetMenu(fileName = "Items", menuName = "Item/Item Data")]
public class ItemsData : ScriptableObject
{
    [System.Serializable]
    public enum EventType
    {
        Item,
        Dialoge
    }
    public EventType _eventType;

    public string _name;
    public string _description;
    public Sprite _sprite;
}