using System.Collections.Generic;
using UnityEngine;

// Numeros flotantes: dano rojo sobre el zombie y puntos amarillos
// al centro de la pantalla en cada baja, estilo arcade.
// No va en ningun GameObject, se crea solo la primera vez.
public class DamagePopups : MonoBehaviour
{
    private class Popup
    {
        public Vector3 WorldPosition;
        public string Text;
        public Color Color;
        public float StartTime;
        public bool Centered;
        public int FontSize;
    }

    private static DamagePopups instance;
    private readonly List<Popup> popups = new List<Popup>();

    private static DamagePopups Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject holder = new GameObject("DamagePopups");
                instance = holder.AddComponent<DamagePopups>();
                DontDestroyOnLoad(holder);
            }
            return instance;
        }
    }

    // Numero de dano rojo en el punto de impacto; cabeza mas grande.
    public static void ShowDamage(Vector3 position, float damage, bool headshot)
    {
        Instance.popups.Add(new Popup
        {
            WorldPosition = position + Vector3.up * 0.25f,
            Text = Mathf.RoundToInt(damage).ToString(),
            Color = headshot ? new Color(1f, 0.15f, 0.1f) : new Color(0.85f, 0.2f, 0.15f),
            StartTime = Time.time,
            Centered = false,
            FontSize = headshot ? 30 : 22
        });
    }

    // Puntos de la baja en amarillo al centro, como +100.
    public static void ShowPoints(int points)
    {
        Instance.popups.Add(new Popup
        {
            Text = "+" + points,
            Color = new Color(1f, 0.85f, 0.2f),
            StartTime = Time.time,
            Centered = true,
            FontSize = 30
        });
    }

    private GUIStyle popupStyle;

    // Dibuja los numeros subiendo y desvaneciendose.
    private void OnGUI()
    {
        UiScale.Apply();
        Camera mainCamera = Camera.main;

        if (popupStyle == null)
        {
            popupStyle = new GUIStyle(GUI.skin.label);
            popupStyle.fontStyle = FontStyle.Bold;
            popupStyle.alignment = TextAnchor.MiddleCenter;
        }

        for (int i = popups.Count - 1; i >= 0; i--)
        {
            Popup popup = popups[i];
            float age = Time.time - popup.StartTime;
            float life = popup.Centered ? 1.1f : 0.8f;
            if (age > life)
            {
                popups.RemoveAt(i);
                continue;
            }

            float alpha = 1f - age / life;
            popupStyle.fontSize = popup.FontSize;
            Color color = popup.Color;
            color.a = alpha;
            popupStyle.normal.textColor = color;

            if (popup.Centered)
            {
                float y = UiScale.Height * 0.44f - age * 46f;
                GUI.Label(new Rect(0f, y, UiScale.Width, 40f), popup.Text, popupStyle);
            }
            else if (mainCamera != null)
            {
                Vector3 screen = mainCamera.WorldToScreenPoint(
                    popup.WorldPosition + Vector3.up * age * 0.9f);
                if (screen.z < 0f) continue;
                float x = screen.x / UiScale.Scale;
                float y = (Screen.height - screen.y) / UiScale.Scale;
                GUI.Label(new Rect(x - 50f, y - 18f, 100f, 36f), popup.Text, popupStyle);
            }
        }
    }
}
