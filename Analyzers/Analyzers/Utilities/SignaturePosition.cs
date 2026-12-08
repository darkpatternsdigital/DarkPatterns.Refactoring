namespace DarkPatterns.Refactoring.Utilities;

internal enum SignaturePosition
{
    Signature,
    /// <summary>
    /// Elsewhere in the declaration (base list, attribute, documentation comment). Callers never name the
    /// removed symbol through it, so changing it is a refactor of the declaration, whatever its accessibility.
    /// </summary>
    Declaration,
    /// <summary>In a body or initializer; handled as a code block, not as a signature.</summary>
    Body,
}
