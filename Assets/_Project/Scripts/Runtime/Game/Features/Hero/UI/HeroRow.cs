using System;
using System.Collections.Generic;
using SLG.Framework.UI.Pooling;
using SLG.Game.Features.Hero.Data;
using UnityEngine;

namespace SLG.Game.Features.Hero.UI
{
    public sealed class HeroRow : MonoBehaviour, IUIItemPoolable
    {
        public const int Capacity = 4;
        [SerializeField] private HeroCardItem cardPrefab;
        [SerializeField] private Vector2 cardSize = new(310, 236);
        [SerializeField] private float leftPadding = 12;
        [SerializeField] private float columnSpacing = 24;
        private readonly HeroCardItem[] cards = new HeroCardItem[Capacity];
        public float Height => cardSize.y;

        private void Awake()
        {
            for (int i = 0; i < Capacity; i++)
            {
                var card = Instantiate(cardPrefab, transform);
                cards[i] = card;
                var rect = (RectTransform)card.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
                rect.sizeDelta = cardSize;
                rect.anchoredPosition = new Vector2(leftPadding + i * (cardSize.x + columnSpacing), 0);
            }
        }

        public void Bind(IReadOnlyList<HeroData> heroes, int rowIndex, Action<HeroData> click)
        {
            for (int slot = 0; slot < Capacity; slot++)
            {
                int index = rowIndex * Capacity + slot;
                var card = cards[slot];
                if (index < heroes.Count)
                {
                    card.SetData(heroes[index], click);
                    card.gameObject.SetActive(true);
                }
                else
                {
                    card.ClearData();
                    card.gameObject.SetActive(false);
                }
            }
        }

        public void OnGetFromPool() { }

        public void OnReleaseToPool()
        {
            foreach (var card in cards)
                if (card) card.ClearData();
        }
    }
}
