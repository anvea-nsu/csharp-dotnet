namespace SkipMaster.ConsoleApp;

public class InvalidCommandLineOptionsException : Exception
{
    public InvalidCommandLineOptionsException(string message)
        : base(message)
    {
    }
}
