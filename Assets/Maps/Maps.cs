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
        public enum Pose
        {
            Left,
            Right,
            Front,
            Back
        }
        public Pose _pose;
        public int _toPos;
    }
    public SpecialMoves[] _specialMoves;
}