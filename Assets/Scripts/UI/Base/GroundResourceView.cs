using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>KYH : 지상 보유 재화 표시 (골드는 바뀌면 숫자가 차오르듯 변하고 잠시 색이 바뀜 · 크기와 위치는 그대로)</summary>
public class GroundResourceView : MonoBehaviour
{
    /// <summary>KYH : 광물 하나의 표시 텍스트</summary>
    [Serializable]
    public struct OreTextEntry
    {
        public EOre ore;
        public TMP_Text text;
    }

    [Header("창고 · 골드")]
    [SerializeField] private CRuntimeFacility_Storage _storage;
    [SerializeField] private CGoldManager _goldManager;

    [Header("광물 · 골드 텍스트")]
    [SerializeField] private List<OreTextEntry> _oreTexts = new List<OreTextEntry>();
    [SerializeField] private TMP_Text _goldText;

    [Header("골드 변화 연출")]
    [SerializeField] private float _goldCountSeconds = 0.6f;
    [SerializeField] private Color _goldGainColor = new Color(1f, 0.85f, 0.3f, 1f);
    [SerializeField] private Color _goldSpendColor = new Color(1f, 0.6f, 0.5f, 1f);

    private readonly List<int> _shownOreCounts = new List<int>();

    private int _targetGold = -1;
    private int _shownGold = -1;
    private int _countFromGold;
    private float _countStartTime;
    private Color _goldNormalColor;

    private void Awake()
    {
        _goldNormalColor = _goldText.color;

        for (int i = 0; i < _oreTexts.Count; i++)
        {
            _shownOreCounts.Add(-1);
        }
    }

    /// <summary>KYH : 값이 바뀐 재화만 글자 갱신</summary>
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
            entry.text.text = $"<size=24><color=#D9D9D9>{GroundOre.GetName(entry.ore)}</color></size>\n{DisplayFormat.Count(count)}";
        }
    }

    /// <summary>KYH : 골드가 바뀌면 이전 표시값에서 새 값까지 숫자를 굴리며 갱신 (늘면 금색 · 줄면 붉은색에서 원래 색으로 · 처음에는 바로 표시)</summary>
    private void RefreshGold()
    {
        int gold = _goldManager.GetGold();

        if (gold != _targetGold)
        {
            bool isFirst = _targetGold < 0;

            _countFromGold = isFirst ? gold : _shownGold;
            _targetGold = gold;
            _countStartTime = Time.unscaledTime;

            if (isFirst)
            {
                SetGoldText(gold);
                return;
            }
        }

        if (_shownGold == _targetGold)
        {
            _goldText.color = _goldNormalColor;
            return;
        }

        float t = _goldCountSeconds > 0f ? Mathf.Clamp01((Time.unscaledTime - _countStartTime) / _goldCountSeconds) : 1f;
        float eased = 1f - (1f - t) * (1f - t);
        int value = Mathf.RoundToInt(Mathf.Lerp(_countFromGold, _targetGold, eased));

        Color flashColor = _targetGold > _countFromGold ? _goldGainColor : _goldSpendColor;
        _goldText.color = Color.Lerp(flashColor, _goldNormalColor, t * t);

        if (value != _shownGold)
        {
            SetGoldText(value);
        }
    }

    private void SetGoldText(int gold)
    {
        _shownGold = gold;
        _goldText.text = $"{DisplayFormat.Count(gold)}G";
    }
}
