
using System;
using TMPro;
using UnityEngine;

public class DesktopClock : MonoBehaviour
{
    public TMP_Text clockText;

    private TimeZoneInfo copenhagenZone;
    private string lastTime = "";

    void Start()
    {
        // Zona horària de Copenhaguen al Mac.
        try
        {
            copenhagenZone =
                TimeZoneInfo.FindSystemTimeZoneById(
                    "Europe/Copenhagen"
                );
        }
        catch (TimeZoneNotFoundException)
        {
            // Identificador habitual a Windows.
            copenhagenZone =
                TimeZoneInfo.FindSystemTimeZoneById(
                    "Romance Standard Time"
                );
        }

        UpdateClock();
    }

    void Update()
    {
        // Actualitza el text només quan canvia el segon.
        DateTime now = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            copenhagenZone
        );

        string time = now.ToString("hh:mm:ss tt",
            System.Globalization.CultureInfo.GetCultureInfo("en-US"));

        if (time != lastTime)
        {
            clockText.text = now.ToString("hh:mm tt",
    System.Globalization.CultureInfo.GetCultureInfo("en-US"));
            lastTime = time;
        }
    }

    void UpdateClock()
    {
        DateTime now = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            copenhagenZone
        );

        clockText.text = now.ToString("hh:mm tt",
            System.Globalization.CultureInfo.GetCultureInfo("en-US"));
        lastTime = now.ToString("HH:mm:ss");
    }
}
