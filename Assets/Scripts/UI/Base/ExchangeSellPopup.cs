using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 교환소 건물 클릭 시 여는 팝업 (광물별 수량 판매 · 모두 판매 · 퀘스트 게시판으로 화면 전환)</summary>
public class ExchangeSellPopup : MonoBehaviour, IEscapeLayer
{
    [Header("교환소 건물 · 팝업")]
    [SerializeField] private FacilityBuildingClickTarget _exchangeBuilding;
    [SerializeField] private GameObject _popupRoot;
    [SerializeField] private Button _dimButton;

    // 퀘스트 게시판이 열려 있는 동안 숨기는 교환소 화면
    [SerializeField] private GameObject _contentRoot;
    [SerializeField] private BasePopupGroup _popupGroup;

    [Header("광물 줄 · 모두 판매")]
    [SerializeField] private List<ExchangeOreRow> _rows = new List<ExchangeOreRow>();
    [SerializeField] private TMP_Text _totalText;
    [SerializeField] private Button _sellAllButton;

    [Header("창고 · 교환소")]
    [SerializeField] private CRuntimeFacility_Storage _storage;
    [SerializeField] private CRuntimeFacility_Exchange _exchange;

    [Header("퀘스트 게시판")]
    [SerializeField] private Button _questButton;
    [SerializeField] private CQuestBoardUI _questBoardUI;
    [SerializeField] private GameObject _questBoardRoot;

    private bool _wasQuestBoardOpen;

    /// <summary>KYH : 교환소 팝업이 열려 있는지</summary>
    public bool IsOpen => _popupRoot.activeSelf;

    private void Awake()
    {
        _popupRoot.SetActive(false);
    }

    private void OnEnable()
    {
        _exchangeBuilding.OnClicked += Open;
        _dimButton.onClick.AddListener(Close);
        _sellAllButton.onClick.AddListener(HandleSellAllClicked);
        _questButton.onClick.AddListener(HandleQuestClicked);

        foreach (ExchangeOreRow row in _rows)
        {
            row.OnSellRequested += HandleSellRequested;
        }
    }

    private void OnDisable()
    {
        _exchangeBuilding.OnClicked -= Open;
        _dimButton.onClick.RemoveListener(Close);
        _sellAllButton.onClick.RemoveListener(HandleSellAllClicked);
        _questButton.onClick.RemoveListener(HandleQuestClicked);

        if (PopupManager.HasInstance)
        {
            PopupManager.Instance.RemoveSceneLayer(this);
        }

        foreach (ExchangeOreRow row in _rows)
        {
            row.OnSellRequested -= HandleSellRequested;
        }
    }

    /// <summary>KYH : 퀘스트 게시판이 열리면 교환소 화면 숨김 / 닫히면 다시 보이고 납품으로 줄어든 보유량 반영</summary>
    private void Update()
    {
        if (!IsOpen)
        {
            return;
        }

        bool isQuestBoardOpen = _questBoardRoot.activeSelf;

        if (isQuestBoardOpen == _wasQuestBoardOpen)
        {
            return;
        }

        _wasQuestBoardOpen = isQuestBoardOpen;
        _contentRoot.SetActive(!isQuestBoardOpen);

        if (!isQuestBoardOpen)
        {
            Refresh();
        }
    }

    #region ==== 열기 · 닫기 ====

    /// <summary>KYH : 교환소 팝업 열기 (다른 시설 팝업은 먼저 닫음)</summary>
    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        _popupGroup.CloseAll();
        _popupRoot.SetActive(true);
        _contentRoot.SetActive(true);
        PopupManager.Instance.PushSceneLayer(this);
        _wasQuestBoardOpen = false;
        Refresh();

        if (AudioManager.HasInstance && !FadeUI.IsTransitioning)
        {
            AudioManager.Instance.PlayPopupOpen();
        }
    }

    /// <summary>KYH : 교환소 팝업 닫기 (위에 떠 있는 퀘스트 게시판도 함께 닫음)</summary>
    public void Close()
    {
        bool wasOpen = IsOpen;

        if (_questBoardRoot.activeSelf)
        {
            _questBoardUI.HideBoard();
        }

        _popupRoot.SetActive(false);

        if (PopupManager.HasInstance)
        {
            PopupManager.Instance.RemoveSceneLayer(this);
        }

        if (wasOpen && AudioManager.HasInstance && !FadeUI.IsTransitioning)
        {
            AudioManager.Instance.PlayPopupClose();
        }
    }

    /// <summary>KYH : ESC : 퀘스트 게시판 → 교환소 팝업 순서로 하나씩 닫기</summary>
    public void HandleEscape()
    {
        if (!IsOpen)
        {
            return;
        }

        if (_questBoardRoot.activeSelf)
        {
            _questBoardUI.HideBoard();
            return;
        }

        Close();
    }

    #endregion ==== 열기 · 닫기 ====

    #region ==== 판매 ====

    private void HandleSellRequested(EOre ore, int amount)
    {
        _exchange.SellOre(ore, amount);
        Refresh();
    }

    /// <summary>KYH : 받을 골드를 보여 주는 확인 팝업 → 예를 누르면 가진 광물 모두 판매</summary>
    private void HandleSellAllClicked()
    {
        int total = GetTotalEarn();

        if (total <= 0)
        {
            return;
        }

        PopupManager.Instance.Open<ComfirmPopup>().Setup($"가진 광물을 모두 판매할까요?\n받을 골드 : {DisplayFormat.Count(total)}G", SellAll);
    }

    private void SellAll()
    {
        bool hasSold = false;

        foreach (EOre ore in GroundOre.StorageOres)
        {
            int owned = _storage.GetOreAmount(ore);

            if (owned > 0)
            {
                if (_exchange.SellOre(ore, owned, false))
                {
                    hasSold = true;
                }
            }
        }   

        if (hasSold && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlaySell();
        }

        Refresh();
    }

    private void HandleQuestClicked()
    {
        _questBoardUI.ToggleBoard();
    }

    #endregion ==== 판매 ====

    #region ==== 표시 ====

    /// <summary>KYH : 광물 줄마다 보유량 반영 · 모두 팔 때 받을 골드 갱신</summary>
    private void Refresh()
    {
        foreach (ExchangeOreRow row in _rows)
        {
            row.Bind(_storage.GetOreAmount(row.Ore), _exchange.CalculateEarnGold);
        }

        int total = GetTotalEarn();

        _totalText.text = DisplayFormat.Gold(total);
        _sellAllButton.interactable = total > 0;
    }

    private int GetTotalEarn()
    {
        int total = 0;

        foreach (EOre ore in GroundOre.StorageOres)
        {
            total += _exchange.CalculateEarnGold(ore, _storage.GetOreAmount(ore));
        }

        return total;
    }

    #endregion ==== 표시 ====
}
