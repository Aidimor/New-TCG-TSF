using BuffCard;
using Combatants;
using System.Collections.Generic;
using UnityEngine;


public class CardMainController : MonoBehaviour
{
    public static CardMainController Instance { get; private set; }

    [Header("Card Assets by Type")]
    public List<CardGirlSO> GirlsCards = new List<CardGirlSO>();
    public List<BuffCardSO> buffCardPrefabs = new List<BuffCardSO>();
    public List<SpecialEffectCardSO> specialEffectCardPrefabs = new List<SpecialEffectCardSO>();
  

    public Color[] _cardsMainColors;

    [Header("Deck Data")]
    public List<int> _deckList = new List<int>();

    public int initialDeckSize = 10;

    private struct CardPoolEntry
    {
        public int typeCategory; // 0 = Buff, 1 = SpecialEffect, 2 = CounterTrap
        public int indexInList;

        public CardPoolEntry(int category, int index)
        {
            typeCategory = category;
            indexInList = index;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    void Start()
    {
        ShuffleDeck(initialDeckSize);
    }

    void Update()
    {

    }

    public void ShuffleDeck(int count = 10)
    {
        _deckList.Clear();

        List<CardPoolEntry> validPool = new List<CardPoolEntry>();

        for (int i = 0; i < buffCardPrefabs.Count; i++)
        {
            if (buffCardPrefabs[i] != null)
                validPool.Add(new CardPoolEntry(0, i));
        }

        for (int i = 0; i < specialEffectCardPrefabs.Count; i++)
        {
            if (specialEffectCardPrefabs[i] != null)
                validPool.Add(new CardPoolEntry(1, i));
        }

  

        if (validPool.Count == 0)
        {
            Debug.LogWarning("CardMainController: No hay cartas válidas (Buff, SpecialEffect o CounterTrap) para generar el mazo.");
            return;
        }

        for (int i = 0; i < count; i++)
        {
            int randomPoolIndex = Random.Range(0, validPool.Count);
            // Aquí guardamos el índice dentro del pool no-Girl; cámbialo si usas un ID numérico propio en cada ScriptableObject
            _deckList.Add(randomPoolIndex);
        }
    }


}