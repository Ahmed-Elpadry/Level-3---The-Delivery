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
    private bool finished;

    void Start()
    {
        timeLeft = deliveryTime;

        if (gameOverText != null)
            gameOverText.gameObject.SetActive(false);

        if (zones == null || zones.Length == 0 || System.Array.IndexOf(zones, null) >= 0)
        {
            Debug.LogError("DeliveryTimer: assign every delivery zone.", this);
            enabled = false;
            return;
        }

        for (int i = 0; i < zones.Length; i++)
            zones[i].SetActiveZone(i == 0);

        ShowTime();
    }

    void Update()
    {
        if (finished) return;

        ParkingZone zone = zones[currentZone];

        if (zone.IsParked)
        {
            // Final delivery: stop the timer for good.
            if (currentZone == zones.Length - 1)
            {
                finished = true;

                return;
            }

            // Paused until the truck has completely left this zone.
            if (zone.IsTruckTouching) return;

            zone.SetActiveZone(false);
            currentZone++;
            zones[currentZone].SetActiveZone(true);
        }

        timeLeft = Mathf.Max(0f, timeLeft - Time.deltaTime);
        ShowTime();

        if (timeLeft <= 0f)
            GameOver();
    }

    void ShowTime()
    {
        if (timerText == null) return;

        int secondsLeft = Mathf.CeilToInt(timeLeft);
        timerText.text = $"Time Left: {secondsLeft / 60:00}:{secondsLeft % 60:00}";
    }

    void GameOver()
    {
        finished = true;
        zones[currentZone].SetActiveZone(false);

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