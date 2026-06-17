using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GameModManager.Helpers;
using GameModManager.Models;
using GameModManager.Patterns.Command;
using GameModManager.Patterns.Strategy;
using GameModManager.Services;

namespace GameModManager.Patterns.Facade
{
    public class ModManagerFacade
    {
        public DatabaseService DatabaseService { get; }
        public ModService ModService { get; }
        public ProfileService ProfileService { get; }
        public ConflictService ConflictService { get; }
        public string GameModsPath { get; }
        public string LibraryPath { get; }

        public ModManagerFacade(string gameModsPath, string libraryPath, string connectionString)
        {
            GameModsPath = gameModsPath;
            LibraryPath = libraryPath;
            DatabaseService = new DatabaseService(connectionString);
            ModService = new ModService(DatabaseService);
            ProfileService = new ProfileService(DatabaseService);
            ConflictService = new ConflictService();
            DatabaseService.InitializeDatabase();
            Directory.CreateDirectory(GameModsPath);
            Directory.CreateDirectory(LibraryPath);
        }

        public List<Mod> GetAllMods() => ModService.GetAllMods();
        public List<Profile> GetAllProfiles() => ProfileService.GetAllProfiles();

        public async Task<Mod> ImportModAsync(string sourceFilePath, string category = "Общее", string tags = "", string version = "1.0")
        {
            var fileName = Path.GetFileName(sourceFilePath);
            var destPath = Path.Combine(LibraryPath, fileName);
            int counter = 1;
            while (File.Exists(destPath))
            {
                var nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
                var fileExt = Path.GetExtension(fileName);
                destPath = Path.Combine(LibraryPath, $"{nameWithoutExt}_{counter}{fileExt}");
                counter++;
            }
            File.Copy(sourceFilePath, destPath, false);

            var hash = FileHelper.ComputeMD5(destPath);
            var fileInfo = new FileInfo(destPath);

            var mod = new Mod
            {
                Name = Path.GetFileNameWithoutExtension(destPath),
                Description = "",
                Category = category,
                Tags = tags,
                Version = version,
                FilePath = destPath,
                IsActive = false,
                FileHash = hash,
                FileSize = fileInfo.Length,
                AddedDate = DateTime.Now
            };
            ModService.AddMod(mod);

            var logCmd = new InstallModCommand(mod, GameModsPath, DatabaseService);
            DatabaseService.AddOperationLog(new OperationLog
            {
                CommandName = "Import",
                ModId = mod.Id,
                ModName = mod.Name,
                Timestamp = DateTime.Now,
                Details = $"Imported from: {sourceFilePath}"
            });

            return mod;
        }

        public void ExecuteCommand(ICommand command, Mod mod = null)
        {
            command.Execute();
            var logEntry = command.GetLogEntry();
            DatabaseService.AddOperationLog(new OperationLog
            {
                CommandName = logEntry,
                ModId = mod?.Id,
                ModName = mod?.Name,
                Timestamp = DateTime.Now,
                Details = logEntry
            });
        }

        public void ActivateMod(Mod mod)
        {
            var cmd = new ActivateModCommand(mod, GameModsPath, DatabaseService);
            ExecuteCommand(cmd, mod);
        }

        public void DeactivateMod(Mod mod)
        {
            var cmd = new DeactivateModCommand(mod, GameModsPath, DatabaseService);
            ExecuteCommand(cmd, mod);
        }

        public void ActivateAllMods()
        {
            var mods = ModService.GetAllMods();
            var profileModIds = GetAllProfileModIds();
            foreach (var mod in mods)
            {
                if (!mod.IsActive && !profileModIds.Contains(mod.Id))
                    ActivateMod(mod);
            }
        }

        public void DeactivateAllMods()
        {
            var mods = ModService.GetAllMods();
            var profileModIds = GetAllProfileModIds();
            foreach (var mod in mods)
            {
                if (mod.IsActive && !profileModIds.Contains(mod.Id))
                    DeactivateMod(mod);
            }
        }

        public void DeleteMod(Mod mod)
        {
            var cmd = new DeleteModCommand(mod, GameModsPath, DatabaseService);
            ExecuteCommand(cmd, mod);
        }

        public void ActivateProfile(Profile profile)
        {
            var profileMods = GetModsForProfile(profile.Id);
            var profileModIds = new HashSet<int>(profileMods.Select(m => m.Id));
            var allMods = ModService.GetAllMods();

            foreach (var mod in allMods)
            {
                if (mod.IsActive && !profileModIds.Contains(mod.Id))
                    DeactivateMod(mod);
            }

            foreach (var mod in profileMods)
            {
                if (!mod.IsActive)
                    ActivateMod(mod);
            }
        }

        public void DeactivateProfile(Profile profile)
        {
            var mods = GetModsForProfile(profile.Id);
            foreach (var mod in mods)
            {
                if (mod.IsActive)
                    DeactivateMod(mod);
            }
        }

        public List<ModConflict> CheckConflicts(List<Mod> mods, IConflictDetectionStrategy strategy)
        {
            return ConflictService.FindConflicts(mods, strategy);
        }

        public List<OperationLog> GetOperationLogs() => DatabaseService.GetAllOperationLogs();

        public List<Mod> GetModsForProfile(int profileId) => ProfileService.GetModsForProfile(profileId);
        public HashSet<int> GetAllProfileModIds() => ProfileService.GetAllProfileModIds();

        public void AddModToProfile(int modId, int profileId) => ProfileService.AddModToProfile(modId, profileId);
        public void RemoveModFromProfile(int modId, int profileId) => ProfileService.RemoveModFromProfile(modId, profileId);

        public void AutoImportFromMinecraftModsFolder()
        {
            var mcModsPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                ".minecraft", "mods");

            if (!Directory.Exists(mcModsPath)) return;

            foreach (var file in Directory.EnumerateFiles(mcModsPath, "*.jar"))
            {
                var hash = FileHelper.ComputeMD5(file);
                var existing = DatabaseService.GetModByHash(hash);
                if (existing != null) continue;

                try
                {
                    var mod = new Mod
                    {
                        Name = Path.GetFileNameWithoutExtension(file),
                        Description = "",
                        Category = "Minecraft",
                        Tags = "",
                        Version = "1.0",
                        FilePath = file,
                        IsActive = false,
                        FileHash = hash,
                        FileSize = new FileInfo(file).Length,
                        AddedDate = DateTime.Now
                    };

                    var destPath = Path.Combine(LibraryPath, Path.GetFileName(file));
                    int counter = 1;
                    while (File.Exists(destPath))
                    {
                        var nameWithoutExt = Path.GetFileNameWithoutExtension(file);
                        var ext = Path.GetExtension(file);
                        destPath = Path.Combine(LibraryPath, $"{nameWithoutExt}_{counter}{ext}");
                        counter++;
                    }
                    File.Copy(file, destPath, false);
                    mod.FilePath = destPath;

                    ModService.AddMod(mod);

                    DatabaseService.AddOperationLog(new OperationLog
                    {
                        CommandName = "AutoImport",
                        ModId = mod.Id,
                        ModName = mod.Name,
                        Timestamp = DateTime.Now,
                        Details = $"Auto-imported from Minecraft mods folder: {file}"
                    });
                }
                catch
                {
                    // skip problematic files
                }
            }
        }
    }
}
