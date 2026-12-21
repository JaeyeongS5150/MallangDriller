using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CFacilityUIManager : MonoBehaviour
{
    [SerializeField] private List<CFacilityPopupUI> _uI;

    public void InitializeUIManager()
    {
        for (int i = 0; i < _uI.Count; i++)
        {
            _uI[i].EnablePopup();
        }
    }

    public void DisableManager()
    {
        for (int i = 0; i < _uI.Count; i++)
        {
            _uI[i].DisablePopup();
        }
    }
}
