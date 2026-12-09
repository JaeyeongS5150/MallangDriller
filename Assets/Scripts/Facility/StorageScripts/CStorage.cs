using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EOre
{
    None,
    Coal,
    Copper,
    Iron,
    Gold,
    Diamond,
    Abyssite
}

public class CStorage : MonoBehaviour
{
    private Dictionary<EOre, (int, int)> _storage;

    public void SetMaximum(Dictionary<EOre, int> maximum)
    {

    }
}
