using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ClimbableLadder : MonoBehaviour
{
    public float climbSpeed = 5.2f;

    void Awake()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other == null) return;
        FirstPersonController fps = other.GetComponentInParent<FirstPersonController>();
        if (fps != null) fps.SetLadderState(true, this);
    }

    void OnTriggerExit(Collider other)
    {
        if (other == null) return;
        FirstPersonController fps = other.GetComponentInParent<FirstPersonController>();
        if (fps != null) fps.SetLadderState(false, this);
    }
}
