using BuffCard;
using BuffCard;
using Combatants;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class CurrentCardController : MonoBehaviour
{
    [Header("Card Selection ID")]
    [Min(0)]
    public int selectedCardId = 0;

    [Header("Card Assets by Type")]
    public List<CardGirlSO> GirlsCards = new List<CardGirlSO>();
    public List<BuffCardSO> buffCardPrefabs = new List<BuffCardSO>();
    public List<SpecialEffectCardSO> specialEffectCardPrefabs = new List<SpecialEffectCardSO>();
    public List<CounterTrapCardSO> counterTrapCardPrefabs = new List<CounterTrapCardSO>();

    [Header("Main Card Textures")]
    [Tooltip("Orden sugerido: [0] Girl, [1] Buff, [2] Special Effect, [3] Counter Trap")]
    public Texture[] _mainCardTextures;

    public Texture[] _frontCardTexture;

    private int _lastLoggedId = -1;
    public Color[] _cardsMainColors;

    [System.Serializable]
    public class CardMainAssets
    {
        public GameObject _cardParent;
        public GameObject _frontObject;
        public TextMeshProUGUI _normalCardDescription;

        [System.Serializable]
        public class SkillAssets
        {
            public GameObject _parent;
            public TextMeshProUGUI _descriptionText;
        }

        public SkillAssets[] _skillAssets;
        public GameObject[] _girlObject;
    }

    public CardMainAssets _cardMainAssets;

    void Start()
    {
        LogSelectedCardById(selectedCardId);
    }

    // Se ejecuta automáticamente en el Editor al cambiar selectedCardId en el Inspector
    void OnValidate()
    {
        if (selectedCardId != _lastLoggedId)
        {
            _lastLoggedId = selectedCardId;
            LogSelectedCardById(selectedCardId);
        }
    }

    // Llama este método desde código si cambias el ID en tiempo de ejecución
    public void SetCardId(int newId)
    {
        selectedCardId = Mathf.Max(0, newId);
        _lastLoggedId = selectedCardId;
        LogSelectedCardById(selectedCardId);
    }

    public ScriptableObject GetCardById(int id)
    {
        int index = id;

        if (index < GirlsCards.Count)
            return GirlsCards[index];
        index -= GirlsCards.Count;

        if (index < buffCardPrefabs.Count)
            return buffCardPrefabs[index];
        index -= buffCardPrefabs.Count;

        if (index < specialEffectCardPrefabs.Count)
            return specialEffectCardPrefabs[index];
        index -= specialEffectCardPrefabs.Count;

        if (index < counterTrapCardPrefabs.Count)
            return counterTrapCardPrefabs[index];

        return null;
    }

    public void LogSelectedCardById(int id)
    {
        int totalCards = GirlsCards.Count + buffCardPrefabs.Count + specialEffectCardPrefabs.Count + counterTrapCardPrefabs.Count;

        if (totalCards == 0)
        {
            Debug.LogWarning($"[CurrentCardController] ID {id}: No hay cartas asignadas en las listas.");
            return;
        }

        ScriptableObject card = GetCardById(id);

        if (card == null)
        {
            Debug.LogWarning($"[CurrentCardController] ID {id} fuera de rango (Total de cartas: {totalCards}) o slot vacío.");
            return;
        }

        if (_cardMainAssets._cardParent != null)
            _cardMainAssets._cardParent.SetActive(true);

        DisableAllGirlObjects();

        if (card is CardGirlSO girl)
        {
            int girlIndex = id; // Como GirlsCards está primero, id == índice dentro de GirlsCards
            Debug.Log($"[ID: {id}] Tipo: Girl | Nombre: {girl.girlName} (Asset: {girl.name})");

            SetNormalCardActive(false);
            SetSkillsActive(true);

            if (_cardMainAssets._girlObject != null &&
                girlIndex >= 0 &&
                girlIndex < _cardMainAssets._girlObject.Length &&
                _cardMainAssets._girlObject[girlIndex] != null)
            {
                _cardMainAssets._girlObject[girlIndex].SetActive(true);
            }
            _cardMainAssets._frontObject.GetComponent<MeshRenderer>().materials[0].color = _cardsMainColors[0];
            ApplyFrontCardTexture(0);
            BindGirlSkillDescriptions(girl);
            ApplyTextureFromIndex(0);
        }
        else if (card is BuffCardSO buff)
        {
            Debug.Log($"[ID: {id}] Tipo: Buff | Nombre: {buff.cardName} (Asset: {buff.name})");

            SetNormalCardActive(true);
            SetSkillsActive(false);

            ApplyFrontCardTexture(1);

            if (_cardMainAssets._normalCardDescription != null)
                _cardMainAssets._normalCardDescription.text = buff.description;
            _cardMainAssets._frontObject.GetComponent<MeshRenderer>().materials[0].color = _cardsMainColors[1];
            ApplyTextureFromIndex(1);
        }
        else if (card is SpecialEffectCardSO special)
        {
            Debug.Log($"[ID: {id}] Tipo: Special Effect | Nombre: {special.cardName} (Asset: {special.name})");

            SetNormalCardActive(true);
            SetSkillsActive(false);

            ApplyFrontCardTexture(2);

            if (_cardMainAssets._normalCardDescription != null)
                _cardMainAssets._normalCardDescription.text = special.description;
            _cardMainAssets._frontObject.GetComponent<MeshRenderer>().materials[0].color = _cardsMainColors[2];
            ApplyTextureFromIndex(2);
        }
        else if (card is CounterTrapCardSO trap)
        {
            Debug.Log($"[ID: {id}] Tipo: Counter Trap | Nombre: {trap.cardName} (Asset: {trap.name})");

            SetNormalCardActive(true);
            SetSkillsActive(false);

            ApplyFrontCardTexture(3);

            if (_cardMainAssets._normalCardDescription != null)
                _cardMainAssets._normalCardDescription.text = trap.description;
            _cardMainAssets._frontObject.GetComponent<MeshRenderer>().materials[0].color = _cardsMainColors[3];
            ApplyTextureFromIndex(3);
        }
    }

    private void DisableAllGirlObjects()
    {
        if (_cardMainAssets._girlObject == null) return;

        for (int i = 0; i < _cardMainAssets._girlObject.Length; i++)
        {
            if (_cardMainAssets._girlObject[i] != null)
                _cardMainAssets._girlObject[i].SetActive(false);
        }
    }

    private void SetNormalCardActive(bool active)
    {
        if (_cardMainAssets._normalCardDescription != null)
            _cardMainAssets._normalCardDescription.gameObject.SetActive(active);
    }

    private void SetSkillsActive(bool active)
    {
        if (_cardMainAssets._skillAssets == null) return;

        for (int i = 0; i < _cardMainAssets._skillAssets.Length; i++)
        {
            if (_cardMainAssets._skillAssets[i] != null && _cardMainAssets._skillAssets[i]._parent != null)
                _cardMainAssets._skillAssets[i]._parent.SetActive(active);
        }
    }

    private void BindGirlSkillDescriptions(CardGirlSO girl)
    {
        if (_cardMainAssets._skillAssets == null || girl._skills == null) return;

        int maxSkills = Mathf.Min(_cardMainAssets._skillAssets.Length, girl._skills.Length);
        for (int i = 0; i < maxSkills; i++)
        {
            if (_cardMainAssets._skillAssets[i] != null &&
                _cardMainAssets._skillAssets[i]._descriptionText != null &&
                girl._skills[i] != null)
            {
                _cardMainAssets._skillAssets[i]._descriptionText.text = girl._skills[i]._description;
            }
        }
    }

    private void ApplyFrontCardTexture(int frontIndex)
    {
        if (_cardMainAssets._frontObject == null) return;
        if (_frontCardTexture == null || frontIndex < 0 || frontIndex >= _frontCardTexture.Length) return;
        if (_frontCardTexture[frontIndex] == null) return;

        MeshRenderer renderer = _cardMainAssets._frontObject.GetComponent<MeshRenderer>();
        if (renderer == null || renderer.sharedMaterial == null) return;

        renderer.sharedMaterial.mainTexture = _frontCardTexture[frontIndex];
    }

    private void ApplyTextureFromIndex(int textureIndex)
    {
        if (_cardMainAssets._frontObject == null) return;
        if (_mainCardTextures == null || textureIndex < 0 || textureIndex >= _mainCardTextures.Length) return;
        if (_mainCardTextures[textureIndex] == null) return;

        MeshRenderer renderer = _cardMainAssets._frontObject.GetComponent<MeshRenderer>();
        if (renderer == null || renderer.sharedMaterial == null) return;

        renderer.sharedMaterial.mainTexture = _mainCardTextures[textureIndex];
    }
}