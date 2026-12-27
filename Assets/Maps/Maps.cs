using UnityEngine;

[CreateAssetMenu(fileName = "MapData", menuName = "Map/Map Data")]
public class AquariumMapData : ScriptableObject
{
    public Texture2D mapReference;
    public Texture2D heightReference;

    [System.Serializable]
    public class SpecialMoves
    {
        [System.Serializable]
        public enum Pose { Left, Right, Front, Back }
        public Pose _pose;
        public int _toPos;
    }
    public SpecialMoves[] _specialMoves;

    [System.Serializable]
    public class SpecialEvents
    {
        [System.Serializable]
        public enum Pose { Left, Right, Front, Back }
        public Pose _pose;

        [System.Serializable]
        public enum Event { Machine, BrokenMachine }
        public Event _event;

        public string[] _dialoges;
    }
    public SpecialEvents[] _specialEvents;

    [System.Serializable]
    public class ItemsAssets
    {
        [System.Serializable]
        public enum Pose { Left, Right, Front, Back }
        public Pose _pose;
        public ItemsData _itemsData;
        public Vector2 _position;
     
    }
    public ItemsAssets[] _itemsAssets;
}