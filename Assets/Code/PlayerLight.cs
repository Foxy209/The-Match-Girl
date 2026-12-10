using System.Collections.Generic;
using UnityEngine;


public class PlayerLight : MonoBehaviour
{
    public enum Shape { Cone, Radius }

    
    public static readonly List<PlayerLight> Active = new List<PlayerLight>();

    [SerializeField] private Shape shape = Shape.Cone;
    [SerializeField] private Light unityLight;
    [SerializeField] private float range = 10f;
    [SerializeField, Range(1f, 179f)] private float coneAngle = 45f;
    [SerializeField] private LayerMask blockers = ~0;
    [SerializeField] private bool lit = true;
    [SerializeField] private float rangeMultiplier = 1f;

    public bool IsOn => isActiveAndEnabled && lit && (unityLight == null || unityLight.enabled);

    public float CurrentRange => (unityLight != null ? unityLight.range : range) * rangeMultiplier;

    public float CurrentAngle =>
        (shape == Shape.Cone && unityLight != null && unityLight.type == LightType.Spot) ? unityLight.spotAngle : coneAngle;

    
    public static bool AnyOn()
    {
        for (int i = 0; i < Active.Count; i++)
        {
            if (Active[i] != null && Active[i].IsOn) return true;
        }
        return false;
    }

    public void SetLit(bool value) { lit = value; }
    public void SetRangeMultiplier(float value) { rangeMultiplier = Mathf.Max(0f, value); }

    private void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
    private void OnDisable() { Active.Remove(this); }

   
    public bool Illuminates(Vector3 point, Transform ignoreRoot = null)
    {
        if (!IsOn) return false;

        Vector3 origin = transform.position;
        Vector3 toPoint = point - origin;
        float distance = toPoint.magnitude;

        if (distance > CurrentRange) return false;

        if (shape == Shape.Cone && distance > 0.01f)
        {
            float angle = Vector3.Angle(transform.forward, toPoint);
            if (angle > CurrentAngle * 0.5f) return false;
        }

        
        if (Physics.Linecast(origin, point, out RaycastHit hit, blockers, QueryTriggerInteraction.Ignore))
        {
            bool hitIsMonster = ignoreRoot != null && hit.transform.IsChildOf(ignoreRoot);
            if (!hitIsMonster) return false;
        }

        return true;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.9f);

        if (shape == Shape.Radius)
        {
            Gizmos.DrawWireSphere(transform.position, CurrentRange);
            return;
        }

        float half = CurrentAngle * 0.5f;
        Vector3 origin = transform.position;
        Vector3 left = Quaternion.AngleAxis(-half, transform.up) * transform.forward * CurrentRange;
        Vector3 right = Quaternion.AngleAxis(half, transform.up) * transform.forward * CurrentRange;
        Vector3 up = Quaternion.AngleAxis(-half, transform.right) * transform.forward * CurrentRange;
        Vector3 down = Quaternion.AngleAxis(half, transform.right) * transform.forward * CurrentRange;
        Gizmos.DrawRay(origin, left);
        Gizmos.DrawRay(origin, right);
        Gizmos.DrawRay(origin, up);
        Gizmos.DrawRay(origin, down);
    }
}
