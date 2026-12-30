using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 출격 결과 · 정산 팝업 (종료 사유 → 가동 시간 · 도달 깊이 · 최고 기록 → 획득 광물 → 버려진 광물 → 예상 수익 → 확인 · 내용에 맞춰 창 높이 조절)</summary>
public class SettlementPopup : PopupBase
{
    private const float PaddingTop = 36f;
    private const float PaddingBottom = 40f;
    private const float TitleHeight = 64f;
    private const float SectionGap = 32f;
    private const float SectionTitleHeight = 52f;
    private const float TotalHeight = 60f;
    private const float ButtonGap = 20f;
    private const float ButtonHeight = 80f;

    private static readonly Color LabelValueColor = Color.white;
    private static readonly Color RecordColor = new Color(1f, 0.85f, 0.3f, 1f);
    private static readonly Color EmptyColor = new Color(0.6f, 0.6f, 0.6f, 1f);
    private static readonly Color DiscardColor = new Color(1f, 0.4f, 0.35f, 1f);

    [Header("창 · 제목 · 중간 제목")]
    [SerializeField] private RectTransform _window;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _oreSectionTitle;
    [SerializeField] private TMP_Text _discardSectionTitle;

    [Header("줄 견본 (복제해서 사용)")]
    [SerializeField] private SettlementRow _rowTemplate;

    [Header("예상 수익 · 확인 버튼")]
    [SerializeField] private TMP_Text _totalText;
    [SerializeField] private Button _confirmButton;

    private readonly List<SettlementRow> _rows = new List<SettlementRow>();

    private Action _onConfirmed;
    private int _usedRows;
    private float _cursor;

    /// <summary>KYH : 정산 중에는 ESC로 닫히지 않음 (확인 버튼으로만 진행)</summary>
    public override bool CanCloseWithEscape => false;

    private void Awake()
    {
        _confirmButton.onClick.AddListener(HandleConfirmClicked);
        _rowTemplate.gameObject.SetActive(false);
    }

    /// <summary>KYH : 출격 결과와 확인 시 실행할 동작 설정 (discardedCounts : 창고가 가득 차 버린 광물별 수량 · 없으면 "없음")</summary>
    public void Setup(RunResult result, IReadOnlyDictionary<OreType, int> oreCounts, Action onConfirmed, IReadOnlyDictionary<OreType, int> discardedCounts = null)
    {
        BeginLayout();

        _titleText.text = GetEndReasonText(result.EndReason);
        PlaceText(_titleText, TitleHeight);

        AddStatRows(result);

        _cursor += SectionGap;
        PlaceText(_oreSectionTitle, SectionTitleHeight);
        long expectedGold = AddOreRows(oreCounts);

        _cursor += SectionGap;
        PlaceText(_discardSectionTitle, SectionTitleHeight);
        AddDiscardRows(discardedCounts);

        _cursor += SectionGap;
        _totalText.text = $"예상 수익 : {DisplayFormat.Count(expectedGold)}G";
        PlaceText(_totalText, TotalHeight);

        _cursor += ButtonGap;
        Place((RectTransform)_confirmButton.transform, ButtonHeight);

        EndLayout();

        _onConfirmed = onConfirmed;
        _confirmButton.interactable = true;
    }

    protected override void OnClose()
    {
        _onConfirmed = null;
    }

    #region ==== 줄 구성 ====

    private void AddStatRows(RunResult result)
    {
        AddRow(null, false, "가동 시간", DisplayFormat.PlayTime(result.PlayTimeSeconds), LabelValueColor);
        AddRow(null, false, "도달 깊이", $"{DisplayFormat.Meter(result.ReachedDepth)} m", LabelValueColor);
        AddRow(null, false, "최고 기록", $"{DisplayFormat.Meter(result.HighestDepth)} m{(result.IsNewRecord ? " (갱신!)" : string.Empty)}", result.IsNewRecord ? RecordColor : LabelValueColor);
    }

    /// <summary>KYH : 획득 광물 줄 (보너스 포함 최종 수량 · 보너스 해금 시 수량 아래 정산식) · 예상 수익 반환 (석탄은 연료로 쓰여 제외)</summary>
    private long AddOreRows(IReadOnlyDictionary<OreType, int> oreCounts)
    {
        float saleRate = GetSaleRate();
        long expectedGold = 0;
        bool hasOre = false;

        foreach (OreType ore in GroundOre.StorageOreTypes)
        {
            int amount = GetAmount(oreCounts, ore);

            if (amount <= 0)
            {
                continue;
            }

            hasOre = true;

            int bonusAmount = OreBonus.Apply(ore, amount);
            float bonusMultiplier = OreBonus.GetMultiplier(ore);

            // 기본가 x 판매 배율 · 광물별 버림
            expectedGold += Mathf.FloorToInt(OreCatalog.GetPrice(ore) * bonusAmount * saleRate);

            string sub = OreBonus.IsUnlocked && bonusMultiplier > 1f
                ? $"{DisplayFormat.Count(amount)} x {bonusMultiplier.ToString("0.##", CultureInfo.InvariantCulture)}"
                : null;

            AddRow(OreCatalog.GetSprite(ore), false, OreCatalog.GetName(ore), $"{DisplayFormat.Count(bonusAmount)}개", LabelValueColor, sub);
        }

        if (!hasOre)
        {
            AddRow(null, false, "없음", string.Empty, EmptyColor);
        }

        return expectedGold;
    }

