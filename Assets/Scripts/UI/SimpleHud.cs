using Incremental.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Incremental.UI
{
    /// <summary>
    /// HUD mínima con Text/Button de uGUI. Enlaza referencias en el Inspector.
    /// </summary>
    public class SimpleHud : MonoBehaviour
    {
        [SerializeField] private Text resourceLabel;
        [SerializeField] private Text productionLabel;
        [SerializeField] private Button clickButton;
        [SerializeField] private Button buyFirstGeneratorButton;
        [SerializeField] private Text firstGeneratorLabel;

        private void OnEnable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.StateChanged += Refresh;

            if (clickButton != null)
                clickButton.onClick.AddListener(OnClick);

            if (buyFirstGeneratorButton != null)
                buyFirstGeneratorButton.onClick.AddListener(OnBuyFirst);
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.StateChanged -= Refresh;

            if (clickButton != null)
                clickButton.onClick.RemoveListener(OnClick);

            if (buyFirstGeneratorButton != null)
                buyFirstGeneratorButton.onClick.RemoveListener(OnBuyFirst);
        }

        private void Start() => Refresh();

        private void OnClick() => GameManager.Instance?.ManualClick();

        private void OnBuyFirst() => GameManager.Instance?.TryBuyGenerator(0);

        private void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (resourceLabel != null)
                resourceLabel.text = Format(gm.Wallet.Amount);

            if (productionLabel != null)
                productionLabel.text = $"{Format(gm.ProductionPerSecond)} / s";

            if (firstGeneratorLabel != null && gm.Generators.Count > 0)
            {
                var g = gm.Generators[0];
                firstGeneratorLabel.text =
                    $"{g.Definition.DisplayName} x{g.Owned} — costo {Format(g.NextCost)}";
            }
        }

        private static string Format(double value)
        {
            if (value < 1000d) return value.ToString("0.##");
            if (value < 1_000_000d) return (value / 1000d).ToString("0.##") + "K";
            if (value < 1_000_000_000d) return (value / 1_000_000d).ToString("0.##") + "M";
            return (value / 1_000_000_000d).ToString("0.##") + "B";
        }
    }
}
