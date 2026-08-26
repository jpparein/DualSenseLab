using UnityEngine;

[DefaultExecutionOrder(10000)]
public sealed class ThirdPersonCameraSafety : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Transform cameraTarget;
    [SerializeField, Min(0.1f)] private float minimumDistance = 0.8f;
    [SerializeField, Min(0.01f)] private float cameraRadius = 0.12f;
    [SerializeField] private LayerMask obstacleLayers = ~0;

    public void Configure(Transform playerTransform, Transform targetTransform, LayerMask layers)
    {
        player = playerTransform;
        cameraTarget = targetTransform;
        obstacleLayers = layers;
    }

    private void LateUpdate()
    {
        if (player == null || cameraTarget == null)
            return;

        Vector3 focus = cameraTarget.position;
        Vector3 offset = transform.position - focus;
        if (offset.sqrMagnitude >= minimumDistance * minimumDistance)
            return;

        Vector3 baseDirection = offset.sqrMagnitude > 0.0025f
            ? offset.normalized
            : -player.forward;

        Vector3[] directions =
        {
            baseDirection,
            Quaternion.AngleAxis(30f, Vector3.up) * baseDirection,
            Quaternion.AngleAxis(-30f, Vector3.up) * baseDirection,
            Quaternion.AngleAxis(60f, Vector3.up) * baseDirection,
            Quaternion.AngleAxis(-60f, Vector3.up) * baseDirection,
            Quaternion.AngleAxis(-25f, player.right) * baseDirection,
            Quaternion.AngleAxis(-40f, player.right) * baseDirection
        };

        foreach (Vector3 direction in directions)
        {
            Vector3 normalizedDirection = direction.normalized;
            Vector3 candidate = focus + normalizedDirection * minimumDistance;
            if (!IsPathClear(focus, normalizedDirection, candidate))
                continue;

            transform.position = candidate;
            transform.rotation = Quaternion.LookRotation(focus - candidate, Vector3.up);
            return;
        }
    }

    private bool IsPathClear(Vector3 origin, Vector3 direction, Vector3 candidate)
    {
        RaycastHit[] hits = Physics.SphereCastAll(
            origin, cameraRadius, direction, minimumDistance, obstacleLayers,
            QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null || hit.collider.transform.IsChildOf(player))
                continue;
            return false;
        }

        Collider[] overlaps = Physics.OverlapSphere(
            candidate, cameraRadius, obstacleLayers, QueryTriggerInteraction.Ignore);
        foreach (Collider overlap in overlaps)
        {
            if (overlap == null || overlap.transform.IsChildOf(player))
                continue;
            return false;
        }

        return true;
    }
}
