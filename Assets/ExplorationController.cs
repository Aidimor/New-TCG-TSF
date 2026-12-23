using System.Collections;
using UnityEngine;

public class ExplorationController : MonoBehaviour
{
    [Header("Referencia al Plane")]
    [SerializeField] private Renderer targetPlaneRenderer;
    [SerializeField] private string texturePropertyName = "_MainTex"; // "_MainTex" en Standard, "_BaseMap" en URP

    [Header("4 Offsets para el Atlas 2x2 (0°, 90°, 180°, 270°)")]
    [SerializeField]
    private Vector2[] viewOffsets = new Vector2[4]
    {
        new Vector2(0f, 0.5f),    // 0: BACK
        new Vector2(0.5f, 0.5f),  // 1: LEFT
        new Vector2(0f, 0f),      // 2: FRONT
        new Vector2(0.5f, 0f)     // 3: RIGHT
    };

    private Material targetMaterial;
    public int currentIndex = 2; // 0: BACK, 1: LEFT, 2: FRONT, 3: RIGHT

    public Animator _shineAnimator;
    public ParticleSystem[] _nextParticle;
    public GameObject _stage;

    [Header("Exploración con Mouse (Stage Parent)")]
    [SerializeField] private bool isExploring = false;
    [SerializeField] private Transform stageParent;
    [SerializeField] private float moveSmoothSpeed = 8f;
    [SerializeField] private float rotateSmoothSpeed = 8f;

    [Header("Clamps de Posición (Local)")]
    [SerializeField] private Vector2 positionClampX = new Vector2(-1.5f, 1.5f);
    [SerializeField] private Vector2 positionClampY = new Vector2(-0.8f, 0.8f);

    [Header("Clamps de Rotación (Grados Locales)")]
    [SerializeField] private Vector2 rotationClampX = new Vector2(-4f, 4f);
    [SerializeField] private Vector2 rotationClampY = new Vector2(-6f, 6f);
    [SerializeField] private bool invertMouseX = false;
    [SerializeField] private bool invertMouseY = true;

    private Vector3 stageBaseLocalPosition;
    private Quaternion stageBaseLocalRotation;
    private bool isTransitioningView = false;
    private bool isMovingStage = false;

    public Animator _cameraAnimator;
    public MapController _scriptMap;

    [Header("Datos de Mapas (para _specialMoves)")]
    [SerializeField] private AquariumMapData[] mapsData;

    [Header("Nombre del método en MapController")]
    [SerializeField]
    private string[] mapJumpMethodCandidates = new string[]
    {
        "GoToMap",
        "LoadMap",
        "SetMap",
        "SelectMap",
        "ChangeMap"
    };
    [SerializeField] private string mapJumpMethodName = "GoToMap";
    [SerializeField] private bool resetViewIndexOnStageChange = false;

    void Start()
    {
        if (targetPlaneRenderer == null)
            targetPlaneRenderer = GetComponent<Renderer>();

        if (stageParent == null && _stage != null && _stage.transform.parent != null)
            stageParent = _stage.transform.parent;

        if (stageParent != null)
        {
            stageBaseLocalPosition = stageParent.localPosition;
            stageBaseLocalRotation = stageParent.localRotation;
        }

        if (targetPlaneRenderer != null)
        {
            targetMaterial = targetPlaneRenderer.material;
            ResolveTextureProperty();
            ApplyOffset();
        }
    }

    void Update()
    {
        if (!isTransitioningView && !isMovingStage)
        {
            if (Input.GetKeyDown(KeyCode.RightArrow))
                NextView();
            else if (Input.GetKeyDown(KeyCode.LeftArrow))
                PreviousView();
        }

        UpdateExplorationLook();
    }

    public void SetExplorationMode(bool active)
    {
        isExploring = active;
    }

