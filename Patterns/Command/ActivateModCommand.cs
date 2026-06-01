using System.IO;
using GameModManager.Models;
using GameModManager.Services;

namespace GameModManager.Patterns.Command
{
    public class ActivateModCommand : ICommand
    {
        private readonly Mod _mod;
        private readonly string _gameModsPath;
        private readonly DatabaseService _dbService;
        private string _existingFilePath;

        public ActivateModCommand(Mod mod, string gameModsPath, DatabaseService dbService)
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
                _existingFilePath = destPath + ".tmp";
                File.Move(destPath, _existingFilePath);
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
            if (_existingFilePath != null && File.Exists(_existingFilePath))
                File.Move(_existingFilePath, destPath);
            _mod.IsActive = false;
            _dbService.UpdateMod(_mod);
        }

        public string GetLogEntry() => $"Activate: {_mod.Name} v{_mod.Version}";
    }
}
