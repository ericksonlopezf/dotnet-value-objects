// Copyright © Erickson Lopez. MIT License.
using System.Threading.Tasks;

namespace EricksonLopez.ValueObjects.Samples;

/// <summary>
/// Contract implemented by every progressive showcase level.
/// </summary>
public interface ILevel
{
    /// <summary>Gets the zero-based pedagogical level index.</summary>
    int LevelNumber { get; }

    /// <summary>Gets the concise English title displayed in console menus and headers.</summary>
    string Title { get; }

    /// <summary>Executes the level demonstrations deterministically without blocking external I/O.</summary>
    Task RunAsync();
}
