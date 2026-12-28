using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>KYH : 지상 우상단 보유 재화 표시</summary>
public class GroundResourceView : MonoBehaviour
{
    [Serializable]
    public struct OreTextEntry
    {
        public EOre ore;
        public TMP_Text text;
    }

    [Header("데이터")]
    [SerializeField] private CRuntimeFacility_Storage _storage;
    [SerializeField] private CGoldManager _goldManager;

    [Header("표시 텍스트")]
    [SerializeField] private List<OreTextEntry> _oreTexts = new List<OreTextEntry>();
    [SerializeField] private TMP_Text _goldText;

    private readonly List<int> _shownOreCounts = new List<int>();
    private int _shownGold = -1;

    private void Awake()
    {
        for (int i = 0; i < _oreTexts.Count; i++)
        {
            _shownOreCounts.Add(-1);
        }
    }

    private void LateUpdate()
    {
        RefreshOres();
        RefreshGold();
    }

    private void RefreshOres()
    {
        Dictionary<EOre, CStorage_Data> storageData = _storage.GetStorageRuntimeData();

        for (int i = 0; i < _oreTexts.Count; i++)
        {
            OreTextEntry entry = _oreTexts[i];
            int count = storageData.TryGetValue(entry.ore, out CStorage_Data data) ? data.GetCount() : 0;

            if (count == _shownOreCounts[i])
            {
                continue;
            }

            _shownOreCounts[i] = count;
            entry.text.text = $"<size=26><color=#D9D9D9>{GroundOre.GetName(entry.ore)}</color></size>\n{DisplayFormat.Count(count)}";
        }
    }

    private void RefreshGold()
    {
        int gold = _goldManager.GetGold();

        if (gold == _shownGold)
        {
            return;
        }

        _shownGold = gold;
        _goldText.text = $"{DisplayFormat.Count(gold)} G";
    }
}
