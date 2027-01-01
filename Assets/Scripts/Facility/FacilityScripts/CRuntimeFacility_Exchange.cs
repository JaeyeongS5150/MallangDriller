using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CRuntimeFacility_Exchange : CRuntimeFacility
{
    #region 인스펙터

    [Header("데이터 연결 : 창고와 골드 매니저")]
    [SerializeField] private CRuntimeFacility_Storage _storage;
    [SerializeField] private CGoldManager _goldManager;

    [Header("광물 가격 설정")]
    [SerializeField, Min(0)] private int _copper;
    [SerializeField, Min(0)] private int _iron;
    [SerializeField, Min(0)] private int _gold;
    [SerializeField, Min(0)] private int _diamond;
    [SerializeField, Min(0)] private int _abyssite;

    #endregion

    #region 내부변수

    private Dictionary<EOre, CStorage_Data> _storageRuntimeData;

    #endregion

    protected override void InitializeRuntimeData()
    {
        _storageRuntimeData = _storage.GetStorageRuntimeData();
    }

    protected override void InputRuntimeData()
    {
        _storageRuntimeData = _storage.GetStorageRuntimeData();
    }

    public bool SellOre(EOre ore, int amount, bool playSound = true)
    {
        if (amount <= 0)
        {
            return false;
        }

        if (ore == EOre.None || ore == EOre.Coal)
        {
            Debug.Log($"잘못된 광물 판매 : {ore}");
            return false;
        }

        if (_storage.RemoveOre(ore, amount))
        {
            int earn = CalculateEarnGold(ore, amount);
            _goldManager.EarnGold(earn);

            if (playSound && AudioManager.HasInstance)
            {
                AudioManager.Instance.PlaySell();
            }

            return true;
        }

        return false;
    }

    public int GetOreUnitPrice(EOre ore)
    {
        switch (ore)
        {
            case EOre.Copper:
                return _copper;

            case EOre.Iron:
                return _iron;

            case EOre.Gold:
                return _gold;

            case EOre.Diamond:
                return _diamond;

            case EOre.Abyssite:
                return _abyssite;

            default:
                return 0;
        }
    }

    /// <summary>
    /// ExchangeData가 기본값 100(100%) 기준, 레벨당 +7.5씩 증가하는 구조에 맞춘 판매 배율 반환
    /// </summary>
    public float GetSaleRate()
    {
        if (_data == null)
        {
            return 1f;
        }

        return Mathf.Max(0f, _data.ExchangeData * 0.01f);
    }

    public int CalculateEarnGold(EOre ore, int amount)
    {
        if (amount <= 0)
        {
            return 0;
        }

        int price = GetOreUnitPrice(ore);
        float saleRate = GetSaleRate();

        return Mathf.FloorToInt(price * amount * saleRate);
    }
}