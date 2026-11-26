using DG.Tweening;
using System;
using System.Collections.Generic;
using UnityEngine;

public class Part : MonoBehaviour
{
    private Vector3 screwDir;
    [HideInInspector]
    public List<GameObject> collidingObjects = new();

    private void Start()
    {
        Invoke(nameof(SetDefaultScrewDir), .5f);
    }

    private void SetDefaultScrewDir()
    {
        screwDir = collidingObjects[0].transform.position;
    }

    public void CheckScrews()
    {
        if (collidingObjects.Count != 0)
        {
            Debug.Log("Have Screw");
        }
        else
        {
            transform.parent = null;
            Destroy(GetComponent<MeshCollider>());
            GetComponent<Rigidbody>().isKinematic = false;
            transform.DOBlendableLocalMoveBy(screwDir, .5f)
                 .OnComplete(() =>
                {
                    Destroy(this);
                    Destroy(gameObject, 3);
                });

            Debug.Log("No Screw");

        }
    }

    public void UpdateScrewDirection()
    {
        if(collidingObjects.Count != 0)
            screwDir = collidingObjects[0].transform.position;
    }
    public bool CheckAnyCollision()
    {
        foreach (GameObject obj in collidingObjects)
        {
            if (obj)
                return true;
        }

        return false;
    }
}