    private void UpdateExplorationLook()
    {
        if (stageParent == null) return;

        Vector3 targetPosition = stageBaseLocalPosition;
        Quaternion targetRotation = stageBaseLocalRotation;

        if (isExploring)
        {
            float nx = Mathf.Clamp01(Input.mousePosition.x / Mathf.Max(1f, Screen.width)) * 2f - 1f;
            float ny = Mathf.Clamp01(Input.mousePosition.y / Mathf.Max(1f, Screen.height)) * 2f - 1f;

            float dirX = invertMouseX ? -nx : nx;
            float dirY = invertMouseY ? -ny : ny;

            float offsetX = MapSignedToRange(dirX, positionClampX);
            float offsetY = MapSignedToRange(dirY, positionClampY);

            targetPosition = stageBaseLocalPosition + new Vector3(offsetX, offsetY, 0f);

            float pitchX = MapSignedToRange(dirY, rotationClampX);
            float yawY = MapSignedToRange(-dirX, rotationClampY);

            targetRotation = stageBaseLocalRotation * Quaternion.Euler(pitchX, yawY, 0f);
        }

        stageParent.localPosition = Vector3.Lerp(stageParent.localPosition, targetPosition, Time.deltaTime * moveSmoothSpeed);
        stageParent.localRotation = Quaternion.Slerp(stageParent.localRotation, targetRotation, Time.deltaTime * rotateSmoothSpeed);
    }

    private float MapSignedToRange(float signedValue, Vector2 range)
    {
        float t = Mathf.Clamp01((signedValue + 1f) * 0.5f);
        float value = Mathf.Lerp(range.x, range.y, t);
        return Mathf.Clamp(value, Mathf.Min(range.x, range.y), Mathf.Max(range.x, range.y));
    }

    public void NextView()
    {
        if (viewOffsets == null || viewOffsets.Length == 0) return;
        currentIndex = (currentIndex + 1) % viewOffsets.Length;
        StartCoroutine(ChangeNumerator(0));
    }

    public void PreviousView()
    {
        if (viewOffsets == null || viewOffsets.Length == 0) return;
        currentIndex = (currentIndex - 1 + viewOffsets.Length) % viewOffsets.Length;
        StartCoroutine(ChangeNumerator(1));
    }

    private void ResolveTextureProperty()
    {
        if (targetMaterial == null) return;
        if (targetMaterial.HasProperty(texturePropertyName)) return;

        if (targetMaterial.HasProperty("_MainTex"))
            texturePropertyName = "_MainTex";
        else if (targetMaterial.HasProperty("_BaseMap"))
            texturePropertyName = "_BaseMap";
    }

    private void ApplyOffset()
    {
        if (targetMaterial != null && viewOffsets != null && viewOffsets.Length > 0)
        {
            int clamped = Mathf.Clamp(currentIndex, 0, viewOffsets.Length - 1);
            if (targetMaterial.HasProperty(texturePropertyName))
                targetMaterial.SetTextureOffset(texturePropertyName, viewOffsets[clamped]);
        }
    }

    public IEnumerator ChangeNumerator(int ID)
    {
        isTransitioningView = true;

        Animator anim = _stage != null ? _stage.GetComponent<Animator>() : null;
        if (_shineAnimator != null)
            _shineAnimator.SetBool("ShineIn", true);

        if (_nextParticle != null && ID >= 0 && ID < _nextParticle.Length && _nextParticle[ID] != null)
            _nextParticle[ID].Play();

        if (anim != null)
        {
            if (ID == 1) anim.SetTrigger("Left");
            else if (ID == 0) anim.SetTrigger("Right");
        }

        yield return new WaitForSeconds(0.5f);
        ApplyOffset();
        yield return new WaitForSeconds(0.2f);

        if (_shineAnimator != null)
            _shineAnimator.SetBool("ShineIn", false);

        isTransitioningView = false;
    }

    private AquariumMapData.SpecialMoves.Pose GetCurrentPose()
    {
        return currentIndex switch
        {
            0 => AquariumMapData.SpecialMoves.Pose.Back,
            1 => AquariumMapData.SpecialMoves.Pose.Left,
            2 => AquariumMapData.SpecialMoves.Pose.Front,
            3 => AquariumMapData.SpecialMoves.Pose.Right,
            _ => AquariumMapData.SpecialMoves.Pose.Front
        };
    }

