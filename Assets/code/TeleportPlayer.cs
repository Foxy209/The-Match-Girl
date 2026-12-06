using UnityEngine;


public class TeleportPlayer : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Transform destination;
    [SerializeField] private bool teleportOnEnable = false;

    private void OnEnable()
    {
        if (teleportOnEnable) Teleport();
    }

    public void Teleport()
    {
        if (player == null || destination == null) return;
        
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        player.SetPositionAndRotation(destination.position, destination.rotation);
        Physics.SyncTransforms();

        if (cc != null) cc.enabled = true;
    }
}
