using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private GameObject Report;
    [SerializeField] private GameObject Divide;
    [SerializeField] private GameObject Explore;
    [SerializeField] private GameObject Event;

    public void OnReport()
    {
        Report.SetActive(true);
        Divide.SetActive(false);
        Explore.SetActive(false);
        Event.SetActive(false);
    }
    public void OnDivide()
    {
        Report.SetActive(false);
        Divide.SetActive(true);
        Explore.SetActive(false);
        Event.SetActive(false);
    }
    public void OnExplore()
    {
        Report.SetActive(false);
        Divide.SetActive(false);
        Explore.SetActive(true);
        Event.SetActive(false);
    }
    public void OnEvent()
    {
        Report.SetActive(false);
        Divide.SetActive(false);
        Explore.SetActive(false);
        Event.SetActive(true
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        );
    }
}
