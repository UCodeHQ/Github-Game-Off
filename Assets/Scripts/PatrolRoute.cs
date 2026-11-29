using UnityEngine;

[DisallowMultipleComponent]
public sealed class PatrolRoute : MonoBehaviour
{
    public Vector3[] points = System.Array.Empty<Vector3>();
    public float speed = 1.4f;

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        for (int i = 0; i < points.Length; i++)
        {
            Gizmos.DrawSphere(points[i] + Vector3.up * 0.1f, 0.15f);
            Gizmos.DrawLine(points[i] + Vector3.up * 0.1f, points[(i + 1) % points.Length] + Vector3.up * 0.1f);
        }
    }
}
