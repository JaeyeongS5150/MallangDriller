using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CFacillityUI_SelectOre : CFacilityPopupUI
{
	#region 인스펙터

	[Header("판매할 광물 선택 후 호출되는 UI")]
	[SerializeField] private EOre _ore;
	[SerializeField] private Button _up;
	[SerializeField] private Button _down;
	[SerializeField] private Button _sell;
	[SerializeField] private TMP_Text _mainText;
	[SerializeField] private TMP_Text _subText;

	[Header("재고가 0일때 호출할 알림 UI")]
	[SerializeField] private CAlertUI _alertUI;

	[Header("판매를 위한 데이터 연결")]
    [SerializeField] private CRuntimeFacility_Exchange _exchange;
    [SerializeField] private CRuntimeFacility_Storage _storage;
	[SerializeField] private CGoldManager _goldManager;

	#endregion

	#region 내부변수

	private string _oreName = "None";
	private int _sellAmount = 0;

	#endregion

	protected override void OpenCanvas()
    {

		switch (_ore)
		{
			case EOre.None:

				Debug.Log("광물 설정 오류, 확인 요망");

				_mainText.text = "Main : None";
				_subText.text = "Sub : None";

				break;

			case EOre.Coal:

                Debug.Log("광물이 석탄으로 설정됨, 확인 요망");

                _mainText.text = "Main : Coal";
                _subText.text = "Sub : Coal";

                break;

			case EOre.Copper:

				_oreName = "구리";

				break;

			case EOre.Iron:

                _oreName = "철";

                break;

			case EOre.Gold:

                _oreName = "금";

                break;

			case EOre.Diamond:

				_oreName = "다이아몬드";

				break;

			case EOre.Abyssite:

                _oreName = "심연석";

                break;

			default:

                Debug.Log("광물 설정 오류, 확인 요망");

                _mainText.text = "Main : None";
                _subText.text = "Sub : None";

                break;
		}

        _mainText.text = $"현재 {_oreName} 보유량 : {_storage.GetOreAmount(_ore)}";
        _subText.text = "판매할 갯수를 설정해주세요";

		_up.onClick.AddListener(UpAmount);
		_down.onClick.AddListener(DownAmount);
		_sell.onClick.AddListener(SellOre);

		_sellAmount = 0;

        base.OpenCanvas();
    }

	private void UpAmount()
	{
		if (_sellAmount < _storage.GetOreAmount(_ore))
		{
            _sellAmount += 1;

			_subText.text = $"현재 판매량 : {_sellAmount}";
        }

        else
        {
			_subText.text = "더 이상 판매할 수 없습니다! (보유량 초과)";
        }

    }

	private void DownAmount()
	{
        if (_sellAmount > 0)
        {
            _sellAmount -= 1;

            _subText.text = $"현재 판매량 : {_sellAmount}";
        }

        else
        {
            _subText.text = "판매량은 0 이상이어야 합니다";
        }
    }

	private void SellOre()
	{
		if ( _sellAmount > 0)
		{
			_subText.text = $"{_oreName} 을(를) {_sellAmount}개 판매하였습니다";
		}

		else
		{
			_subText.text = "판매량을 설정해주세요";
		}
	}
}
