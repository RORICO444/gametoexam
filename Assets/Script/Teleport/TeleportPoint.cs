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
        StartCoroutine(Start());
        SaveManager.Instance.SaveGame();

    }

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(1.5f);
    }
}
