using UnityEngine;

public class MoleAnimationRelay : MonoBehaviour
{
    public Mole moleScript;

    public void OnAnimationEnd(string stateName)
    {
        if (System.Enum.TryParse(stateName, out Mole.moleStates parsedState))
        {
            moleScript.OnAnimationEnd(parsedState);
        }
        else
        {
            Debug.LogWarning("Invalid state name in Animation Event: " + stateName);
        }
    }
}
