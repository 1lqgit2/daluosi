using System.Collections.Generic;
using UnityEngine;

public class ColorAssigner : MonoBehaviour
{
    private List<Screw> screws = new(); // List of game objects
    public List<Color> colors; // List of colors to assign
    private int screwBoxColorIndex = 0;

    void Start()
    {
        FillList();
        AssignColors();
    }

    void FillList()
    {
        // Get the parent object (you can assign this in the Inspector or use the current object)
        Transform parent = GameObject.Find("Root").transform; // Use the current object as the parent

        // Recursively add all children with Screw script to the list
        AddChildrenRecursive(parent);
    }

    void AddChildrenRecursive(Transform parent)
    {
        // Iterate through all child objects in hierarchy order
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i); // Get the child at index i

            // Check if the child has the Screw script attached
            if (child.GetComponent<Screw>() != null)
            {
                screws.Add(child.GetComponent<Screw>()); // Add the child to the list
            }

            // Recursively check children of this child
            AddChildrenRecursive(child);
        }
    }

    void AssignColors()
    {
        Shuffle(colors);

        int colorIndex = 0; // Index to track the current color
        int groupSize = 3; // Number of objects per color group

        for (int i = 0; i < screws.Count; i++)
        {
            // Assign the current color
             Color c =  colors[colorIndex];
             screws[i].SetColor(c);
             // Move to the next color after assigning it to a group of objects
             if ((i + 1) % groupSize == 0)
             {
                 colorIndex = (colorIndex + 1) % colors.Count; // Move to the next color, wrap around if necessary
             }           
        }

        foreach(ScrewBox screwBox in FindObjectsByType<ScrewBox>(FindObjectsSortMode.None))
        {
            if (screwBox.enabled)
            {
                screwBox.SetColor(colors[screwBoxColorIndex]);
                screwBoxColorIndex++;
            }
        }
    }

    public void Shuffle(List<Color> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Color temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }
}