using System.Collections.Generic;
using GameModManager.Models;

namespace GameModManager.Services
{
    public class ModService
    {
        private readonly DatabaseService _dbService;

        public ModService(DatabaseService dbService)
        {
            _dbService = dbService;
        }

        public List<Mod> GetAllMods() => _dbService.GetAllMods();
        public Mod GetMod(int id) => _dbService.GetMod(id);
        public void AddMod(Mod mod) => _dbService.AddMod(mod);
        public void UpdateMod(Mod mod) => _dbService.UpdateMod(mod);
        public void DeleteMod(int id) => _dbService.DeleteMod(id);
        public List<Mod> SearchMods(string query) => _dbService.SearchMods(query);
        public List<Mod> FilterByCategory(string category) => _dbService.FilterByCategory(category);
        public List<Mod> FilterByTag(string tag) => _dbService.FilterByTag(tag);
        public List<Mod> FilterByVersion(string version) => _dbService.FilterByVersion(version);
        public List<Mod> FilterByAll(string category, string tag, string version) => _dbService.FilterByAll(category, tag, version);
        public List<string> GetAllCategories() => _dbService.GetAllCategories();
    }
}
