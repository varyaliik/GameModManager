using System.Collections.Generic;
using GameModManager.Models;
using GameModManager.Patterns.Strategy;

namespace GameModManager.Services
{
    public class ConflictService
    {
        public List<ModConflict> FindConflicts(List<Mod> mods, IConflictDetectionStrategy strategy)
        {
            return strategy.FindConflicts(mods);
        }
    }
}
