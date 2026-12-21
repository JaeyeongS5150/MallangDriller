using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class CRuntimeFacility : MonoBehaviour
{
    protected CFacilityDataStore _data;

    #region 프로퍼티

    public CFacilityDataStore Data => _data;

    #endregion

    /// <summary>
    /// BSU : 외부에서 초기화 호출용
    /// </summary>
    /// <param name="data"></param>
    public virtual void Initialize(CFacilityDataStore data)
    {
        _data = data;

        InitializeRuntimeData();
    }

    /// <summary>
    /// BSU : 상속받은 각 자식 클래스에서 초기화 방식 설정
    /// </summary>
    protected abstract void InitializeRuntimeData();

    /// <summary>
    /// BSU : 외부에서 데이터 집어넣는 용
    /// </summary>
    /// <param name="data"></param>
    public virtual void Input(CFacilityDataStore data)
    {
        _data = data;

        InputRuntimeData();
    }

    /// <summary>
    /// BSU : 상속받은 각 자식 클래스에서 데이터 인풋 방식 설정
    /// </summary>
    protected abstract void InputRuntimeData();
}
