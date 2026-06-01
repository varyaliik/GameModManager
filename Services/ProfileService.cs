using System.Collections.Generic;
using GameModManager.Models;

namespace GameModManager.Services
{
    public class ProfileService
    {
        private readonly DatabaseService _dbService;

        public ProfileService(DatabaseService dbService)
        {
            _dbService = dbService;
        }

        public List<Profile> GetAllProfiles() => _dbService.GetAllProfiles();
        public Profile GetProfile(int id) => _dbService.GetProfile(id);
        public void AddProfile(Profile profile) => _dbService.AddProfile(profile);
        public void DeleteProfile(int id)
        {
            _dbService.DeleteProfile(id);
        }

        public void AddModToProfile(int modId, int profileId) => _dbService.AddModToProfile(modId, profileId);
        public void RemoveModFromProfile(int modId, int profileId) => _dbService.RemoveModFromProfile(modId, profileId);
        public List<Mod> GetModsForProfile(int profileId) => _dbService.GetModsForProfile(profileId);
        public HashSet<int> GetAllProfileModIds() => _dbService.GetAllProfileModIds();
    }
}
