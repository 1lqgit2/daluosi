using UnityEngine;
using DG.Tweening;
using System.Collections.Generic;

public class ScrewBoxSpawner : MonoBehaviour
{
    public GameObject screwBoxPrefab;
    private List<Color> availableColors = new();
    public void SpawnScrewBox(Vector3 spawnPos)
    {
        Color boxColor = GetBoxColor();

        if (boxColor == Color.black)
            return;

        GameObject screwBox = Instantiate(screwBoxPrefab, spawnPos, Quaternion.identity);
        screwBox.transform.localScale = Vector3.one * 0.8f; // Set the base scale
        screwBox.transform.DOPunchScale(Vector3.one * 0.3f, 0.3f, 5, 1f);
        screwBox.GetComponent<ScrewBox>().SetColor(boxColor);

        ExtraScrewPanel extraScrewPanel = FindFirstObjectByType<ExtraScrewPanel>();
        extraScrewPanel.CheckScrews();

        AudioManager.Instance.Play("BoxSpawned");
    }

    public Color GetBoxColor()
    {
        ColorAssigner colorAssigner = FindFirstObjectByType<ColorAssigner>();

        availableColors = new();
        availableColors.AddRange(colorAssigner.colors);

        foreach (ScrewBox screwB in FindObjectsByType<ScrewBox>(FindObjectsSortMode.None))
        {
            Debug.Log(screwB.gameObject.name);
            if (!screwB.holesFilled && availableColors.Contains(screwB.color))
            {
                Debug.Log(screwB.gameObject.name);

                availableColors.Remove(screwB.color);
            }
        }

        Debug.Log(availableColors.Count);

        RemoveUnusedColors();
        Debug.Log(availableColors.Count);

        if (availableColors.Count == 0)
        {
            Debug.Log("No available colors");
            return Color.black;
        }
        else 
        { 
            Color color = availableColors[Random.Range(0, availableColors.Count)];
            return color;
        }
    }

    void RemoveUnusedColors()
    {
        HashSet<Color> usedColors = new HashSet<Color>();

        // Collect all used colors from Screw objects
        Screw[] screws = FindObjectsByType<Screw>(FindObjectsSortMode.None);
        foreach (Screw screw in screws)
        {
            if (screw != null) // Check for null screws
            {
                usedColors.Add(screw.color);
            }
        }

        // Create a new list to store only the used colors
        List<Color> colorsToRemove = new List<Color>();

        // Iterate through available colors and remove those not in usedColors
        foreach (Color color in availableColors)
        {
            if (!usedColors.Contains(color))
            {
                colorsToRemove.Add(color);
            }
        }

        foreach (Color color in colorsToRemove)
        {
            availableColors.Remove(color);
        }

        //Optional debug log to see the remaining colors
        Debug.Log("Remaining Available Colors:");
        foreach (Color color in availableColors)
        {
            Debug.Log(color);
        }
    }
}
