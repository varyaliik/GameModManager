using System.IO;
using GameModManager.Models;
using GameModManager.Services;

namespace GameModManager.Patterns.Command
{
    public class DeleteModCommand : ICommand
    {
        private readonly Mod _mod;
        private readonly DatabaseService _dbService;
        private readonly string _gameModsPath;
        private string _backupFilePath;

        public DeleteModCommand(Mod mod, string gameModsPath, DatabaseService dbService)
        {
            _mod = mod;
            _gameModsPath = gameModsPath;
            _dbService = dbService;
        }

        public void Execute()
        {
            if (File.Exists(_mod.FilePath))
            {
                _backupFilePath = _mod.FilePath + ".removed";
                File.Move(_mod.FilePath, _backupFilePath, true);
            }
            var gameModsFile = Path.Combine(_gameModsPath, Path.GetFileName(_mod.FilePath));
            if (File.Exists(gameModsFile))
                File.Delete(gameModsFile);
            _dbService.DeleteMod(_mod.Id);
        }

        public void Undo()
        {
            if (_backupFilePath != null && File.Exists(_backupFilePath))
            {
                File.Move(_backupFilePath, _mod.FilePath);
                _dbService.AddMod(_mod);
            }
        }

        public string GetLogEntry() => $"Delete: {_mod.Name} v{_mod.Version}";
    }
}
