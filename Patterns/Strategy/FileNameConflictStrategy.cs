using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameModManager.Models;

namespace GameModManager.Patterns.Strategy
{
    public class FileNameConflictStrategy : IConflictDetectionStrategy
    {
        public List<ModConflict> FindConflicts(List<Mod> mods)
        {
            var conflicts = new List<ModConflict>();
            var grouped = mods
                .GroupBy(m => Path.GetFileName(m.FilePath))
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
                            Reason = $"Конфликт по имени файла: {group.Key}"
                        });
                    }
                }
            }
            return conflicts;
        }
    }
}
