using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DarkPatterns.Refactoring.Utilities;

public static class SyntaxNodeUtilities
{
    extension(SyntaxNode? target)
    {
        /// <summary>
        /// Enumerates the given syntax node and all parents of that syntax node
        /// </summary>
        public IEnumerable<SyntaxNode> AndAllParents()
        {
            var current = target;
            while (current != null)
            {
                yield return current;
                current = current.Parent;
            }
        }
    }

    extension(SyntaxNode target)
    {
        internal SignaturePosition GetSignaturePosition()
        {
            var inAttribute = false;
            foreach (var current in target.Parent.AndAllParents())
            {
                switch (current)
                {
                    case BlockSyntax:
                    case ArrowExpressionClauseSyntax:
                    // Initializers, parameter defaults and enum member values are uses: callers never name
                    // the removed symbol through them, so replacing it is a refactor of this declaration.
                    case EqualsValueClauseSyntax:
                        return SignaturePosition.Body;
                    case BaseListSyntax:
                        return SignaturePosition.BaseList;
                    // Attributes inside a body (on a local function or lambda) are part of that body.
                    case AttributeListSyntax:
                        inAttribute = true;
                        break;
                    case MemberDeclarationSyntax:
                        return inAttribute ? SignaturePosition.Attribute : SignaturePosition.Signature;
                }
            }
            return inAttribute ? SignaturePosition.Attribute : SignaturePosition.Signature;
        }

        public Location GetNameLocation() =>
            target is GenericNameSyntax generic ? generic.Identifier.GetLocation() : target.GetLocation();
    }
}