    public void NextStage()
    {
        Debug.Log($"[NextStage] busy={isMovingStage} map={_scriptMap} idx={_scriptMap?.CurrentMapIndex} pose={GetCurrentPose()}");
        if (isMovingStage || _scriptMap == null) return;

        if (mapsData == null || mapsData.Length == 0)
        {
            Debug.LogWarning("[NextStage] mapsData está vacío en ExplorationController.");
            return;
        }

        int mapIdx = _scriptMap.CurrentMapIndex;
        if (mapIdx < 0 || mapIdx >= mapsData.Length)
        {
            Debug.LogWarning($"[NextStage] mapIdx {mapIdx} fuera de rango (Length={mapsData.Length}).");
            return;
        }

        AquariumMapData data = mapsData[mapIdx];
        if (data == null || data._specialMoves == null)
        {
            Debug.LogWarning($"[NextStage] mapsData[{mapIdx}] o _specialMoves es null.");
            return;
        }

        AquariumMapData.SpecialMoves.Pose pose = GetCurrentPose();

        for (int i = 0; i < data._specialMoves.Length; i++)
        {
            var move = data._specialMoves[i];
            if (move != null && move._pose == pose)
            {
                Debug.Log($"[NextStage] Match -> _toPos={move._toPos}");
                StartCoroutine(ForwardNumerator(move._toPos));
                return;
            }
        }

        Debug.LogWarning($"[NextStage] Sin match para pose={pose} en {data.name}.");
    }

    public IEnumerator ForwardNumerator(int targetPos)
    {
        isMovingStage = true;

        if (_nextParticle != null && _nextParticle.Length > 2 && _nextParticle[2] != null)
            _nextParticle[2].Play();

        if (_shineAnimator != null)
            _shineAnimator.SetBool("ShineIn", true);

        if (_cameraAnimator != null)
            _cameraAnimator.SetTrigger("CameraIn");

        yield return new WaitForSeconds(1f);

        bool jumped = JumpMapControllerTo(targetPos);
        if (!jumped)
        {
            Debug.LogWarning($"[ForwardNumerator] No se encontró método de salto en MapController para targetPos={targetPos}. Revisa el nombre en MapJumpMethodName.");
        }

        if (resetViewIndexOnStageChange)
        {
            currentIndex = 2;
            ApplyOffset();
        }

        yield return new WaitForSeconds(0.2f);

        if (_shineAnimator != null)
            _shineAnimator.SetBool("ShineIn", false);

        isMovingStage = false;
    }

    private bool JumpMapControllerTo(int targetPos)
    {
        if (_scriptMap == null) return false;

        var type = _scriptMap.GetType();
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;

        // 1) Intenta el método configurado en el Inspector
        if (!string.IsNullOrEmpty(mapJumpMethodName))
        {
            var method = type.GetMethod(mapJumpMethodName, flags, null, new[] { typeof(int) }, null);
            if (method != null)
            {
                method.Invoke(_scriptMap, new object[] { targetPos });
                return true;
            }
        }

        // 2) Respaldo automático por nombres comunes
        if (mapJumpMethodCandidates != null)
        {
            for (int i = 0; i < mapJumpMethodCandidates.Length; i++)
            {
                string candidate = mapJumpMethodCandidates[i];
                if (string.IsNullOrEmpty(candidate)) continue;

                var method = type.GetMethod(candidate, flags, null, new[] { typeof(int) }, null);
                if (method != null)
                {
                    mapJumpMethodName = candidate;
                    method.Invoke(_scriptMap, new object[] { targetPos });
                    return true;
                }
            }
        }

        // 3) Último recurso: si solo existe CurrentMapIndex como propiedad/campo escribible
        var prop = type.GetProperty("CurrentMapIndex", flags);
        if (prop != null && prop.CanWrite)
        {
            prop.SetValue(_scriptMap, targetPos);
            return true;
        }

        var field = type.GetField("CurrentMapIndex", flags);
        if (field != null)
        {
            field.SetValue(_scriptMap, targetPos);
            return true;
        }

        return false;
    }
}