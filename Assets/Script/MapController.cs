using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class MapController : MonoBehaviour
{
    [Serializable]
    public class MinimapAssets
    {
        public Image _player;
        public Image _startImage;
        public RectTransform _rotator;
        public List<Image> _mapSquare = new List<Image>();
        public List<int> _idMap = new List<int>();
        public Vector2 _spacing = new Vector2(250f, 250f);
    }

    [Header("Minimap")]
    public MinimapAssets _miniMapAssets = new MinimapAssets();
    [SerializeField] private bool buildMinimapOnStart = true;
    [SerializeField] private float moveLerpSpeed = 12f;
    [SerializeField] private float rotateSlerpSpeed = 12f;
    [SerializeField] private float rotateSpeedDegPerSec = 540f;
    [SerializeField] private bool invertMoveOffset = true;

    [Header("Rotator Debug")]
    [SerializeField] private bool lockRotationInPlay = true;
    [SerializeField] private bool logRotationChanges = true;

    [Header("Ángulos por Vista (0:Back, 1:Left, 2:Front, 3:Right)")]
    [SerializeField]
    private float[] viewAnglesZ = new float[4]
    {
        180f, // 0: Back
        90f,  // 1: Left
        0f,   // 2: Front
        -90f  // 3: Right
    };

    [Header("Scriptable Maps")]
    [SerializeField] private List<AquariumMapData> maps = new List<AquariumMapData>();
    [SerializeField] private int currentMapIndex = 0;
    [SerializeField] private bool loopMaps = true;

    [Header("Target Material (Optional)")]
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private string texturePropertyName = "_MainTex";
    [SerializeField] private string heightPropertyName = "_ParallaxMap";
    [SerializeField] private string heightStrengthPropertyName = "_Parallax";
    [SerializeField] private float maxHeightStrength = 0.08f;

    [Header("Stage Transition Sync (Optional)")]
    [SerializeField] private ExplorationController explorationController;
    [SerializeField] private bool resetViewIndexOnStageChange = false;
    [SerializeField] private UnityEvent<int, AquariumMapData> onStageChanged;

    public event Action<int, AquariumMapData> StageChanged;

    public IReadOnlyList<AquariumMapData> Maps => maps;
    public int CurrentMapIndex => currentMapIndex;

    public AquariumMapData CurrentMap =>
        (maps != null && maps.Count > 0 && currentMapIndex >= 0 && currentMapIndex < maps.Count)
            ? maps[currentMapIndex]
            : null;

    private readonly Dictionary<int, Vector2Int> minimapCoords = new Dictionary<int, Vector2Int>();
    private readonly List<GameObject> spawnedSquares = new List<GameObject>();
    private Image cleanTemplate;
    private Vector2 startImageBasePos;
    private Vector2 targetStartImagePos;
    private float targetAngleZ;
    private Quaternion targetRotatorRotation = Quaternion.identity;
    private int lastLoggedViewIdx = -1;
    private bool minimapBuilt = false;

    void Start()
    {
        if (maps != null && maps.Count > 0)
        {
            currentMapIndex = Mathf.Clamp(currentMapIndex, 0, maps.Count - 1);

            if (buildMinimapOnStart)
                BuildMinimap();

            ApplyMap(maps[currentMapIndex], notify: true, snapImmediate: true);
        }
    }

    void Update()
    {
        if (!minimapBuilt || _miniMapAssets == null || _miniMapAssets._startImage == null)
            return;

        RectTransform startRt = _miniMapAssets._startImage.rectTransform;
        float moveT = 1f - Mathf.Exp(-moveLerpSpeed * Time.deltaTime);
        startRt.anchoredPosition = Vector2.Lerp(startRt.anchoredPosition, targetStartImagePos, moveT);

        if (!lockRotationInPlay || _miniMapAssets._rotator == null)
            return;

        UpdateTargetRotationFromView();

        RectTransform rotatorRt = _miniMapAssets._rotator;
        float rotT = Mathf.Clamp01(rotateSlerpSpeed * Time.deltaTime);
        Quaternion currentZOnly = Quaternion.Euler(0f, 0f, rotatorRt.localEulerAngles.z);
        Quaternion targetZOnly = Quaternion.Euler(0f, 0f, targetAngleZ);
        Quaternion slerped = Quaternion.Slerp(currentZOnly, targetZOnly, rotT);
        Quaternion finalZOnly = Quaternion.RotateTowards(slerped, targetZOnly, rotateSpeedDegPerSec * Time.deltaTime);

        rotatorRt.localRotation = Quaternion.Euler(0f, 0f, finalZOnly.eulerAngles.z);
    }

    private void UpdateTargetRotationFromView()
    {
        if (explorationController == null || viewAnglesZ == null || viewAnglesZ.Length == 0)
            return;

        int rawIdx = explorationController.currentIndex;
        int idx = ((rawIdx % viewAnglesZ.Length) + viewAnglesZ.Length) % viewAnglesZ.Length;
        targetAngleZ = viewAnglesZ[idx];
        targetRotatorRotation = Quaternion.Euler(0f, 0f, targetAngleZ);

        if (logRotationChanges && idx != lastLoggedViewIdx)
        {
            lastLoggedViewIdx = idx;
            Debug.Log($"[MapController] rawIndex={rawIdx} -> viewIdx={idx} -> targetAngleZ={targetAngleZ}");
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
        ApplyMap(CurrentMap, notify: true, snapImmediate: false);
    }

    public void BuildMinimap()
    {
        if (maps == null || maps.Count == 0 || _miniMapAssets == null || _miniMapAssets._startImage == null)
            return;

        ClearGeneratedMinimap();
        ComputeMinimapCoords();

        RectTransform startRt = _miniMapAssets._startImage.rectTransform;
        startImageBasePos = startRt.anchoredPosition;
        Vector2 startSize = startRt.sizeDelta;
        Vector2 spacing = _miniMapAssets._spacing;

        _miniMapAssets._startImage.gameObject.SetActive(true);
        EnsureCleanTemplate(startRt);

        for (int i = 0; i < maps.Count; i++)
        {
            AquariumMapData map = maps[i];
            if (map == null) continue;

            Vector2Int coord = minimapCoords.TryGetValue(i, out Vector2Int c) ? c : new Vector2Int(i, 0);
            Vector2 relPos = new Vector2(coord.x * spacing.x, coord.y * spacing.y);

            Image square;
            if (i == 0)
            {
                square = _miniMapAssets._startImage;
            }
            else
            {
                square = Instantiate(cleanTemplate, startRt);
                square.name = $"Minimap_{i}_{map.name}";
                square.gameObject.SetActive(true);

                RectTransform squareRt = square.rectTransform;
                squareRt.anchorMin = startRt.anchorMin;
                squareRt.anchorMax = startRt.anchorMax;
                squareRt.pivot = startRt.pivot;
                squareRt.sizeDelta = startSize;
                squareRt.localScale = Vector3.one;
                squareRt.localRotation = Quaternion.identity;
                squareRt.anchoredPosition = relPos;

                spawnedSquares.Add(square.gameObject);
            }

            _miniMapAssets._mapSquare.Add(square);
            _miniMapAssets._idMap.Add(i);
        }

        minimapBuilt = true;
        UpdateTargetRotationFromView();
        if (_miniMapAssets._rotator != null && lockRotationInPlay)
            _miniMapAssets._rotator.localRotation = Quaternion.Euler(0f, 0f, targetAngleZ);

        UpdateMinimapOffset(currentMapIndex, snapImmediate: true);
    }

    private void EnsureCleanTemplate(RectTransform startRt)
    {
        if (cleanTemplate != null) return;

        Transform templateParent = startRt.parent != null ? startRt.parent : startRt;
        Image copy = Instantiate(_miniMapAssets._startImage, templateParent);
        copy.name = "_MinimapTemplate_Hidden";
        for (int i = copy.transform.childCount - 1; i >= 0; i--)
        {
            Destroy(copy.transform.GetChild(i).gameObject);
        }
        copy.gameObject.SetActive(false);
        cleanTemplate = copy;
    }

    private void ClearGeneratedMinimap()
    {
        for (int i = 0; i < spawnedSquares.Count; i++)
        {
            if (spawnedSquares[i] != null)
                Destroy(spawnedSquares[i]);
        }
        spawnedSquares.Clear();

        _miniMapAssets._mapSquare.Clear();
        _miniMapAssets._idMap.Clear();
        minimapCoords.Clear();
        minimapBuilt = false;
    }

    private void ComputeMinimapCoords()
    {
        minimapCoords[0] = Vector2Int.zero;

        Queue<int> queue = new Queue<int>();
        queue.Enqueue(0);

        while (queue.Count > 0)
        {
            int idx = queue.Dequeue();
            AquariumMapData map = maps[idx];
            if (map == null || map._specialMoves == null) continue;

            Vector2Int baseCoord = minimapCoords[idx];

            for (int i = 0; i < map._specialMoves.Length; i++)
            {
                AquariumMapData.SpecialMoves move = map._specialMoves[i];
                if (move == null) continue;

                int targetIdx = move._toPos;
                if (targetIdx < 0 || targetIdx >= maps.Count) continue;
                if (minimapCoords.ContainsKey(targetIdx)) continue;

                Vector2Int step = PoseToGridStep(move._pose);
                minimapCoords[targetIdx] = baseCoord + step;
                queue.Enqueue(targetIdx);
            }
        }
    }

    private Vector2Int PoseToGridStep(AquariumMapData.SpecialMoves.Pose pose)
    {
        return pose switch
        {
            AquariumMapData.SpecialMoves.Pose.Front => new Vector2Int(0, 1),
            AquariumMapData.SpecialMoves.Pose.Back => new Vector2Int(0, -1),
            AquariumMapData.SpecialMoves.Pose.Right => new Vector2Int(1, 0),
            AquariumMapData.SpecialMoves.Pose.Left => new Vector2Int(-1, 0),
            _ => Vector2Int.zero
        };
    }

    public void UpdateMinimapOffset(int index, bool snapImmediate = false)
    {
        if (!minimapBuilt || _miniMapAssets == null || _miniMapAssets._startImage == null)
            return;

        Vector2 spacing = _miniMapAssets._spacing;
        Vector2Int currentCoord = minimapCoords.TryGetValue(index, out Vector2Int cc) ? cc : new Vector2Int(index, 0);
        Vector2 deltaPos = new Vector2(currentCoord.x * spacing.x, currentCoord.y * spacing.y);

        targetStartImagePos = invertMoveOffset
            ? startImageBasePos - deltaPos
            : startImageBasePos + deltaPos;

        RectTransform startRt = _miniMapAssets._startImage.rectTransform;
        if (snapImmediate)
            startRt.anchoredPosition = targetStartImagePos;

        if (_miniMapAssets._player != null)
            _miniMapAssets._player.rectTransform.SetAsLastSibling();
    }

    private void ApplyMap(AquariumMapData map, bool notify, bool snapImmediate = false)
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
            explorationController.currentIndex = 2; // FRONT
        }

        UpdateMinimapOffset(currentMapIndex, snapImmediate);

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