using DG.Tweening;
using System;
using System.Collections.Generic;
using UnityEngine;

public class ScrewBox : MonoBehaviour
{
    [HideInInspector]
    public Color color;
    public List<Transform> holesPos;
    [HideInInspector]
    public bool holesFilled;
    public MeshRenderer boxRenderer;
    private Vector3 initialPos;
    private int screwCollectedCount;

    private void Start()
    {
        initialPos = transform.position;
    }

    public void SetColor(Color _color)
    {
        color = _color;
        boxRenderer.material.color = _color;
    }

    public Transform GetHoleTarget()
    {
        Transform targetTra = holesPos[0];
        holesPos.RemoveAt(0);

        if (holesPos.Count == 0)
            holesFilled = true;

        return targetTra;
    }

    public void MoveScrewBoxUp()
    {
        screwCollectedCount++;

        if (holesFilled && screwCollectedCount == 3)
        {
            AudioManager.Instance.Play("BoxFilled");

            float yPos = transform.position.y;
            yPos += 5;
            transform.DOMoveY(yPos, 1).OnComplete(() =>
            {
                if (IsScrewsFinished())
                    FindFirstObjectByType<GameManager>().Win();
                else
                    FindFirstObjectByType<ScrewBoxSpawner>().SpawnScrewBox(initialPos);

                    Destroy(gameObject);
            });
        }
    }

    private bool IsScrewsFinished()
    {
        foreach (Screw screw in FindObjectsByType<Screw>(FindObjectsSortMode.None))
        {
            if(screw.color != Color.black)
                return false;
        }
        Debug.Log("IsScrewsFinished");
        return true;
    }
}