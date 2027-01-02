using System;
using System.Collections.Generic;
using System.Linq;

namespace Chatan.Board
{
    internal static class ReadOnlyCopy
    {
        // AsReadOnly, not just ToArray: an array could be cast back and changed.
        public static IReadOnlyList<T> Of<T>(IEnumerable<T> items)
        {
            return Array.AsReadOnly((items ?? Enumerable.Empty<T>()).ToArray());
        }
    }
}
