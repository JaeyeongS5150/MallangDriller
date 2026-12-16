using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CTest_StorageUI : MonoBehaviour
{
    [SerializeField] private CGoldManager _gold;

    [SerializeField] private Button _addCopper;
    [SerializeField] private Button _removeCopper;
    [SerializeField] private Button _addIron;
    [SerializeField] private Button _removeIron;
    [SerializeField] private Button _addGold;
    [SerializeField] private Button _removeGold;
    [SerializeField] private Button _addDiamond;
    [SerializeField] private Button _removeDiamond;
    [SerializeField] private Button _addAbyssite;
    [SerializeField] private Button _removeAbyssite;

    [SerializeField] private int _copperPrice;
    [SerializeField] private int _ironPrice;
    [SerializeField] private int _goldPrice;
    [SerializeField] private int _diamondPrice;
    [SerializeField] private int _abyssitePrice;

    private CRuntimeFacility_Storage _storage;
    private EOre _ore = EOre.None;

    private void Awake()
    {
        _addCopper.onClick.AddListener(OnClickAddCopper);
        _removeCopper.onClick.AddListener(OnClickRemoveCopper);

        _addIron.onClick.AddListener(OnClickAddIron);
        _removeIron.onClick.AddListener(OnClickRemoveIron);

        _addGold.onClick.AddListener(OnClickAddGold);
        _removeGold.onClick.AddListener(OnClickRemoveGold);

        _addDiamond.onClick.AddListener(OnClickAddDiamond);
        _removeDiamond.onClick.AddListener(OnClickRemoveDiamond);

        _addAbyssite.onClick.AddListener(OnClickAddAbyssite);
        _removeAbyssite.onClick.AddListener(OnClickRemoveAbyssite);
    }

    public void InputStorageRuntimeData(CRuntimeFacility_Storage storage)
    {
        _storage = storage;
    }

    private void OnClickAddCopper()
    {
        _ore = EOre.Copper;

        if (_gold.GetGold() >= _copperPrice)
        {
            if (_storage.AddOre(_ore))
            {
                _gold.UseGold(_copperPrice);

                Debug.Log($"광물 구매 : {_ore}를 구매하였습니다 => 골드 {_copperPrice} 사용");
            }
        }
        else
        {
            Debug.Log($"{_ore}를 사기에는 골드가 부족합니다");
        }
    }

    private void OnClickRemoveCopper()
    {
        _ore = EOre.Copper;

        if (_storage.RemoveOre(_ore))
        {
            _gold.EarnGold(_copperPrice);
        }
        else
        {
            Debug.Log($"현재 {_ore} 보유량이 0입니다");
        }
    }

    private void OnClickAddIron()
    {
        _ore = EOre.Iron;

        if (_gold.GetGold() >= _ironPrice)
        {
            if (_storage.AddOre(_ore))
            {
                _gold.UseGold(_ironPrice);

                Debug.Log($"광물 구매 : {_ore}를 구매하였습니다 => 골드 {_ironPrice} 사용");
            }
        }
        else
        {
            Debug.Log($"{_ore}를 사기에는 골드가 부족합니다");
        }
    }

    private void OnClickRemoveIron()
    {
        _ore = EOre.Iron;

        if (_storage.RemoveOre(_ore))
        {
            _gold.EarnGold(_ironPrice);
        }
        else
        {
            Debug.Log($"현재 {_ore} 보유량이 0입니다");
        }
    }

    private void OnClickAddGold()
    {
        _ore = EOre.Gold;

        if (_gold.GetGold() >= _goldPrice)
        {
            if (_storage.AddOre(_ore))
            {
                _gold.UseGold(_goldPrice);

                Debug.Log($"광물 구매 : {_ore}를 구매하였습니다 => 골드 {_goldPrice} 사용");
            }
        }
        else
        {
            Debug.Log($"{_ore}를 사기에는 골드가 부족합니다");
        }
    }

    private void OnClickRemoveGold()
    {
        _ore = EOre.Gold;

        if (_storage.RemoveOre(_ore))
        {
            _gold.EarnGold(_goldPrice);
        }
        else
        {
            Debug.Log($"현재 {_ore} 보유량이 0입니다");
        }
    }

    private void OnClickAddDiamond()
    {
        _ore = EOre.Diamond;

        if (_gold.GetGold() >= _diamondPrice)
        {
            if (_storage.AddOre(_ore))
            {
                _gold.UseGold(_diamondPrice);

                Debug.Log($"광물 구매 : {_ore}를 구매하였습니다 => 골드 {_diamondPrice} 사용");
            }
        }
        else
        {
            Debug.Log($"{_ore}를 사기에는 골드가 부족합니다");
        }
    }

    private void OnClickRemoveDiamond()
    {
        _ore = EOre.Diamond;

        if (_storage.RemoveOre(_ore))
        {
            _gold.EarnGold(_diamondPrice);
        }
        else
        {
            Debug.Log($"현재 {_ore} 보유량이 0입니다");
        }
    }

    private void OnClickAddAbyssite()
    {
        _ore = EOre.Abyssite;

        if (_gold.GetGold() >= _abyssitePrice)
        {
            if (_storage.AddOre(_ore))
            {
                _gold.UseGold(_abyssitePrice);

                Debug.Log($"광물 구매 : {_ore}를 구매하였습니다 => 골드 {_abyssitePrice} 사용");
            }
        }

        else
        {
            Debug.Log($"{_ore}를 사기에는 골드가 부족합니다");
        }
    }

    private void OnClickRemoveAbyssite()
    {
        _ore = EOre.Abyssite;

        if (_storage.RemoveOre(_ore))
        {
            _gold.EarnGold(_abyssitePrice);
        }
        else
        {
            Debug.Log($"현재 {_ore} 보유량이 0입니다");
        }
    }
}