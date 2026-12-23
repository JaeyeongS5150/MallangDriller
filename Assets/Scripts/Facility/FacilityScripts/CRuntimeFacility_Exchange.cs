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

    public void SellOre(EOre ore, int amount)
    {
        int price = 0;

        switch (ore)
        {
            case EOre.None:

                Debug.Log("잘못된 광물 판매 : None");
                price = 0;

                break;

            case EOre.Coal:

                Debug.Log("잘못된 광물 판매 : Coal");
                price = 0;

                break;

            case EOre.Copper:

                price = _copper;

                break;

            case EOre.Iron:

                price = _iron;

                break;

            case EOre.Gold:

                price = _gold;

                break;

            case EOre.Diamond:

                price = _diamond;

                break;

            case EOre.Abyssite:

                price = _abyssite;

                break;

            default:

                Debug.Log("잘못된 광물 판매 : default");
                price = 0;

                break;
        }

        if (_storage.RemoveOre(ore, amount))
        {
            float saleRate = _data.ExchangeData * 0.01f + 1;

            int earn = (int) (price * amount * saleRate);

            _goldManager.EarnGold(earn);
        }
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

    public int CalculateEarnGold(EOre ore, int amount)
    {
        if (amount <= 0)
        {
            return 0;
        }

        int price = GetOreUnitPrice(ore);
        float saleRate = 1f;

        if (_data != null)
        {
            saleRate = _data.ExchangeData * 0.01f + 1f;
        }

        return Mathf.FloorToInt(price * amount * saleRate);
    }
}
