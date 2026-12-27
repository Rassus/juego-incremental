using Incremental.Backend.Player;

namespace Incremental.Backend.Definitions
{
    public static class CatalogLookup
    {
        public static RobotPartDefinition FindPart(AmazorraCatalog catalog, string partId)
        {
            if (catalog?.RobotParts == null || string.IsNullOrEmpty(partId)) return null;
            foreach (var part in catalog.RobotParts)
            {
                if (part != null && part.Id == partId)
                    return part;
            }

            return null;
        }

        public static RobotDefinition FindRobot(AmazorraCatalog catalog, string robotId)
        {
            if (catalog?.Robots == null || string.IsNullOrEmpty(robotId)) return null;
            foreach (var robot in catalog.Robots)
            {
                if (robot != null && robot.Id == robotId)
                    return robot;
            }

            return null;
        }

        public static SeedDefinition FindSeed(AmazorraCatalog catalog, string seedId)
        {
            if (catalog?.Seeds == null || string.IsNullOrEmpty(seedId)) return null;
            foreach (var seed in catalog.Seeds)
            {
                if (seed != null && seed.Id == seedId)
                    return seed;
            }

            return null;
        }

        public static TreeDefinition FindTree(AmazorraCatalog catalog, string treeId)
        {
            if (catalog?.Trees == null || string.IsNullOrEmpty(treeId)) return null;
            foreach (var tree in catalog.Trees)
            {
                if (tree != null && tree.Id == treeId)
                    return tree;
            }

            return null;
        }

        public static ScrapDefinition FindScrap(AmazorraCatalog catalog, string scrapId)
        {
            if (catalog?.Scraps == null || string.IsNullOrEmpty(scrapId)) return null;
            foreach (var scrap in catalog.Scraps)
            {
                if (scrap != null && scrap.Id == scrapId)
                    return scrap;
            }

            return null;
        }

        public static RobotDefinition FindPlayerChassis(AmazorraCatalog catalog)
        {
            if (catalog?.Robots == null) return null;
            foreach (var robot in catalog.Robots)
            {
                if (robot != null && robot.IsPlayerChassis)
                    return robot;
            }

            return catalog.Robots.Length > 0 ? catalog.Robots[0] : null;
        }

        public static RobotPartDefinition GetEquippedPart(
            AmazorraCatalog catalog,
            RobotLoadout loadout,
            RobotSlot slot)
        {
            if (loadout == null) return null;
            return FindPart(catalog, loadout.GetPartId(slot));
        }

        public static AmazorraCatalog ResolveActiveCatalog()
        {
            var host = Incremental.Backend.Host.GameBackendHost.Instance;
            if (host != null && host.Api != null && host.Api.Catalog != null)
                return host.Api.Catalog;
            return BuiltinCatalog.Create();
        }
    }
}
