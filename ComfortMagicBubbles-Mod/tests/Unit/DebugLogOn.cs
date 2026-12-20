// DebugLogOn.cs - runs every unit test with the debug log connected, so the pure code's log lines are executed too.

using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles;

/// <summary>
///     PROJECT_RULES 8: the pure code logs through RuleLog only while debug logging is on. The unit tests run with it
///     on and a sink that drops the lines, so a log line that throws (null, format) fails a test and the lines count as
///     covered.
/// </summary>
[SetUpFixture]
public class DebugLogOn
{
    [OneTimeSetUp]
    public void ConnectLog()
    {
        RuleLog.Sink = _ => { };
        RuleLog.DebugOn = () => true;
    }

    [OneTimeTearDown]
    public void DisconnectLog()
    {
        RuleLog.Sink = null;
        RuleLog.DebugOn = null;
    }
}
