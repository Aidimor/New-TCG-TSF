using System;
using System.Collections;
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

    private sealed class SpawnedItemEntry
    {
        public AquariumMapData map;
        public AquariumMapData.ItemsAssets data;
        public GameObject instance;
        public Coroutine showCoroutine;
        public int showRequestVersion;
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

    [Header("Item Pool (Pre-Instantiated)")]
    [SerializeField] private Transform itemsParent;
    [SerializeField] private GameObject defaultItemPrefab;
    [SerializeField] private float itemZOffset = 0f;
    [SerializeField, Min(0f)] private float itemAppearDelay = 1f;
    [SerializeField] private bool markObtainedOnClick = true;

    public event Action<int, AquariumMapData> StageChanged;
    public event Action<string, AquariumMapData.ItemsAssets> ItemCollected;

    public IReadOnlyList<AquariumMapData> Maps => maps;
    public int CurrentMapIndex => currentMapIndex;

    public AquariumMapData CurrentMap =>
        (maps != null && maps.Count > 0 && currentMapIndex >= 0 && currentMapIndex < maps.Count)
            ? maps[currentMapIndex]
            : null;

    private readonly Dictionary<int, Vector2Int> minimapCoords = new Dictionary<int, Vector2Int>();
    private readonly List<GameObject> spawnedSquares = new List<GameObject>();
    private readonly List<SpawnedItemEntry> itemPool = new List<SpawnedItemEntry>();
    private readonly HashSet<AquariumMapData.ItemsAssets> obtainedItems = new HashSet<AquariumMapData.ItemsAssets>();
    private Image cleanTemplate;
    private Vector2 startImageBasePos;
    private Vector2 targetStartImagePos;
    private float targetAngleZ;
    private Quaternion targetRotatorRotation = Quaternion.identity;
    private int lastLoggedViewIdx = -1;
    private int lastSeenViewIdx = -1;
    private bool minimapBuilt = false;

    private Coroutine machineTransitionCoroutine;
    private int machineRequestVersion;
    private bool machinePendingState;

    private Coroutine brokenMachineTransitionCoroutine;
    private int brokenMachineRequestVersion;
    private bool brokenMachinePendingState;

    [Header("Machines Appear & Hide Delay (Seconds)")]
    [SerializeField, Min(0f)] private float machineAppearDelay = 1f;
    [SerializeField, Min(0f)] private float brokenMachineAppearDelay = 1f;

    public GameObject _machineObject;
    [SerializeField] private GameObject _brokenMachineObject;

    public GameObject _itemParticleObejct;

    void Start()
    {
        if (maps != null && maps.Count > 0)
        {
            currentMapIndex = Mathf.Clamp(currentMapIndex, 0, maps.Count - 1);

            PreInstantiateAllItems();

            if (buildMinimapOnStart)
                BuildMinimap();

            ApplyMap(maps[currentMapIndex], notify: true, snapImmediate: true);
        }

        SyncViewDependentObjects(force: true);
    }

    void Update()
    {
        if (explorationController != null && explorationController.currentIndex != lastSeenViewIdx)
        {
            SyncViewDependentObjects(force: false);
        }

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

    private void OnDestroy()
    {
        ClearItemPool();
        CancelEventRoutines();
    }

    private void CancelEventRoutines()
    {
        machineRequestVersion++;
        if (machineTransitionCoroutine != null)
        {
            StopCoroutine(machineTransitionCoroutine);
            machineTransitionCoroutine = null;
        }

        brokenMachineRequestVersion++;
        if (brokenMachineTransitionCoroutine != null)
        {
            StopCoroutine(brokenMachineTransitionCoroutine);
            brokenMachineTransitionCoroutine = null;
        }
    }

    private void PreInstantiateAllItems()
    {
        ClearItemPool();

        if (maps == null || defaultItemPrefab == null)
            return;

        Transform parent = itemsParent != null ? itemsParent : transform;

        for (int m = 0; m < maps.Count; m++)
        {
            AquariumMapData map = maps[m];
            if (map == null || map._itemsAssets == null) continue;

            for (int i = 0; i < map._itemsAssets.Length; i++)
            {
                AquariumMapData.ItemsAssets itemData = map._itemsAssets[i];
                if (itemData == null) continue;

                GameObject prefabToSpawn = defaultItemPrefab;
                Vector3 pos = new Vector3(itemData._position.x, itemData._position.y, itemZOffset);
                GameObject instance = Instantiate(prefabToSpawn, pos, Quaternion.identity, parent);

                string itemLabel = itemData._itemsData != null ? itemData._itemsData.name : prefabToSpawn.name;
                instance.name = $"Item_{map.name}_{itemLabel}_{i}";
                instance.SetActive(false);

                SpawnedItemEntry entry = new SpawnedItemEntry
                {
                    map = map,
                    data = itemData,
                    instance = instance
                };

                ItemScript itemScript = instance.GetComponentInChildren<ItemScript>(true);
                if (itemScript != null)
                {
                    itemScript.SetItemData(itemData._itemsData);

                    if (itemData._itemsData == null)
                    {
                        itemScript._eventID = 0;
                        Debug.LogWarning($"[MapController] '{map.name}' elemento {i} tiene _itemsData en null.", this);
                    }
                    else
                    {
                        switch (itemData._itemsData._eventType)
                        {
                            case ItemsData.EventType.Item:
                                itemScript._eventID = 0;
                                break;
                            case ItemsData.EventType.Dialoge:
                                itemScript._eventID = 1;
                                break;
                        }
                    }

                    itemScript.OnItemClicked -= clickedId => HandleItemClicked(clickedId, entry);
                    itemScript.OnItemClicked += clickedId => HandleItemClicked(clickedId, entry);
                }

                itemPool.Add(entry);
            }
        }
    }

    private void ClearItemPool()
    {
        for (int i = 0; i < itemPool.Count; i++)
        {
            SpawnedItemEntry entry = itemPool[i];
            if (entry == null) continue;

            CancelItemShowRoutine(entry);

            if (entry.instance != null)
                Destroy(entry.instance);
        }
        itemPool.Clear();
    }

    public bool IsItemObtained(AquariumMapData.ItemsAssets itemData)
    {
        return itemData != null && obtainedItems.Contains(itemData);
    }

    public void ResetObtainedItems()
    {
        obtainedItems.Clear();
        RefreshItemsFromController();
    }

    public void RefreshItemsFromController()
    {
        AquariumMapData.ItemsAssets.Pose pose = IndexToItemPose(
            explorationController != null ? explorationController.currentIndex : 2
        );
        RefreshItems(pose);
    }

    public void RefreshItems(AquariumMapData.ItemsAssets.Pose pose)
    {
        AquariumMapData activeMap = CurrentMap;

        for (int i = 0; i < itemPool.Count; i++)
        {
            SpawnedItemEntry entry = itemPool[i];
            if (entry == null || entry.instance == null || entry.data == null)
                continue;

            bool shouldShow =
                activeMap != null &&
                entry.map == activeMap &&
                !IsItemObtained(entry.data) &&
                entry.data._pose == pose;

            if (!shouldShow)
            {
                CancelItemShowRoutine(entry);
                if (entry.instance.activeSelf)
                    entry.instance.SetActive(false);
                continue;
            }

            entry.instance.transform.localPosition = new Vector3(
                entry.data._position.x,
                entry.data._position.y,
                itemZOffset
            );

            if (entry.instance.activeSelf)
                continue;

            if (itemAppearDelay <= 0f)
            {
                entry.instance.SetActive(true);
            }
            else if (entry.showCoroutine == null)
            {
                int version = ++entry.showRequestVersion;
                entry.showCoroutine = StartCoroutine(ShowItemAfterDelay(entry, version, itemAppearDelay));
            }
        }
    }

    private IEnumerator ShowItemAfterDelay(SpawnedItemEntry entry, int version, float delay)
    {
        yield return new WaitForSeconds(delay);

        entry.showCoroutine = null;

        if (entry == null || entry.instance == null || entry.data == null)
            yield break;

        if (version != entry.showRequestVersion)
            yield break;

        AquariumMapData.ItemsAssets.Pose currentPose = IndexToItemPose(
            explorationController != null ? explorationController.currentIndex : 2
        );

        bool stillValid =
            CurrentMap == entry.map &&
            !IsItemObtained(entry.data) &&
            entry.data._pose == currentPose;

        if (stillValid)
        {
            entry.instance.transform.localPosition = new Vector3(
                entry.data._position.x,
                entry.data._position.y,
                itemZOffset
            );
            entry.instance.SetActive(true);
        }
    }

    private void CancelItemShowRoutine(SpawnedItemEntry entry)
    {
        entry.showRequestVersion++;
        if (entry.showCoroutine != null)
        {
            StopCoroutine(entry.showCoroutine);
            entry.showCoroutine = null;
        }
    }

    private void HandleItemClicked(string clickedId, SpawnedItemEntry entry)
    {
        if (entry == null || entry.data == null)
            return;

        CancelItemShowRoutine(entry);

        Debug.Log($"[MapController] Collected item '{clickedId}' on map '{entry.map?.name}'.", this);

        if (_itemParticleObejct != null && entry.instance != null)
        {
            Instantiate(_itemParticleObejct, entry.instance.transform.position, Quaternion.identity);
        }

        if (markObtainedOnClick)
        {
            obtainedItems.Add(entry.data);
        }

        if (entry.instance != null && entry.instance.activeSelf)
        {
            entry.instance.SetActive(false);
        }

        ItemCollected?.Invoke(clickedId, entry.data);
    }

    private void SyncViewDependentObjects(bool force)
    {
        int currentIdx = explorationController != null ? explorationController.currentIndex : 2;
        if (!force && currentIdx == lastSeenViewIdx)
            return;

        lastSeenViewIdx = currentIdx;
        RefreshSpecialEventsFromController();
        RefreshItemsFromController();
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

    public void RefreshSpecialEventsFromController()
    {
        if (explorationController == null)
        {
            SetEventObjects(false, false);
            return;
        }

        AquariumMapData.SpecialMoves.Pose pose = IndexToMovePose(explorationController.currentIndex);
        RefreshSpecialEvents(pose);
    }

    public void RefreshSpecialEvents(AquariumMapData.SpecialMoves.Pose pose)
    {
        bool showMachine = false;
        bool showBrokenMachine = false;

        AquariumMapData map = CurrentMap;
        if (map != null && map._specialEvents != null)
        {
            for (int i = 0; i < map._specialEvents.Length; i++)
            {
                AquariumMapData.SpecialEvents ev = map._specialEvents[i];
                if (ev == null) continue;

                if (ConvertEventPose(ev._pose) == pose)
                {
                    if (ev._event == AquariumMapData.SpecialEvents.Event.Machine)
                        showMachine = true;
                    else if (ev._event == AquariumMapData.SpecialEvents.Event.BrokenMachine)
                        showBrokenMachine = true;
                }
            }
        }

        SetEventObjects(showMachine, showBrokenMachine);
    }

    private static AquariumMapData.SpecialMoves.Pose IndexToMovePose(int index)
    {
        return index switch
        {
            0 => AquariumMapData.SpecialMoves.Pose.Back,
            1 => AquariumMapData.SpecialMoves.Pose.Left,
            2 => AquariumMapData.SpecialMoves.Pose.Front,
            3 => AquariumMapData.SpecialMoves.Pose.Right,
            _ => AquariumMapData.SpecialMoves.Pose.Front
        };
    }

    private static AquariumMapData.ItemsAssets.Pose IndexToItemPose(int index)
    {
        return index switch
        {
            0 => AquariumMapData.ItemsAssets.Pose.Back,
            1 => AquariumMapData.ItemsAssets.Pose.Left,
            2 => AquariumMapData.ItemsAssets.Pose.Front,
            3 => AquariumMapData.ItemsAssets.Pose.Right,
            _ => AquariumMapData.ItemsAssets.Pose.Front
        };
    }

    private void SetEventObjects(bool showMachine, bool showBrokenMachine)
    {
        SyncEventObject(
            _machineObject,
            showMachine,
            machineAppearDelay,
            ref machineTransitionCoroutine,
            ref machineRequestVersion,
            ref machinePendingState,
            expectedMachine: true
        );

        SyncEventObject(
            _brokenMachineObject,
            showBrokenMachine,
            brokenMachineAppearDelay,
            ref brokenMachineTransitionCoroutine,
            ref brokenMachineRequestVersion,
            ref brokenMachinePendingState,
            expectedMachine: false
        );
    }

    private void SyncEventObject(
        GameObject target,
        bool shouldShow,
        float transitionDelay,
        ref Coroutine routine,
        ref int requestVersion,
        ref bool pendingState,
        bool expectedMachine)
    {
        if (target == null)
            return;

        if (routine != null)
        {
            if (pendingState == shouldShow)
                return;

            StopCoroutine(routine);
            routine = null;
        }
        else if (target.activeSelf == shouldShow)
        {
            return;
        }

        if (transitionDelay <= 0f)
        {
            requestVersion++;
            target.SetActive(shouldShow);
            return;
        }

        pendingState = shouldShow;
        int version = ++requestVersion;
        routine = StartCoroutine(SetEventObjectAfterDelay(target, shouldShow, version, expectedMachine, transitionDelay));
    }

    private IEnumerator SetEventObjectAfterDelay(
        GameObject target,
        bool desiredState,
        int version,
        bool expectedMachine,
        float delay)
    {
        yield return new WaitForSeconds(delay);

        if (expectedMachine)
            machineTransitionCoroutine = null;
        else
            brokenMachineTransitionCoroutine = null;

        if (target == null)
            yield break;

        int currentVersion = expectedMachine ? machineRequestVersion : brokenMachineRequestVersion;
        if (version != currentVersion)
            yield break;

        AquariumMapData.SpecialMoves.Pose currentPose = IndexToMovePose(
            explorationController != null ? explorationController.currentIndex : 2
        );

        bool eventActiveInView = false;
        AquariumMapData map = CurrentMap;
        if (map != null && map._specialEvents != null)
        {
            for (int i = 0; i < map._specialEvents.Length; i++)
            {
                AquariumMapData.SpecialEvents ev = map._specialEvents[i];
                if (ev == null) continue;

                if (ConvertEventPose(ev._pose) == currentPose)
                {
                    if (expectedMachine && ev._event == AquariumMapData.SpecialEvents.Event.Machine)
                    {
                        eventActiveInView = true;
                        break;
                    }

                    if (!expectedMachine && ev._event == AquariumMapData.SpecialEvents.Event.BrokenMachine)
                    {
                        eventActiveInView = true;
                        break;
                    }
                }
            }
        }

        if (eventActiveInView == desiredState && target.activeSelf != desiredState)
            target.SetActive(desiredState);
    }

    private static AquariumMapData.SpecialMoves.Pose ConvertEventPose(AquariumMapData.SpecialEvents.Pose pose)
    {
        return pose switch
        {
            AquariumMapData.SpecialEvents.Pose.Left => AquariumMapData.SpecialMoves.Pose.Left,
            AquariumMapData.SpecialEvents.Pose.Right => AquariumMapData.SpecialMoves.Pose.Right,
            AquariumMapData.SpecialEvents.Pose.Front => AquariumMapData.SpecialMoves.Pose.Front,
            AquariumMapData.SpecialEvents.Pose.Back => AquariumMapData.SpecialMoves.Pose.Back,
            _ => AquariumMapData.SpecialMoves.Pose.Front
        };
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
        SyncViewDependentObjects(force: true);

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