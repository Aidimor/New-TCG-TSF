using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class EnemyOverScript : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public FightMainController _fightScript;
    [Header("Target Visual")]
    public Image _enemyImage;

    [Header("Colors & Transition")]
    public Color _originalColor = Color.white;
    public Color _overColor = Color.yellow;
    public bool _hasOriginalColor;
    [Min(0.1f)]
    public float _transitionSpeed = 10f;

    [Header("Debug")]
    public bool _logPointerEvents = false;

    private Color _targetColor;

    void Awake()
    {
        if (_enemyImage != null && !_hasOriginalColor)
        {
            _originalColor = _enemyImage.color;
            _hasOriginalColor = true;
        }

        _targetColor = _hasOriginalColor ? _originalColor : Color.white;
    }

    void Update()
    {
        if (_enemyImage == null) return;

        _enemyImage.color = Color.Lerp(
            _enemyImage.color,
            _targetColor,
            Time.unscaledDeltaTime * _transitionSpeed
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_logPointerEvents)
            Debug.Log($"[EnemyOverScript] Pointer Enter on {name}", this);

        _targetColor = _overColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_logPointerEvents)
            Debug.Log($"[EnemyOverScript] Pointer Exit on {name}", this);

        _targetColor = _hasOriginalColor ? _originalColor : Color.white;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OnEnemyClicked();
    }

    public void OnEnemyClicked()
    {
        if (_fightScript != null)
        {
            _fightScript.ActionNumeratorVoid();
        }
    }
}