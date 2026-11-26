using Micosmo.SensorToolkit;
using System.Collections.Generic;
using UnityEngine;

public class PartDetector : MonoBehaviour
{
    Part part;
    bool isCollided;

    private void Start()
    {
        RaySensor raySensor = GetComponent<RaySensor>();

        raySensor.OnDetected.AddListener((GameObject detectedObject, Sensor sensor) => OnPartCollision(raySensor, detectedObject));
    }

    private void OnPartCollision(RaySensor sensor, GameObject detectedObject)
    {
        if (isCollided)
            return;

        Signal signal;
        if (sensor.TryGetSignal(detectedObject, out signal))
        {
            part = detectedObject.GetComponent<Part>();
            part.collidingObjects.Add(gameObject);
            isCollided = true;
        }
    }

    public void ScrewRemoved()
    {
        part.collidingObjects.Remove(gameObject);
        part.UpdateScrewDirection();
    }
}
