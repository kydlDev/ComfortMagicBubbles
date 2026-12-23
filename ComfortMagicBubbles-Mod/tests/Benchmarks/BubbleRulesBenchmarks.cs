using BenchmarkDotNet.Attributes;
using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.Benchmarks;

/// Coverage-suite benchmark of BubbleRules.TryGetKind: the mod asks it for EVERY object the world creates (postfix on
/// ZNetScene.CreateObject) and for every start-effect object, so it must stay cheap and allocation-light for names that
/// are no bubble. Inputs are the object names the game really passes: an ordinary creature, a piece, and the three
/// bubbles (instances carry "(Clone)").
// Runs: loaded object
[MemoryDiagnoser]
public class BubbleRulesBenchmarks
{
    private string _name;

    [Params("Boar(Clone)", "piece_chest_wood(Clone)", "vfx_StaffShield(Clone)", "vfx_GoblinShield(Clone)",
        "vfx_FrostOrbs")]
    public string ObjectName { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _name = ObjectName;
    }

    [Benchmark]
    public bool TryGetKind()
    {
        return BubbleRules.TryGetKind(_name, out _);
    }
}
