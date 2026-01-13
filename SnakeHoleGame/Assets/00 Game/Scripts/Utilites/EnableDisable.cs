using UnityEngine;

public class EnableDisable : MonoBehaviour
{
   
    public GameObject emptyObject;
    public bool isReverse;
    public void OnDisable()
    {
        emptyObject.SetActive(isReverse);
    }

    public void OnEnable()
    {
        emptyObject.SetActive(!isReverse);
    }
}