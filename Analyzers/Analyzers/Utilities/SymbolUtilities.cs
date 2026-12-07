using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace DarkPatterns.Refactoring.Utilities;

public static class SymbolUtilities
{
    extension(ISymbol? target)
    {
        /// <summary>
        /// Enumerates the given symbol and all containers of that symbol
        /// </summary>
        public IEnumerable<ISymbol> AndAllContainers()
        {
            var current = target;
            while (current != null)
            {
                yield return current;
                current = current.ContainingSymbol;
            }
        }
    }

    extension(ISymbol target)
    {
        /// <summary>
        /// True if code outside the symbol's containing type can reach it: it is not private, and no type
        /// containing it is private. A private member (or any member of a private nested type) is only
        /// reachable from inside its containing type, so changing its signature is a local refactor.
        /// </summary>
        public bool IsExposed()
        {
            for (ISymbol? current = target; current != null; current = current.ContainingType)
            {
                if (current.DeclaredAccessibility == Accessibility.Private)
                    return false;
            }
            return true;
        }
    }
}
