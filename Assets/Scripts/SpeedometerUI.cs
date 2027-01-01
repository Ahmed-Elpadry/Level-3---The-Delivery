using TMPro;
using UnityEngine;

public class SpeedometerUI : MonoBehaviour
{
    public Rigidbody truckBody;
    public TMP_Text speedText;
    public float displayMultiplier = 1f;

    private void Update()
    {
        if (truckBody == null || speedText == null) return;

        float kmh = truckBody.linearVelocity.magnitude * 3.6f * displayMultiplier;
        speedText.SetText("{0} km/h", Mathf.RoundToInt(kmh));
    }
}
