using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FightMainController : MonoBehaviour
{
    [System.Serializable]
    public class PlayerAssets
    {
        public Image _hpBar;
        public int _currentHP;
        public int _maxHP;
        public Image _SkillBar1;
        public Image _SkillBar2;
        public int _barAmmount;
      
        public TextMeshProUGUI _hpText;

        public Vector2 _barPos;
        public Vector2 _barSize;

        public Image _bar2Parent;
        public int _elementId;
        public Image _icon;
        public Sprite[] _elementIcons;
    }
    public PlayerAssets _playerAssets;

    [System.Serializable]
    public class EnemyAssets
    {
        public Image _hpBar;
        public int _currentHP;
        public int _maxHP;
        public Image _SkillBar1;
        public Image _SkillBar2;
        public int _barAmmount;

        public TextMeshProUGUI _hpText;

        public Vector2 _barPos;
        public Vector2 _barSize;
        public Image _bar2Parent;
        public int _elementId;
        public Image _icon;
   
    }
    public EnemyAssets _enemyAssets;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        PlayerAssetsVoid();
        EnemyAssetsVoid();
    }

    public void PlayerAssetsVoid()
    {
        _playerAssets._hpBar.fillAmount = ((float)_playerAssets._currentHP / (float)_playerAssets._maxHP);
        _playerAssets._hpText.text = _playerAssets._currentHP.ToString() + "/" + _playerAssets._maxHP.ToString();
        _playerAssets._SkillBar1.fillAmount = (float)_playerAssets._barAmmount / 100f;
        if(_playerAssets._barAmmount > 100)
        {
            _playerAssets._SkillBar2.fillAmount = ((float)_playerAssets._barAmmount - 100) / 100f;
            _playerAssets._bar2Parent.GetComponent<RectTransform>().anchoredPosition = Vector2.MoveTowards(_playerAssets._bar2Parent.GetComponent<RectTransform>().anchoredPosition,
                new Vector2(_playerAssets._barPos.x, _playerAssets._bar2Parent.GetComponent<RectTransform>().anchoredPosition.y), 25);

            _playerAssets._bar2Parent.GetComponent<RectTransform>().localScale = Vector2.MoveTowards(_playerAssets._bar2Parent.GetComponent<RectTransform>().localScale,
    new Vector2(_playerAssets._barSize.x, _playerAssets._bar2Parent.GetComponent<RectTransform>().localScale.y), 25 * Time.deltaTime);

        }
        else
        {
            _playerAssets._SkillBar2.fillAmount = 0;
            _playerAssets._bar2Parent.GetComponent<RectTransform>().anchoredPosition = Vector2.MoveTowards(_playerAssets._bar2Parent.GetComponent<RectTransform>().anchoredPosition,
    new Vector2(_playerAssets._barPos.y, _playerAssets._bar2Parent.GetComponent<RectTransform>().anchoredPosition.y), 25);


            _playerAssets._bar2Parent.GetComponent<RectTransform>().localScale = Vector2.MoveTowards(_playerAssets._bar2Parent.GetComponent<RectTransform>().localScale,
new Vector2(_playerAssets._barSize.y, _playerAssets._bar2Parent.GetComponent<RectTransform>().localScale.y), 25 * Time.deltaTime);


        }

        _playerAssets._icon.sprite = _playerAssets._elementIcons[_playerAssets._elementId];
       
    }

    public void EnemyAssetsVoid()
    {
        _enemyAssets._hpBar.fillAmount = ((float)_enemyAssets._currentHP / (float)_enemyAssets._maxHP);
        _enemyAssets._hpText.text = _enemyAssets._currentHP.ToString() + "/" + _enemyAssets._maxHP.ToString();
        _enemyAssets._SkillBar1.fillAmount = (float)_enemyAssets._barAmmount / 100f;
        if (_enemyAssets._barAmmount > 100)
        {
            _enemyAssets._SkillBar2.fillAmount = ((float)_enemyAssets._barAmmount - 100) / 100f;
            _enemyAssets._bar2Parent.GetComponent<RectTransform>().anchoredPosition = Vector2.MoveTowards(_enemyAssets._bar2Parent.GetComponent<RectTransform>().anchoredPosition,
                new Vector2(_enemyAssets._barPos.x, _enemyAssets._bar2Parent.GetComponent<RectTransform>().anchoredPosition.y), 25);

            _enemyAssets._bar2Parent.GetComponent<RectTransform>().localScale = Vector2.MoveTowards(_enemyAssets._bar2Parent.GetComponent<RectTransform>().localScale,
new Vector2(_enemyAssets._barSize.x, _enemyAssets._bar2Parent.GetComponent<RectTransform>().localScale.y), 25 * Time.deltaTime);

        }
        else
        {
            _enemyAssets._SkillBar2.fillAmount = 0;
            _enemyAssets._bar2Parent.GetComponent<RectTransform>().anchoredPosition = Vector2.MoveTowards(_enemyAssets._bar2Parent.GetComponent<RectTransform>().anchoredPosition,
                new Vector2(_enemyAssets._barPos.y, _enemyAssets._bar2Parent.GetComponent<RectTransform>().anchoredPosition.y), 25);

            _enemyAssets._bar2Parent.GetComponent<RectTransform>().localScale = Vector2.MoveTowards(_enemyAssets._bar2Parent.GetComponent<RectTransform>().localScale,
new Vector2(_enemyAssets._barSize.y, _enemyAssets._bar2Parent.GetComponent<RectTransform>().localScale.y), 25 * Time.deltaTime);
        }

        _enemyAssets._icon.sprite = _playerAssets._elementIcons[_enemyAssets._elementId];
    }
}
