using BuffCard;
using Combatants;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FightMainController;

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
        public int _pointsAmmount;
        public int _currentAttack;

        public TextMeshProUGUI _hpText;

        public Vector2 _barPos;
        public Vector2 _barSize;

        //public Image _bar2Parent;
        public int _elementId;
        public Image _icon;
        public Sprite[] _elementIcons;

        public Image _pointsBar;
        public class CardsUsed
        {
            public Image _card;
            public TextMeshProUGUI _descriptionText;
        }
        public CardsUsed[] _cardsUsed;
        public int _cardsOnPlay;
        public Image[] _playerCardsOnUse;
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
        public int _pointsAmmount;

        public TextMeshProUGUI _hpText;

        public Vector2 _barPos;
        public Vector2 _barSize;

        public int _currentAttack;
        public int _elementId;
        public Image _icon;
        public Sprite[] _elementIcons;

        public Image _pointsBar;
        public class CardsUsed
        {
            public Image _card;
            public TextMeshProUGUI _descriptionText;
        }
        public CardsUsed[] _cardsUsed;
        public int _cardsOnPlay;
        public Image[] _playerCardsOnUse;
    }
    public EnemyAssets _enemyAssets;

    [System.Serializable]
    public class CardsAssets
    {
        public int _totalCardsDeck;
        public int _totalDiscardsDeck;
        public TextMeshProUGUI _totalDeck;
        public TextMeshProUGUI _discardDeck;

        public Animator _handAnimator;
    }
    public CardsAssets _cardAssets;

    [System.Serializable]
    public class HandAssets
    {
        public GameObject _cardParent;
        public TextMeshProUGUI _description;
        public Image _cardBackground; // Imagen a la que se aplica _cardsMainColors[colorIndex]
        public Image _cardArtwork;
        public TextMeshProUGUI _pointsNeeded;

        [HideInInspector] public Transform _initialParent;
        [HideInInspector] public int _initialSiblingIndex;
        [HideInInspector] public Vector2 _initialAnchoredPos;
        [HideInInspector] public Vector3 _initialLocalScale;
        [HideInInspector] public bool _hasCachedTransform;
    }
    public HandAssets[] _handAssets;

    [System.Serializable]
    public class BuffsThisTurn
    {
        [Header("Stat & Vitality Boosts")]
        public int flatAttackBonus = 0;
        [Range(0, 100)]
        public float attackBonusPercent = 0f; // ej. 0.25f = +25%

        public int healHP = 0;
        [Range(0, 100)]
        public float healPercentage = 0f; // ej. 0.25f = +25%

        public int _sparkCharge;
        public int _cost;
        public int _maxHP;
    }

    public List<BuffsThisTurn> buffThisTurn = new List<BuffsThisTurn>();

    [System.Serializable]
    public class SpecialInfoEntry
    {
        public int _counterIDcondition = 0;
        public int _counterFlatAttackBonus = 0;

        [Range(0, 100)]
        public float _counterAttackBonusPercent = 0f;

        public int _counterHealHP = 0;

        [Range(0, 100)]
        public float _counterhealPercentage = 0f;

        public float _counterSparkCharge;
    }

    public List<SpecialInfoEntry> counterInfoList = new List<SpecialInfoEntry>();

    public List<int> deckList = new List<int>();
    public List<int> discardList = new List<int>();

    public Animator _canvasAnim;
    public Animator _playerCardAnimator;
    public CharatersControllersScript _scriptCharacter;

    public ParticleSystem[] _playerParticles;
    public ParticleSystem[] _enemyParticles;

    void Start()
    {
        CacheHandTransforms();
        GameStartsVoid();
        PopulateHandFromDeck();
        StartCoroutine(HandInNumerator());
    }

    void Update()
    {
        PlayerAssetsVoid();
        EnemyAssetsVoid();
    }

    private void CacheHandTransforms()
    {
        if (_handAssets == null) return;

        for (int i = 0; i < _handAssets.Length; i++)
        {
            var slot = _handAssets[i];
            if (slot._cardParent == null) continue;

            RectTransform rt = slot._cardParent.GetComponent<RectTransform>();
            slot._initialParent = slot._cardParent.transform.parent;
            slot._initialSiblingIndex = slot._cardParent.transform.GetSiblingIndex();
            slot._initialAnchoredPos = rt != null ? rt.anchoredPosition : Vector2.zero;
            slot._initialLocalScale = slot._cardParent.transform.localScale;
            slot._hasCachedTransform = true;
        }
    }

    public void ResetHandSlots()
    {
        if (_handAssets == null) return;

        for (int i = 0; i < _handAssets.Length; i++)
        {
            var slot = _handAssets[i];
            if (slot._cardParent == null) continue;

            if (!slot._hasCachedTransform)
            {
                CacheHandTransforms();
            }

            slot._cardParent.transform.SetParent(slot._initialParent, worldPositionStays: false);
            slot._cardParent.transform.SetSiblingIndex(slot._initialSiblingIndex);

            RectTransform rt = slot._cardParent.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = slot._initialAnchoredPos;
            }

            slot._cardParent.transform.localScale = slot._initialLocalScale;

            Animator cardAnim = slot._cardParent.GetComponent<Animator>();
            if (cardAnim != null)
            {
                cardAnim.Rebind();
                cardAnim.Update(0f);
                cardAnim.enabled = false;
            }

            CardDragAndDrop drag = slot._cardParent.GetComponent<CardDragAndDrop>();
            if (drag != null)
            {
                drag.ResetCardState();
            }
        }
    }

    public void PlayerAssetsVoid()
    {
        _playerAssets._hpBar.fillAmount = ((float)_playerAssets._currentHP / (float)_playerAssets._maxHP);
        _playerAssets._hpText.text = _playerAssets._currentHP.ToString() + "/" + _playerAssets._maxHP.ToString();
        _playerAssets._SkillBar1.fillAmount = (float)_playerAssets._barAmmount / 100f;
        _playerAssets._pointsBar.fillAmount = (float)_playerAssets._pointsAmmount * 0.1f;
        _playerCardAnimator.SetInteger("CardsIn", _playerAssets._cardsOnPlay);
        if (_playerAssets._barAmmount > 100)
        {
            _playerAssets._SkillBar2.fillAmount = ((float)_playerAssets._barAmmount - 100) / 100f;
        }
        else
        {
            _playerAssets._SkillBar2.fillAmount = 0;
        }

        _playerAssets._icon.sprite = _playerAssets._elementIcons[_playerAssets._elementId];

        _cardAssets._totalDeck.text = Mathf.Max(0, deckList.Count - 3).ToString();
        _cardAssets._discardDeck.text = discardList.Count.ToString();
    }

    public void EnemyAssetsVoid()
    {
        _enemyAssets._hpBar.fillAmount = ((float)_enemyAssets._currentHP / (float)_enemyAssets._maxHP);
        _enemyAssets._hpText.text = _enemyAssets._currentHP.ToString() + "/" + _enemyAssets._maxHP.ToString();
        _enemyAssets._SkillBar1.fillAmount = (float)_enemyAssets._barAmmount / 100f;
        _enemyAssets._pointsBar.fillAmount = (float)_enemyAssets._pointsAmmount * 0.1f;
        if (_enemyAssets._barAmmount > 100)
        {
            _enemyAssets._SkillBar2.fillAmount = ((float)_enemyAssets._barAmmount - 100) / 100f;
        }
        else
        {
            _enemyAssets._SkillBar2.fillAmount = 0;
        }

        _enemyAssets._icon.sprite = _playerAssets._elementIcons[_enemyAssets._elementId];
    }

    public void GameStartsVoid()
    {
        _playerAssets._currentHP = _scriptCharacter._mainChar.hp;
        _playerAssets._maxHP = _scriptCharacter._mainChar.hp;

        _enemyAssets._currentHP = _scriptCharacter._enemyChar.hp;
        _enemyAssets._maxHP = _scriptCharacter._enemyChar.hp;

        deckList.Clear();
        discardList.Clear();

        if (CardMainController.Instance != null && CardMainController.Instance._deckList != null)
        {
            _cardAssets._totalCardsDeck = CardMainController.Instance._deckList.Count;

            for (int i = 0; i < CardMainController.Instance._deckList.Count; i++)
            {
                deckList.Add(CardMainController.Instance._deckList[i]);
            }

            ShuffleList(deckList);
        }

        _cardAssets._totalDeck.text = deckList.Count.ToString();
        _cardAssets._discardDeck.text = discardList.Count.ToString();

        _playerAssets._currentAttack = _scriptCharacter._mainChar.attack;
        _enemyAssets._currentAttack = _scriptCharacter._enemyChar.attack;
    }

    public void PopulateHandFromDeck()
    {
        if (_handAssets == null || _handAssets.Length == 0)
            return;

        if (CardMainController.Instance == null || deckList == null)
        {
            for (int i = 0; i < _handAssets.Length; i++)
            {
                if (_handAssets[i]._cardParent != null)
                    _handAssets[i]._cardParent.SetActive(false);
            }
            return;
        }

        List<int> deck = deckList;
        int handSlots = Mathf.Min(3, _handAssets.Length);

        for (int i = 0; i < _handAssets.Length; i++)
        {
            bool hasCardInSlot = i < handSlots && i < deck.Count;

            if (_handAssets[i]._cardParent != null)
                _handAssets[i]._cardParent.SetActive(hasCardInSlot);

            if (!hasCardInSlot)
                continue;

            int cardId = deck[i];
            if (TryGetCardData(cardId, out string cardDescription, out int colorIndex, out Sprite cardArtwork, out int pointsNeeded))
            {
                if (_handAssets[i]._description != null)
                    _handAssets[i]._description.text = cardDescription;

                if (_handAssets[i]._cardArtwork != null)
                    _handAssets[i]._cardArtwork.sprite = cardArtwork;

                if (_handAssets[i]._pointsNeeded != null)
                {
                    if (pointsNeeded > 0)
                    {
                        _handAssets[i]._pointsNeeded.text = pointsNeeded.ToString();
                    }
                    else
                    {
                        _handAssets[i]._pointsNeeded.text = string.Empty;
                    }
                }

                ApplyCardColor(_handAssets[i], colorIndex);
            }
            else
            {
                if (_handAssets[i]._description != null)
                    _handAssets[i]._description.text = string.Empty;

                if (_handAssets[i]._cardArtwork != null)
                    _handAssets[i]._cardArtwork.sprite = null;

                if (_handAssets[i]._pointsNeeded != null)
                    _handAssets[i]._pointsNeeded.text = string.Empty;
            }
        }
    }

    private void ApplyCardColor(HandAssets slot, int colorIndex)
    {
        if (slot._cardParent == null || CardMainController.Instance == null)
            return;

        Color[] colors = CardMainController.Instance._cardsMainColors;
        if (colors != null && colorIndex >= 0 && colorIndex < colors.Length)
        {
            Image targetImg = slot._cardBackground != null
                ? slot._cardBackground
                : slot._cardParent.GetComponent<Image>();

            if (targetImg != null)
            {
                targetImg.color = colors[colorIndex];
            }
        }
    }

    private bool TryGetCardData(int cardId, out string description, out int colorIndex, out Sprite cardArtwork, out int pointsNeeded)
    {
        description = string.Empty;
        colorIndex = -1;
        cardArtwork = null;
        pointsNeeded = 0;

        var main = CardMainController.Instance;
        if (main == null) return false;

        int buffCount = main.buffCardPrefabs != null ? main.buffCardPrefabs.Count : 0;
        int specialCount = main.specialEffectCardPrefabs != null ? main.specialEffectCardPrefabs.Count : 0;

        if (cardId >= 0 && cardId < buffCount)
        {
            BuffCardSO buff = main.buffCardPrefabs[cardId];
            if (buff != null)
            {
                description = buff.description;
                cardArtwork = buff._iconImage;
                pointsNeeded = buff._cost;
                colorIndex = 1; // BuffCard
                return true;
            }
        }
        else if (cardId >= buffCount && cardId < buffCount + specialCount)
        {
            int idx = cardId - buffCount;
            SpecialEffectCardSO special = main.specialEffectCardPrefabs[idx];
            if (special != null)
            {
                description = special.description;
                cardArtwork = special._iconSprite;
                pointsNeeded = special._cost;
                colorIndex = (main._cardsMainColors != null && main._cardsMainColors.Length > 3) ? 3 : 2;
                return true;
            }
        }

        return false;
    }

    private void SetHandAnimatorActive(bool active, bool resetState = false)
    {
        if (_cardAssets == null || _cardAssets._handAnimator == null)
            return;

        GameObject handRoot = _cardAssets._handAnimator.gameObject;
        if (handRoot.activeSelf != active)
            handRoot.SetActive(active);

        if (active)
        {
            _cardAssets._handAnimator.enabled = true;
            if (resetState)
            {
                _cardAssets._handAnimator.Rebind();
                _cardAssets._handAnimator.Update(0f);
            }
        }
    }

    public IEnumerator HandInNumerator()
    {
        SetHandAnimatorActive(false);

        yield return new WaitForSeconds(1);

        if (_canvasAnim != null)
            _canvasAnim.enabled = false;

        if (_cardAssets != null && _cardAssets._handAnimator != null)
        {
            SetHandAnimatorActive(true, resetState: true);
            //_cardAssets._handAnimator.SetBool("CardIn", true);
            yield return new WaitForSeconds(1);
            _cardAssets._handAnimator.enabled = false;
        }
    }

    public void UseCardVoid(int cardID)
    {
        if (cardID < 0 || cardID >= deckList.Count) return;

        int actualCardId = deckList[cardID];
        ApplyCardEffectsToTurn(actualCardId);

        int playIndex = _playerAssets._cardsOnPlay;
        if (_playerAssets._playerCardsOnUse != null &&
            playIndex >= 0 &&
            playIndex < _playerAssets._playerCardsOnUse.Length)
        {
            int colorIndex = GetCardColorIndex(actualCardId);
            Color[] colors = CardMainController.Instance != null
                ? CardMainController.Instance._cardsMainColors
                : null;

            if (colors != null && colorIndex >= 0 && colorIndex < colors.Length &&
                _playerAssets._playerCardsOnUse[playIndex] != null)
            {
                _playerAssets._playerCardsOnUse[playIndex].color = colors[colorIndex];
            }
        }

        _playerAssets._cardsOnPlay++;
    }

    private int GetCardColorIndex(int cardId)
    {
        var main = CardMainController.Instance;
        if (main == null) return 0;

        int buffCount = main.buffCardPrefabs != null ? main.buffCardPrefabs.Count : 0;
        int specialCount = main.specialEffectCardPrefabs != null ? main.specialEffectCardPrefabs.Count : 0;

        if (cardId >= 0 && cardId < buffCount)
        {
            return 1; // BuffCard
        }

        if (cardId >= buffCount && cardId < buffCount + specialCount)
        {
            return (main._cardsMainColors != null && main._cardsMainColors.Length > 3) ? 3 : 2; // SpecialEffectCard
        }

        return 0;
    }

    private void ApplyCardEffectsToTurn(int actualCardId)
    {
        var main = CardMainController.Instance;
        if (main == null) return;

        int buffCount = main.buffCardPrefabs != null ? main.buffCardPrefabs.Count : 0;
        int specialCount = main.specialEffectCardPrefabs != null ? main.specialEffectCardPrefabs.Count : 0;

        // 1. BuffCardSO -> agrega una entrada a buffThisTurn
        if (actualCardId >= 0 && actualCardId < buffCount)
        {
            BuffCardSO buff = main.buffCardPrefabs[actualCardId];
            if (buff != null)
            {
                BuffsThisTurn buffEntry = new BuffsThisTurn
                {
                    flatAttackBonus = buff.flatAttackBonus,
                    //attackBonusPercent = buff.attackBonusPercent,
                    healHP = buff.healHP,
                    //healPercentage = buff.healPercentage,
                    _sparkCharge = buff._sparkCharge,
                    _cost = buff._cost,
                    _maxHP = buff.maxHpBonus
                };

                buffThisTurn.Add(buffEntry);
            }
        }
        // 2. SpecialEffectCardSO -> agrega una entrada a counterInfoList
        else if (actualCardId >= buffCount && actualCardId < buffCount + specialCount)
        {
            int specialIndex = actualCardId - buffCount;
            SpecialEffectCardSO special = main.specialEffectCardPrefabs[specialIndex];
            if (special != null)
            {
                SpecialInfoEntry entry = new SpecialInfoEntry
                {
                    _counterIDcondition = (int)special.comboCondition,
                    _counterFlatAttackBonus = special.effectValue,
                    _counterAttackBonusPercent = Mathf.Clamp((special.comboMultiplier - 1f) * 100f, 0f, 100f),
                    _counterHealHP = 0,
                    _counterhealPercentage = 0f,
                    _counterSparkCharge = special.skillChargeValue
                };

                counterInfoList.Add(entry);
            }
        }
    }

    public void ActionNumeratorVoid()
    {
        _cardAssets._handAnimator.enabled = true;
        StartCoroutine(ActionTurnNumerator());
    }

    public IEnumerator ActionTurnNumerator()
    {
        SetHandAnimatorActive(true, resetState: true);
        yield return new WaitForSeconds(0.1f);
        _cardAssets._handAnimator.SetBool("CardIn", true);
        //if (_cardAssets != null && _cardAssets._handAnimator != null)
        //{
        //    _cardAssets._handAnimator.SetBool("CardIn", true);
        //}

        if (buffThisTurn != null && buffThisTurn.Count > 0)
        {
            int totalPointBonus = 0;

            for (int i = 0; i < buffThisTurn.Count; i++)
            {
                var buff = buffThisTurn[i];
                if (buff == null) continue;
                yield return new WaitForSeconds(1);
             

                if (_playerAssets._pointsAmmount >= buff._cost)
                {
                    _playerAssets._pointsAmmount -= buff._cost;

                    int flatAtk = buff.flatAttackBonus;
                    int healHP = buff.healHP;
                    int spark = buff._sparkCharge;
                    int extraMaxHp = buff._maxHP;

                    _playerAssets._currentAttack += flatAtk;

                    if (extraMaxHp > 0)
                    {
                        _playerAssets._maxHP += extraMaxHp;
                        _playerAssets._currentHP = Mathf.Min(_playerAssets._maxHP, _playerAssets._currentHP + extraMaxHp);
                    }

                    if (_playerAssets._currentHP + healHP < _playerAssets._maxHP)
                    {
                        _playerAssets._currentHP += healHP;
                    }
                    else
                    {
                        _playerAssets._currentHP = _playerAssets._maxHP;
                    }

                    _playerAssets._barAmmount += spark;

                    if (_playerAssets._pointsAmmount + totalPointBonus < 10)
                    {
                        _playerAssets._pointsAmmount += totalPointBonus;
                    }
                    else
                    {
                        _playerAssets._pointsAmmount = 10;
                    }

                    Debug.Log(
                        $"[ActionTurnNumerator] Buff [{i}] aplicado (Costo: {buff._cost}, Puntos restantes: {_playerAssets._pointsAmmount}): " +
                        $"Atk +{buff.flatAttackBonus} (+{buff.attackBonusPercent}%), " +
                        $"Heal +{buff.healHP} HP (+{buff.healPercentage}%), " +
                        $"MaxHP +{extraMaxHp}, Spark +{buff._sparkCharge}",
                        this
                    );
                }
                else
                {
                    Debug.LogWarning(
                        $"[ActionTurnNumerator] Buff [{i}] sin puntos suficientes (Requiere {buff._cost}, tienes {_playerAssets._pointsAmmount}).",
                        this
                    );
                }
            }
        }

        if (counterInfoList != null && counterInfoList.Count > 0)
        {
            for (int i = 0; i < counterInfoList.Count; i++)
            {
                yield return new WaitForSeconds(1);
                var counter = counterInfoList[i];
                if (counter == null) continue;

                Debug.Log(
                    $"[ActionTurnNumerator] Counter/Special [{i}] (CondID: {counter._counterIDcondition}): " +
                    $"Atk +{counter._counterFlatAttackBonus} (+{counter._counterAttackBonusPercent}%), " +
                    $"Heal +{counter._counterHealHP} HP (+{counter._counterhealPercentage}%), " +
                    $"Spark +{counter._counterSparkCharge}",
                    this
                );
            }
        }

        if (_playerParticles != null && _playerParticles.Length > 0 && _playerParticles[0] != null)
            _playerParticles[0].Play();
        yield return new WaitForSeconds(0.2f);
        if (_enemyParticles != null && _enemyParticles.Length > 1 && _enemyParticles[1] != null)
            _enemyParticles[1].Play();
        _enemyAssets._currentHP -= _playerAssets._currentAttack;

        yield return new WaitForSeconds(0.5f);
        if (_enemyParticles != null && _enemyParticles.Length > 0 && _enemyParticles[0] != null)
            _enemyParticles[0].Play();
        yield return new WaitForSeconds(0.2f);
        if (_playerParticles != null && _playerParticles.Length > 1 && _playerParticles[1] != null)
            _playerParticles[1].Play();
        _playerAssets._currentHP -= _enemyAssets._currentAttack;

        // FIN DE TURNO DE ATAQUE: descartar mano actual, devolver cartas a su posición y poblar 3 nuevas
        yield return new WaitForSeconds(1);
        StartCoroutine(CycleHandAfterAttack());
    }

    public IEnumerator CycleHandAfterAttack()
    {
        if (deckList == null || discardList == null)
            yield break;

        int handSlots = (_handAssets != null && _handAssets.Length > 0)
            ? Mathf.Min(3, _handAssets.Length)
            : 3;

        int currentHandCount = Mathf.Min(handSlots, deckList.Count);
        for (int i = 0; i < currentHandCount; i++)
        {
            discardList.Add(deckList[0]);
            deckList.RemoveAt(0);
        }

        if (deckList.Count < 3 && discardList.Count > 0)
        {
            for (int d = 0; d < discardList.Count; d++)
            {
                deckList.Add(discardList[d]);
            }
            discardList.Clear();
            ShuffleList(deckList);
        }

        buffThisTurn?.Clear();
        counterInfoList?.Clear();
        _playerAssets._cardsOnPlay = 0;

        ResetHandSlots();
        PopulateHandFromDeck();

        SetHandAnimatorActive(false);
        SetHandAnimatorActive(true, resetState: true);
        if (_cardAssets != null && _cardAssets._handAnimator != null)
        {
            _cardAssets._handAnimator.SetBool("CardIn", false);
        }
        yield return new WaitForSeconds(1);
        if (_playerAssets._pointsAmmount < 10)
        {
            _playerAssets._pointsAmmount++;
        }

        if (_enemyAssets._pointsAmmount < 10)
        {
            _enemyAssets._pointsAmmount++;
        }
        if (_cardAssets != null && _cardAssets._handAnimator != null)
        {
            _cardAssets._handAnimator.enabled = false;
        }
    }

    private void ShuffleList(List<int> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            int temp = list[i];
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }
}