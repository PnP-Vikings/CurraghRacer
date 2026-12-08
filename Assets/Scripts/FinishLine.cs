using UnityEngine;

public class FinishLine : MonoBehaviour
{
    public FinishMenu finishMenu;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Camera finishCamera;
    
     private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<ShipMovement>() != null)
        {
            ShipMovement ship = other.GetComponent<ShipMovement>();
            RaceManager.Instance.ShipFinished(ship);
            ship.SetRaceStarted(false);
            RaceManager.Instance.IsRaceFinished();

            if (ship.isPlayerShip && mainCamera != null && finishCamera != null)
            {
                mainCamera.gameObject.SetActive(false);
                finishCamera.gameObject.SetActive(true);
            }
        }
        
    }
}
