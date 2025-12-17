using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TeleportPoint : MonoBehaviour, Interactable
{
    public SceneLoadEventSO loadEventSO;
    public GameSceneSO sceneToGo;
    public Vector3 positionToGo;
    public void Interact()
    {
        Debug.Log("Teleport");
        
        loadEventSO.RaiseLoadRequest(sceneToGo, positionToGo, true);
    }
}
