using System.Collections.Generic;
using System.Linq;
using GameModManager.Models;

namespace GameModManager.Patterns.Strategy
{
    public class HashConflictStrategy : IConflictDetectionStrategy
    {
        public List<ModConflict> FindConflicts(List<Mod> mods)
        {
            var conflicts = new List<ModConflict>();
            var withHash = mods.Where(m => !string.IsNullOrEmpty(m.FileHash)).ToList();
            var grouped = withHash
                .GroupBy(m => m.FileHash)
                .Where(g => g.Count() > 1);

            foreach (var group in grouped)
            {
                var modList = group.ToList();
                for (int i = 0; i < modList.Count; i++)
                {
                    for (int j = i + 1; j < modList.Count; j++)
                    {
                        conflicts.Add(new ModConflict
                        {
                            Mod1 = modList[i],
                            Mod2 = modList[j],
                            Reason = $"Конфликт по MD5-хешу: {group.Key}"
                        });
                    }
                }
            }
            return conflicts;
        }
    }
}
