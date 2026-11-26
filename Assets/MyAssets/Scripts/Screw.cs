using DG.Tweening;
using System;
using System.Collections.Generic;
using UnityEngine;
using RDG;

public class Screw : MonoBehaviour
{
    public Color color;
    public bool isMoving;

    public void MouseDown()
    {
        if (isMoving)
            return;

        Vibration.Vibrate(50);
        AudioManager.Instance.Play("Tap");

        foreach (ScrewBox screwBox in FindObjectsByType<ScrewBox>(FindObjectsSortMode.None))
        {
            if(!screwBox.holesFilled && screwBox.color == color)
            {
                Transform targetTra = screwBox.GetHoleTarget();
                MoveScrewToTargetPos(targetTra, screwBox);
                color = Color.black;
                break;
            }
        }

        if(isMoving == false) // No Screw Box Found
        {
            ExtraScrewPanel extraScrewPanel = FindFirstObjectByType<ExtraScrewPanel>();

            if (extraScrewPanel.holesFilled)
            {
                FindFirstObjectByType<GameManager>().Retry();
                return;
            }

            Transform targetTra = extraScrewPanel.GetHoleTarget(this);
            MoveScrewToTargetPos(targetTra, null);
        }
    }

    private void MoveScrewToTargetPos(Transform targetTra, ScrewBox screwBox)
    {
        isMoving = true;
        transform.parent = null;

        GetComponentInChildren<PartDetector>().ScrewRemoved();

        transform.DOLocalRotate(new Vector3(0, -900, 0), .5f, RotateMode.LocalAxisAdd);
        transform.DOBlendableMoveBy(transform.up * 1.2f, .5f).OnComplete(() =>
        {
            CheckParts();

            transform.DORotate(new Vector3(90, 60, -120), .5f);
            transform.DOMove(targetTra.position, 1)
                     .OnComplete(() =>
                     {
                         AudioManager.Instance.Play("ScrewSet");

                         transform.parent = targetTra;

                         if(screwBox)
                             screwBox.MoveScrewBoxUp();
                     });
        });
    }

    private void CheckParts()
    {
        foreach(Part part in FindObjectsByType<Part>(FindObjectsSortMode.None))
        {
            part.CheckScrews();
        }
    }

    public void SetColor(Color _color)
    {
        color = _color;
        GetComponentInChildren<MeshRenderer>().material.color = color;
    }
}
