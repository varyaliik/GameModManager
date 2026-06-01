namespace GameModManager.Patterns.Command
{
    public interface ICommand
    {
        void Execute();
        void Undo();
        string GetLogEntry();
    }
}
