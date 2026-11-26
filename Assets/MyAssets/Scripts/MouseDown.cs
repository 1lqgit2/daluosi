using UnityEngine;

public class MouseDown : MonoBehaviour
{
    private void Awake()
    {
        GetComponent<BoxCollider>().size = new Vector3(.5f, .5f, .23f);
    }
    public void MouseDownRay()
    {
        Debug.Log("Mouse Down");

        GetComponentInParent<Screw>().MouseDown();
    }

    private void OnMouseDown()
    {
        Debug.Log("Mouse Down");

        GetComponentInParent<Screw>().MouseDown();
    }
}
