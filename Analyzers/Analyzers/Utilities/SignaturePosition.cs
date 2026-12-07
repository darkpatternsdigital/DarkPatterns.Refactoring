namespace DarkPatterns.Refactoring.Utilities;

internal enum SignaturePosition
{
    Signature,
    BaseList,
    Attribute,
    /// <summary>In a body or initializer; handled as a code block, not as a signature.</summary>
    Body,
}
