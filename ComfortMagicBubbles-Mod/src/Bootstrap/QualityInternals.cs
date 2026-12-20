// QualityInternals.cs - Only in the test-quality build (_agent\tools\test-quality.ps1, Stryker mutates this ...

#if KYDL_QUALITY
// Only in the test-quality build (_agent\tools\test-quality.ps1, Stryker mutates this project): the unit tests reach
// the mod's internal types here instead of through a linked copy of the source. The shipped DLL never contains this
// attribute.
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("ComfortMagicBubbles.UnitTests")]
#endif
