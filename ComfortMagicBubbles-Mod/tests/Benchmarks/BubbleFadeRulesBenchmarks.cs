using BenchmarkDotNet.Attributes;
using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.Benchmarks
{
    /// Coverage-suite benchmark (skill microbenchmarking, use case 1) of the auto-fade rules (D-019): they run every frame for every bubble on
    /// screen, so their cost and allocations are tracked here. Comparison axis: the situations side by side, and this table against later builds
    /// (tests/_quality/benchmarks.md). Inputs come from fields set in GlobalSetup, results are returned, no loops.
    [MemoryDiagnoser]
    public class BubbleFadeRulesBenchmarks
    {
        /// The situations a bubble can be in: nothing applies (the common frame), every rule applies, the camera inside the fade distance.
        public enum Situation
        {
            Quiet,
            EveryRule,
            CameraNear,
        }

        private BubbleFadeSettings _settings;
        private BubbleFadeFacts _facts;
        private BubbleFade _current;
        private BubbleFade _target;
        private float _frameSeconds;

        [Params(Situation.Quiet, Situation.EveryRule, Situation.CameraNear)]
        public Situation Case { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            _settings = new BubbleFadeSettings();
            _facts = new BubbleFadeFacts { CameraDistanceMetres = 50f, BubbleRadiusMetres = 2f };
            if (Case == Situation.EveryRule)
            {
                _facts = new BubbleFadeFacts
                {
                    BubbledCharactersNearby = 4, InCrowdArea = true, Indoors = true, Mounted = true, Aiming = true, Building = true, Night = true,
                    CameraDistanceMetres = 1f, BubbleRadiusMetres = 2f,
                };
            }
            else if (Case == Situation.CameraNear)
            {
                _facts.CameraDistanceMetres = 3.5f;
            }

            _current = BubbleFade.None;
            _target = BubbleFadeRules.Target(_settings, _facts);
            _frameSeconds = 1f / 120f;
        }

        /// The decision of one bubble in one frame. (BubbleFade is internal: both factors are returned as one number, so neither is optimised away.)
        [Benchmark]
        public float Target()
        {
            var fade = BubbleFadeRules.Target(_settings, _facts);
            return fade.Opacity + fade.Light;
        }

        /// One blend step of one bubble in one frame.
        [Benchmark]
        public float Step()
        {
            var fade = BubbleFadeRules.Step(_current, _target, _frameSeconds, _settings.BlendSeconds);
            return fade.Opacity + fade.Light;
        }

        /// What a frame costs per bubble: the decision, the blend step and the look that carries the result to the material.
        [Benchmark]
        public float FrameOfOneBubble()
        {
            var next = BubbleFadeRules.Step(_current, BubbleFadeRules.Target(_settings, _facts), _frameSeconds, _settings.BlendSeconds);
            return BubbleLook.Game.WithFade(next).ScaleAlpha(_frameSeconds);
        }
    }
}
