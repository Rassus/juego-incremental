using System;
using System.Collections.Generic;

namespace Incremental.Backend.Core
{
    [Serializable]
    public class SaveData
    {
        public double resourceAmount;
        public double totalEarned;
        public long savedUnixMs;
        public List<GeneratorSaveEntry> generators = new();
    }

    [Serializable]
    public class GeneratorSaveEntry
    {
        public string id;
        public int owned;
    }
}
