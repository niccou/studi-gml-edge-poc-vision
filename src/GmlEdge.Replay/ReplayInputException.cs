namespace GmlEdge.Replay;

/// <summary>An input file cannot be used; the message, in French and without the file name, is ready to be displayed (FR-006).</summary>
internal sealed class ReplayInputException(string message, Exception? innerException = null)
    : Exception(message, innerException);
