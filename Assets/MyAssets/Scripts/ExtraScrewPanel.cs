using DG.Tweening;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ExtraScrewPanel : MonoBehaviour
{
    public List<ExtraScrewHole> holes;
    [HideInInspector]
    public bool holesFilled;

    public Transform GetHoleTarget(Screw screw)
    {
        Transform targetTra = null;

        foreach (ExtraScrewHole hole in holes)
        {
            if (!hole.isFilled)
            {
                hole.isFilled = true;
                hole.screw = screw;
                targetTra = hole.transform;
                break;
            }
        }      

        if (AreAllHolesFilled())
            holesFilled = true;

        return targetTra;
    }

    bool AreAllHolesFilled()
    {
        return holes.All(hole => hole.isFilled);
    }

    public void CheckScrews()
    {
        foreach (ExtraScrewHole hole in holes)
        {
            if (hole.screw)
            {
                foreach (ScrewBox screwBox in FindObjectsByType<ScrewBox>(FindObjectsSortMode.None))
                {
                    if (!screwBox.holesFilled && screwBox.color == hole.screw.color)
                    {
                        if (holesFilled)
                            holesFilled = false;

                        Transform targetTra = screwBox.GetHoleTarget();

                        hole.screw.isMoving = true;
                        hole.screw.transform.parent = null;
                        hole.isFilled = false;

                        Transform screwTra = hole.screw.transform;
                        hole.screw.GetComponent<Screw>().color = Color.black;

                        hole.screw = null;

                        screwTra.DOLocalRotate(new Vector3(0, -900, 0), .5f, RotateMode.LocalAxisAdd);
                        screwTra.DOBlendableMoveBy(screwTra.up * 1.2f, .5f).OnComplete(() =>
                        {
                            screwTra.DORotate(new Vector3(90, 60, -120), .5f);
                            screwTra.DOMove(targetTra.position, 1)
                            .OnComplete(() =>
                            {
                                screwTra.parent = targetTra;
                                screwBox.MoveScrewBoxUp();
                            });
                        });
                        break;
                    }
                }
            }
        }
    }
}
