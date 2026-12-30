using System;
using System.Collections.Generic;
using System.Linq;

namespace Chatan.Board
{
    /// <summary>
    /// Makes read-only snapshots of collections for the board's immutable pieces.
    /// </summary>
    /// <remarks>
    /// The copy is wrapped with <see cref="Array.AsReadOnly{T}"/>, so it cannot be cast back
    /// to an array and changed: whoever built the original list can keep using it without
    /// affecting the piece.
    /// </remarks>
    internal static class ReadOnlyCopy
    {
        /// <summary>A read-only copy of <paramref name="items"/>, or an empty list if it is null.</summary>
        public static IReadOnlyList<T> Of<T>(IEnumerable<T> items)
        {
            return Array.AsReadOnly((items ?? Enumerable.Empty<T>()).ToArray());
        }
    }
}
