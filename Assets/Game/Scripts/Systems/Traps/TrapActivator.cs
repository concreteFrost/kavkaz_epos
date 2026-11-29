using UnityEngine;

public class TrapActivator : MonoBehaviour
{

    [SerializeField] BaseTrap trap;

    private void Awake()
    {
        // Агент без Rigidbody тоже должен вызывать события триггера.
        if (GetComponent<Collider>().attachedRigidbody != null) return;

        Rigidbody body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.GetComponentInParent<IDamagable>()!=null)
        {
   
            if (trap.wasActivated) return;

            trap.Activate();    
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(.5f, .5f, 0f, 0.3f);

        Matrix4x4 oldMatrix = Gizmos.matrix;

        Gizmos.matrix = Matrix4x4.TRS(
            transform.position,
            transform.rotation,
            transform.lossyScale);

        Gizmos.DrawCube(Vector3.zero, Vector3.one);

        Gizmos.matrix = oldMatrix;
    }
}
