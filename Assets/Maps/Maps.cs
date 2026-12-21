using UnityEngine;

[CreateAssetMenu(fileName = "MapData", menuName = "Map/Map Data")]
public class AquariumMapData : ScriptableObject
{
    public Texture2D mapReference;
    public Texture2D heightReference;
}