namespace Incremental.Backend.Session
{
    public static class SessionConfig
    {
        public const int MaxPlayers = 8;
        public const string ProductName = "Forestation Amazorra";
        /// <summary>Objetivo global de árboles (138.000 millones).</summary>
        public const double GlobalTreeGoal = 138_000_000_000d;
        public const int BiomeCount = 8;
        public const int TreesPerBiome = 3;
        /// <summary>AppID Steam de prueba (Spacewar) hasta tener la propia.</summary>
        public const uint SteamAppIdPlaceholder = 480;
    }
}
