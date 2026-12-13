using UnityEngine;

namespace Incremental.Backend.Definitions
{
    /// <summary>
    /// Catálogo mínimo en memoria (bioma 1 + 4 herramientas) si no hay asset asignado.
    /// </summary>
    public static class BuiltinCatalog
    {
        public static AmazorraCatalog Create()
        {
            var scrapBasic = CreateScrap("scrap_basic", "Chatarra básica", 0, 1d, 3d, 1f);
            var scrapRust = CreateScrap("scrap_rust", "Chatarra oxidada", 2, 2d, 5d, 1.2f);

            var biomes = new[]
            {
                CreateBiome(0, "Orilla del Amazonas", 0d, scrapBasic),
                CreateBiome(1, "Matorral seco", 25d, scrapBasic),
                CreateBiome(2, "Cañón de chatarra", 80d, scrapRust),
            };

            var tools = new[]
            {
                CreateTool(ToolId.CleanHands, "Manos limpias",
                    "Hoyo, semilla, cierre y riego a mano.", 1.4f, false, false, 0f, 0d, 0),
                CreateTool(ToolId.Shovel, "Pala",
                    "Más rápida que las manos.", 0.9f, false, false, 0f, 25d, 0),
                CreateTool(ToolId.SeedShovel, "Pala semillera",
                    "Carga semillas y elimina el paso de plantarlas a mano.", 0.7f, true, false, 0f, 80d, 0),
                CreateTool(ToolId.ForesterMachine, "Máquina forestadora",
                    "Hoyo, semilla, cierre y riego en un solo ciclo.", 0f, true, true, 2.2f, 250d, 0),
            };

            var trees = new[]
            {
                CreateTree("ceiba_joven", "Ceiba joven", 0, 1f, 2f, 20f, 5d),
                CreateTree("ipe_amarillo", "Ipê amarillo", 0, 1.2f, 3f, 35f, 12d),
                CreateTree("castana", "Castaña de Brasil", 0, 1.5f, 4f, 50f, 20d),
            };

            var shop = new[]
            {
                CreateShopTool("buy_shovel", "Comprar pala", ToolId.Shovel, 25d, 0),
                CreateShopTool("buy_seed_shovel", "Comprar pala semillera", ToolId.SeedShovel, 80d, 0),
                CreateShopTool("buy_forester", "Comprar máquina forestadora", ToolId.ForesterMachine, 250d, 0),
                CreateShopSeed("buy_seed_ceiba", "Semillas de ceiba joven", "ceiba_joven", 5d, 0, 3),
                CreateShopSeed("buy_seed_ipe", "Semillas de ipê amarillo", "ipe_amarillo", 12d, 0, 2),
                CreateShopSeed("buy_seed_castana", "Semillas de castaña", "castana", 20d, 0, 1),
                CreateShopBio("buy_biogen", "Generador bioeléctrico", 500d, 0),
            };

            var catalog = ScriptableObject.CreateInstance<AmazorraCatalog>();
            catalog.ApplyRuntime(tools, trees, new[] { scrapBasic, scrapRust }, biomes, shop);
            catalog.name = "BuiltinAmazorraCatalog";
            return catalog;
        }

        private static ToolDefinition CreateTool(
            ToolId id, string name, string desc, float step, bool skipSeed, bool allInOne,
            float allInOneDuration, double cost, int unlock)
        {
            var t = ScriptableObject.CreateInstance<ToolDefinition>();
            t.name = id.ToString();
            t.ApplyRuntime(id, name, desc, step, skipSeed, allInOne, allInOneDuration, cost, unlock);
            return t;
        }

        private static TreeDefinition CreateTree(
            string id, string name, int biome, float size, float oxygen, float growth, double cost)
        {
            var t = ScriptableObject.CreateInstance<TreeDefinition>();
            t.name = id;
            t.ApplyRuntime(id, name, biome, size, oxygen, growth, cost);
            return t;
        }

        private static ScrapDefinition CreateScrap(
            string id, string name, int unlock, double min, double max, float duration)
        {
            var s = ScriptableObject.CreateInstance<ScrapDefinition>();
            s.name = id;
            s.ApplyRuntime(id, name, unlock, min, max, duration);
            return s;
        }

        private static BiomeDefinition CreateBiome(int index, string name, double oxygen, ScrapDefinition scrap)
        {
            var b = ScriptableObject.CreateInstance<BiomeDefinition>();
            b.name = $"biome_{index}";
            b.ApplyRuntime(index, name, oxygen, scrap);
            return b;
        }

        private static ShopItemDefinition CreateShopTool(string id, string name, ToolId tool, double cost, int biome)
        {
            var i = ScriptableObject.CreateInstance<ShopItemDefinition>();
            i.name = id;
            i.ApplyRuntime(id, name, ShopItemKind.Tool, cost, biome, tool);
            return i;
        }

        private static ShopItemDefinition CreateShopSeed(
            string id, string name, string treeId, double cost, int biome, int count)
        {
            var i = ScriptableObject.CreateInstance<ShopItemDefinition>();
            i.name = id;
            i.ApplyRuntime(id, name, ShopItemKind.Seed, cost, biome, treeId: treeId, seedCount: count);
            return i;
        }

        private static ShopItemDefinition CreateShopBio(string id, string name, double cost, int biome)
        {
            var i = ScriptableObject.CreateInstance<ShopItemDefinition>();
            i.name = id;
            i.ApplyRuntime(id, name, ShopItemKind.Machine, cost, biome, bioGen: true);
            return i;
        }
    }
}
