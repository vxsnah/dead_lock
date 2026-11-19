using UnityEngine;

namespace Deadlock.Gameplay
{
    /// <summary>
    /// Мерцание керосиновой лампы: интенсивность света гуляет по «шуму Перлина» —
    /// плавно и хаотично, как настоящий огонь. Вешается на объект с Point Light.
    /// </summary>
    public class LampFlicker : MonoBehaviour
    {
        [Tooltip("Оставь пустым — возьмётся Light с этого же объекта")]
        [SerializeField] private Light lampLight;

        [Tooltip("Средняя яркость (та же, что в Point Light)")]
        [SerializeField] private float baseIntensity = 1.4f;

        [Tooltip("Насколько сильно прыгает яркость")]
        [SerializeField] private float flickerStrength = 0.35f;

        [Tooltip("Скорость мерцания")]
        [SerializeField] private float flickerSpeed = 6f;

        private float seed;

        private void Awake()
        {
            if (lampLight == null) lampLight = GetComponent<Light>();
            seed = Random.Range(0f, 100f); // чтобы соседние лампы мерцали не синхронно
        }

        private void Update()
        {
            if (lampLight == null) return;

            float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, seed);
            lampLight.intensity = baseIntensity + (noise - 0.5f) * flickerStrength * 2f;
        }
    }
}
