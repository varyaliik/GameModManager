using System.IO;
using GameModManager.Models;
using GameModManager.Services;

namespace GameModManager.Patterns.Command
{
    public class InstallModCommand : ICommand
    {
        private readonly Mod _mod;
        private readonly string _gameModsPath;
        private readonly DatabaseService _dbService;
        private string _backupFilePath;

        public InstallModCommand(Mod mod, string gameModsPath, DatabaseService dbService)
        {
            _mod = mod;
            _gameModsPath = gameModsPath;
            _dbService = dbService;
        }

        public void Execute()
        {
            var destPath = Path.Combine(_gameModsPath, Path.GetFileName(_mod.FilePath));
            if (File.Exists(destPath))
            {
                _backupFilePath = destPath + ".bak";
                File.Copy(destPath, _backupFilePath, true);
            }
            File.Copy(_mod.FilePath, destPath, true);
            _mod.IsActive = true;
            _dbService.UpdateMod(_mod);
        }

        public void Undo()
        {
            var destPath = Path.Combine(_gameModsPath, Path.GetFileName(_mod.FilePath));
            if (File.Exists(destPath))
                File.Delete(destPath);
            if (_backupFilePath != null && File.Exists(_backupFilePath))
            {
                File.Move(_backupFilePath, destPath);
            }
            _mod.IsActive = false;
            _dbService.UpdateMod(_mod);
        }

        public string GetLogEntry() => $"Install: {_mod.Name} v{_mod.Version} -> {_gameModsPath}";
    }
}