    /// <summary>KYH : 버려진 광물 줄 (획득 광물과 같은 모양 · 흐린 아이콘과 빨간 X · 빨간 수량)</summary>
    private void AddDiscardRows(IReadOnlyDictionary<OreType, int> discardedCounts)
    {
        bool hasDiscard = false;

        foreach (OreType ore in GroundOre.StorageOreTypes)
        {
            int amount = GetAmount(discardedCounts, ore);

            if (amount <= 0)
            {
                continue;
            }

            hasDiscard = true;
            AddRow(OreCatalog.GetSprite(ore), true, OreCatalog.GetName(ore), $"{DisplayFormat.Count(amount)}개", DiscardColor);
        }

        if (!hasDiscard)
        {
            AddRow(null, false, "없음", string.Empty, EmptyColor);
        }
    }

    /// <summary>KYH : 쉬고 있는 줄을 꺼내 (없으면 견본 복제) 내용 설정 후 현재 위치에 배치</summary>
    private void AddRow(Sprite icon, bool isDiscarded, string label, string value, Color valueColor, string sub = null)
    {
        if (_usedRows >= _rows.Count)
        {
            _rows.Add(Instantiate(_rowTemplate, _rowTemplate.transform.parent));
        }

        SettlementRow row = _rows[_usedRows++];
        row.gameObject.SetActive(true);

        float height = row.Setup(icon, isDiscarded, label, value, valueColor, sub);
        row.PlaceAt(_cursor);
        _cursor += height;
    }

    #endregion ==== 줄 구성 ====

    #region ==== 배치 ====

    private void BeginLayout()
    {
        _usedRows = 0;
        _cursor = PaddingTop;
    }

    /// <summary>KYH : 쓰지 않은 줄을 끄고 내용 높이에 맞춰 창 크기 조절</summary>
    private void EndLayout()
    {
        for (int i = _usedRows; i < _rows.Count; i++)
        {
            _rows[i].gameObject.SetActive(false);
        }

        _cursor += PaddingBottom;
        _window.sizeDelta = new Vector2(_window.sizeDelta.x, _cursor);
    }

    private void PlaceText(TMP_Text text, float height)
    {
        Place(text.rectTransform, height);
    }

    /// <summary>KYH : 창 위쪽 기준 현재 위치에 높이만큼 배치하고 다음 위치로</summary>
    private void Place(RectTransform rect, float height)
    {
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -_cursor);
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
        _cursor += height;
    }

    #endregion ==== 배치 ====

    #region ==== 결과 문구 ====

    /// <summary>KYH : 종료 사유 표시 문구</summary>
    private static string GetEndReasonText(RunEndReason reason)
    {
        switch (reason)
        {
            case RunEndReason.ManualReturn:
                return "수동 귀환";
            case RunEndReason.FuelEmpty:
                return "연료 소진";
            case RunEndReason.GoalReached:
                return "목표 깊이 도달";
            default:
                return reason.ToString();
        }
    }

    /// <summary>KYH : 교환소 레벨에 따른 판매 배율 (교환소 수치 x 0.01 · 100이면 1배)</summary>
    private static float GetSaleRate()
    {
        CFacilityManager facilityManager = FindObjectOfType<CFacilityManager>();

        if (facilityManager == null || facilityManager.Data == null)
        {
            return 1f;
        }

        return facilityManager.Data.ExchangeData * 0.01f;
    }

    private static int GetAmount(IReadOnlyDictionary<OreType, int> oreCounts, OreType ore)
    {
        return oreCounts != null && oreCounts.TryGetValue(ore, out int amount) ? amount : 0;
    }

    #endregion ==== 결과 문구 ====

    /// <summary>KYH : 확인 : 버튼을 잠그고 팝업을 닫은 뒤 설정된 동작을 한 번만 실행</summary>
    private void HandleConfirmClicked()
    {
        Action onConfirmed = _onConfirmed;

        _confirmButton.interactable = false;
        Close();
        onConfirmed?.Invoke();
    }
}
