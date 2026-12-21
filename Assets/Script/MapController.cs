using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class MapController : MonoBehaviour
{
    [Header("Scriptable Maps")]
    [SerializeField] private List<AquariumMapData> maps = new List<AquariumMapData>();
    [SerializeField] private int currentMapIndex = 0;
    [SerializeField] private bool loopMaps = true;

    [Header("Target Material (Optional)")]
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private string texturePropertyName = "_MainTex";
    [SerializeField] private string heightPropertyName = "_ParallaxMap"; // Standard: _ParallaxMap | Shader Graph/URP: ajusta según tu shader
    [SerializeField] private string heightStrengthPropertyName = "_Parallax"; // Standard: _Parallax (rango Inspector 0.005 - 0.08)
    [SerializeField] private float maxHeightStrength = 0.08f;

    [Header("Stage Transition Sync (Optional)")]
    [SerializeField] private ExplorationController explorationController;
    [SerializeField] private bool resetViewIndexOnStageChange = false;
    [SerializeField] private UnityEvent<int, AquariumMapData> onStageChanged;

    public event Action<int, AquariumMapData> StageChanged;

    public int CurrentMapIndex => currentMapIndex;

    public AquariumMapData CurrentMap =>
        (maps != null && maps.Count > 0 && currentMapIndex >= 0 && currentMapIndex < maps.Count)
            ? maps[currentMapIndex]
            : null;

    void Start()
    {
        if (maps != null && maps.Count > 0)
        {
            currentMapIndex = Mathf.Clamp(0, 0, maps.Count - 1);
            ApplyMap(maps[currentMapIndex], notify: true);
        }
    }

    public bool CanMoveToNextStage()
    {
        if (maps == null || maps.Count == 0) return false;
        return loopMaps || currentMapIndex + 1 < maps.Count;
    }

    public void MoveToNextStage()
    {
        NextMap();
    }

    public void SetMap(int index)
    {
        if (maps == null || maps.Count == 0) return;

        if (loopMaps)
        {
            currentMapIndex = ((index % maps.Count) + maps.Count) % maps.Count;
        }
        else
        {
            int clamped = Mathf.Clamp(index, 0, maps.Count - 1);
            if (clamped == currentMapIndex) return;
            currentMapIndex = clamped;
        }

        ApplyCurrentMap();
    }

    public void NextMap()
    {
        if (!CanMoveToNextStage()) return;
        SetMap(currentMapIndex + 1);
    }

    public void PreviousMap()
    {
        if (maps == null || maps.Count == 0) return;

        if (!loopMaps && currentMapIndex - 1 < 0) return;
        SetMap(currentMapIndex - 1);
    }

    public void ApplyCurrentMap()
    {
        ApplyMap(CurrentMap, notify: true);
    }

    private void ApplyMap(AquariumMapData map, bool notify)
    {
        if (map == null) return;

        if (targetRenderer != null)
        {
            Material mat = targetRenderer.material;

            string albedoProp = ResolveAlbedoProperty(mat);
            if (!string.IsNullOrEmpty(albedoProp) && map.mapReference != null)
            {
                mat.SetTexture(albedoProp, map.mapReference);
            }

            string heightProp = ResolveHeightProperty(mat);
            if (!string.IsNullOrEmpty(heightProp) && map.heightReference != null)
            {
                mat.SetTexture(heightProp, map.heightReference);
            }

            if (!string.IsNullOrEmpty(heightStrengthPropertyName) && mat.HasProperty(heightStrengthPropertyName))
            {
                mat.SetFloat(heightStrengthPropertyName, maxHeightStrength);
            }
        }

        if (resetViewIndexOnStageChange && explorationController != null)
        {
            explorationController.currentIndex = 0;
        }

        if (notify)
        {
            StageChanged?.Invoke(currentMapIndex, map);
            onStageChanged?.Invoke(currentMapIndex, map);
        }
    }

    private string ResolveAlbedoProperty(Material mat)
    {
        if (!string.IsNullOrEmpty(texturePropertyName) && mat.HasProperty(texturePropertyName))
            return texturePropertyName;
        if (mat.HasProperty("_MainTex")) return "_MainTex";
        if (mat.HasProperty("_BaseMap")) return "_BaseMap";
        return null;
    }

    private string ResolveHeightProperty(Material mat)
    {
        if (!string.IsNullOrEmpty(heightPropertyName) && mat.HasProperty(heightPropertyName))
            return heightPropertyName;
        if (mat.HasProperty("_ParallaxMap")) return "_ParallaxMap";
        if (mat.HasProperty("_HeightMap")) return "_HeightMap";
        return null;
    }
}