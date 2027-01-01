
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using Delivery.Parking;

public class DeliveryTimer : MonoBehaviour
{
    [Header("Delivery Zones")]
    public ParkingZone[] zones;

    [Header("Timer")]
    public float deliveryTime = 120f;
    public TMP_Text timerText;
    public TMP_Text gameOverText;

    private float timeLeft;
    private int currentZone = 0;
    private bool waitingForDeparture;
    private bool finished;

    void Start()
    {
        timeLeft = deliveryTime;

        if (gameOverText != null)
            gameOverText.gameObject.SetActive(false);

        if (zones == null || zones.Length == 0)
        {
            Debug.LogError("No delivery zones assigned!");
            enabled = false;
        }
    }

    void Update()
    {
        if (finished) return;

        ParkingZone zone = zones[currentZone];

        // Truck parked successfully.
        if (zone.IsParked)
        {
            // Stop permanently at the last zone.
            if (currentZone == zones.Length - 1)
            {
                finished = true;

                if (timerText != null)
                    timerText.text = "Delivery Complete!";

                return;
            }

            // Pause timer until the truck leaves.
            waitingForDeparture = true;
            return;
        }

        // Truck left the previous zone.
        if (waitingForDeparture)
        {
            currentZone++;
            waitingForDeparture = false;
        }

        // Continue countdown.
        timeLeft -= Time.deltaTime;

        int secondsLeft = Mathf.CeilToInt(timeLeft);
        int minutes = secondsLeft / 60;
        int seconds = secondsLeft % 60;

        if (timerText != null)
        {
            timerText.text = "Time Left: " +
                minutes.ToString("00") + ":" +
                seconds.ToString("00");
        }

        if (timeLeft <= 0)
            GameOver();
    }

    void GameOver()
    {
        finished = true;

        if (gameOverText != null)
        {
            gameOverText.gameObject.SetActive(true);
            gameOverText.text = "GAME OVER";
        }

        StartCoroutine(RestartDelivery());
    }

    IEnumerator RestartDelivery()
    {
        yield return new WaitForSecondsRealtime(2f);

        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
