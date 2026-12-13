using UnityEngine;

namespace Incremental.Backend.Definitions
{
    public enum ShopItemKind
    {
        Tool = 0,
        Seed = 1,
        Machine = 2
    }

    [CreateAssetMenu(fileName = "ShopItem", menuName = "Amazorra/Backend/Shop Item")]
    public class ShopItemDefinition : ScriptableObject
    {
        [SerializeField] private string id = "item";
        [SerializeField] private string displayName = "Ítem";
        [SerializeField] private ShopItemKind kind = ShopItemKind.Tool;
        [SerializeField] private double costScrap = 10d;
        [SerializeField] private int unlockBiomeIndex;
        [SerializeField] private ToolId grantsTool = ToolId.CleanHands;
        [SerializeField] private string grantsTreeId;
        [SerializeField] private int grantsSeedCount = 1;
        [SerializeField] private bool grantsBioElectricGenerator;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public ShopItemKind Kind => kind;
        public double CostScrap => costScrap;
        public int UnlockBiomeIndex => unlockBiomeIndex;
        public ToolId GrantsTool => grantsTool;
        public string GrantsTreeId => grantsTreeId;
        public int GrantsSeedCount => grantsSeedCount;
        public bool GrantsBioElectricGenerator => grantsBioElectricGenerator;

        public void ApplyRuntime(
            string itemId,
            string name,
            ShopItemKind itemKind,
            double cost,
            int unlockBiome,
            ToolId tool = ToolId.CleanHands,
            string treeId = null,
            int seedCount = 1,
            bool bioGen = false)
        {
            id = itemId;
            displayName = name;
            kind = itemKind;
            costScrap = cost;
            unlockBiomeIndex = unlockBiome;
            grantsTool = tool;
            grantsTreeId = treeId;
            grantsSeedCount = seedCount;
            grantsBioElectricGenerator = bioGen;
        }
    }
}
