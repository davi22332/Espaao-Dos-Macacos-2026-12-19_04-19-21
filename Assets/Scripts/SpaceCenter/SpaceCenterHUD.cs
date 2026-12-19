using UnityEngine;
using UnityEngine.UI;

/// <summary>HUD fixo no topo: bandeira, pontos, dinheiro, ciência e dia.</summary>
public class SpaceCenterHUD : MonoBehaviour
{
    public Image flag;
    public Text pointsText, moneyText, scienceText, dayText;

    public int points = 0;
    public long money = 500000;
    public int science = 0;
    public int day = 1;

    void Start() { Refresh(); }

    public void Refresh()
    {
        if (pointsText) pointsText.text = "Pontos: " + points.ToString("N0");
        if (moneyText) moneyText.text = "$ " + money.ToString("N0");
        if (scienceText) scienceText.text = "Ciência: " + science.ToString("N0");
        if (dayText) dayText.text = "Dia " + day;
    }

    public void SetValues(int p, long m, int s, int d) { points = p; money = m; science = s; day = d; Refresh(); }
}
