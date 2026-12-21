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
        new Vector2(0f, 0.5f),    // 0: Arriba-Izquierda (FRONT / 0°)
        new Vector2(0.5f, 0.5f),  // 1: Arriba-Derecha (RIGHT / 90°)
        new Vector2(0f, 0f),      // 2: Abajo-Izquierda (BACK / 180°)
        new Vector2(0.5f, 0f)     // 3: Abajo-Derecha (LEFT / 270°)
    };

    private Material targetMaterial;
    public int currentIndex = 0;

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
    [SerializeField] private Vector2 rotationClampX = new Vector2(-4f, 4f); // Pitch (arriba/abajo)
    [SerializeField] private Vector2 rotationClampY = new Vector2(-6f, 6f); // Yaw (izq/der)
    [SerializeField] private bool invertMouseX = false;
    [SerializeField] private bool invertMouseY = true; // true = mover mouse arriba inclina hacia arriba en vista de cámara

    private Vector3 stageBaseLocalPosition;
    private Quaternion stageBaseLocalRotation;
    private bool isTransitioningView = false;

    public Animator _cameraAnimator;

    public MapController _scriptMap;

    void Start()
    {
        if (targetPlaneRenderer == null)
        {
            targetPlaneRenderer = GetComponent<Renderer>();
        }

        if (stageParent == null && _stage != null && _stage.transform.parent != null)
        {
            stageParent = _stage.transform.parent;
        }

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
        if (!isTransitioningView)
        {
            if (Input.GetKeyDown(KeyCode.RightArrow))
            {
                NextView();
            }
            else if (Input.GetKeyDown(KeyCode.LeftArrow))
            {
                PreviousView();
            }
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
            // Normaliza la posición del mouse de [0, 1] a [-1, 1]
            float nx = Mathf.Clamp01(Input.mousePosition.x / Mathf.Max(1f, Screen.width)) * 2f - 1f;
            float ny = Mathf.Clamp01(Input.mousePosition.y / Mathf.Max(1f, Screen.height)) * 2f - 1f;

            float dirX = invertMouseX ? -nx : nx;
            float dirY = invertMouseY ? -ny : ny;

            float offsetX = Mathf.Clamp(dirX * Mathf.Max(Mathf.Abs(positionClampX.x), Mathf.Abs(positionClampX.y)), positionClampX.x, positionClampX.y);
            float offsetY = Mathf.Clamp(dirY * Mathf.Max(Mathf.Abs(positionClampY.x), Mathf.Abs(positionClampY.y)), positionClampY.x, positionClampY.y);

            // Si los límites asimétricos importan (ej. -2 a 0.5), mapeamos directo desde [-1, 1] al rango
            offsetX = MapSignedToRange(dirX, positionClampX);
            offsetY = MapSignedToRange(dirY, positionClampY);

            targetPosition = stageBaseLocalPosition + new Vector3(offsetX, offsetY, 0f);

            float pitchX = MapSignedToRange(dirY, rotationClampX); // Arriba/abajo
            float yawY = MapSignedToRange(-dirX, rotationClampY);  // Izq/der

            Quaternion extraRot = Quaternion.Euler(pitchX, yawY, 0f);
            targetRotation = stageBaseLocalRotation * extraRot;
        }

        stageParent.localPosition = Vector3.Lerp(
            stageParent.localPosition,
            targetPosition,
            Time.deltaTime * moveSmoothSpeed
        );

        stageParent.localRotation = Quaternion.Slerp(
            stageParent.localRotation,
            targetRotation,
            Time.deltaTime * rotateSmoothSpeed
        );
    }

    private float MapSignedToRange(float signedValue, Vector2 range)
    {
        float t = Mathf.Clamp01((signedValue + 1f) * 0.5f);
        float value = Mathf.Lerp(range.x, range.y, t);
        return Mathf.Clamp(value, Mathf.Min(range.x, range.y), Mathf.Max(range.x, range.y));
    }

    public void NextView()
    {
        if (viewOffsets.Length == 0) return;
        currentIndex = (currentIndex + 1) % viewOffsets.Length;
        StartCoroutine(ChangeNumerator(0));
    }

    public void PreviousView()
    {
        if (viewOffsets.Length == 0) return;
        currentIndex = (currentIndex - 1 + viewOffsets.Length) % viewOffsets.Length;
        StartCoroutine(ChangeNumerator(1));
    }

    private void ResolveTextureProperty()
    {
        if (targetMaterial.HasProperty(texturePropertyName)) return;

        if (targetMaterial.HasProperty("_MainTex"))
            texturePropertyName = "_MainTex";
        else if (targetMaterial.HasProperty("_BaseMap"))
            texturePropertyName = "_BaseMap";
    }

    private void ApplyOffset()
    {
        if (targetMaterial != null && targetMaterial.HasProperty(texturePropertyName))
        {
            targetMaterial.SetTextureOffset(texturePropertyName, viewOffsets[currentIndex]);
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
            switch (ID)
            {
                case 1:
                    anim.SetTrigger("Left");
                    break;
                case 0:
                    anim.SetTrigger("Right");
                    break;
            }
        }

        yield return new WaitForSeconds(0.5f);
        ApplyOffset();
        yield return new WaitForSeconds(0.2f);

        if (_shineAnimator != null)
            _shineAnimator.SetBool("ShineIn", false);

        isTransitioningView = false;
    }

    public void NextStage()
    {
        switch (currentIndex)
        {
            case 0:
                if(_scriptMap.CurrentMapIndex > 0)
                {
                    StartCoroutine(ForwardNumerator());
                }
            
                break;
      
            case 2:

                if (_scriptMap.CurrentMapIndex >= 0)
                {
                    StartCoroutine(ForwardNumerator());
                }
                break;
    
        }
     
    }

    public IEnumerator ForwardNumerator()
    {
        _nextParticle[2].Play();
        _shineAnimator.SetBool("ShineIn", true);
        _cameraAnimator.SetTrigger("CameraIn");

        yield return new WaitForSeconds(1);
        switch (currentIndex)
        {
            case 0:
                _scriptMap.PreviousMap();
                break;
            case 1:
                break;
            case 2:

                _scriptMap.NextMap();
                break;
            case 3:
                break;
        }
        yield return new WaitForSeconds(0.2f);
        _shineAnimator.SetBool("ShineIn", false);
    }
}