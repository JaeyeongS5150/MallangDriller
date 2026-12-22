using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class CAlertUI : CFacilityPopupUIBase
{
	#region 인스펙터

	[SerializeField] private string _alert = "경고 표시할 문구를 입력해주세요";

	#endregion

	public void SetAlertText(string alert)
	{
		_alert = alert;
	}
}
