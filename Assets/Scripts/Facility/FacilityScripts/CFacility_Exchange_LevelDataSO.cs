using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Facility_Exchange_LevelDataSO", menuName = "SO/Facility/LevelData/Exchange")]
public class CFacility_Exchange_LevelDataSO : ScriptableObject, IFacilityLevelDataSO<float>
{
	#region 인스펙터

	[SerializeField] private CFacility_Exchange_LevelData _exchangeLevelData;

	#endregion

	public float GetFacilityLevelData (int level)
	{
		return _exchangeLevelData.ReturnFacilityData (level);
	}
}
