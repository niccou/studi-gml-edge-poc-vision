namespace GmlEdge.Core.Input;

/// <summary>The whole file cannot be used, so the module that needs it must stop (EN-09, FR-018).</summary>
/// <param name="message">Cause, in French, ready to be displayed.</param>
/// <param name="innerException">Technical cause, if any.</param>
public sealed class UnusableInputException(string message, Exception? innerException = null)
    : Exception(message, innerException);
