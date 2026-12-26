namespace GmlEdge.Replay;

/// <summary>An input file is missing or unusable; displayed as « ERREUR : file : problem », exit code 1 (FR-006).</summary>
internal sealed class InputFileException(string path, string problem, Exception? innerException = null)
    : Exception($"{path} : {problem}", innerException)
{
    /// <summary>File as given on the command line.</summary>
    public string Path { get; } = path;

    /// <summary>Cause, in French.</summary>
    public string Problem { get; } = problem;
}
