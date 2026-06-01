using System.Collections.Generic;
using GameModManager.Models;

namespace GameModManager.Patterns.Strategy
{
    public interface IConflictDetectionStrategy
    {
        List<ModConflict> FindConflicts(List<Mod> mods);
    }
}
