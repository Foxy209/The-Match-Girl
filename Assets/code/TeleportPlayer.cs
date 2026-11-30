using UnityEngine;

/// <summary>
/// Перемещает игрока в точку. Два способа использования:
/// 1) вызвать Teleport() из UnityEvent (например, из TriggerZone);
/// 2) включить Teleport On Enable: тогда телепорт происходит, когда объект с этим скриптом включают.
/// </summary>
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

        // CharacterController перебивает ручное перемещение, поэтому его на момент переноса выключаем
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        player.SetPositionAndRotation(destination.position, destination.rotation);
        Physics.SyncTransforms();

        if (cc != null) cc.enabled = true;
    }
}
