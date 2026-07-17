using SSB;
using UnityEngine;

public class GenderSelectButton : MonoBehaviour
{
    public void SelectMale(bool value)
    {
        GameContext.Instance.SelectedMale(value);
    }
}
