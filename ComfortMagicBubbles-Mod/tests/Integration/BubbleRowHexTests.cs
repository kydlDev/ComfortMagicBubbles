// BubbleRowHexTests.cs - The Hex entry of a colour row stays in sync with Red / Green / Blue in both directions ...

using System;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;

namespace ComfortMagicBubbles.Tests.Integration;

/// <summary>
///     The Hex entry of a colour row stays in sync with Red / Green / Blue in both directions (user 2026-11-16: a hex
///     box for every colour in the F1 menu). The row class is internal to the mod, so the tests reach it through the
///     built DLL.
/// </summary>
public class BubbleRowHexTests
{
    private const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private string _path;

    [SetUp]
    public void SetUp()
    {
        _path = Path.Combine(Path.GetTempPath(), "cmb-hex-" + Guid.NewGuid().ToString("N") + ".cfg");
    }

    [TearDown]
    public void TearDown()
    {
        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
    }

    private static object Create(string path, int r, int g, int b)
    {
        Type rgb = ModAssembly.Type("ComfortMagicBubbles.Features.Bubbles.Domain.BubbleRgb");
        Type choice = ModAssembly.Type("ComfortMagicBubbles.Features.Bubbles.Domain.BubbleColorChoice");
        object color = Activator.CreateInstance(rgb, All, null, new object[] { r, g, b }, null);
        object seed = Activator.CreateInstance(choice, All, null, new[] { false, color }, null);
        return Activator.CreateInstance(ModAssembly.Type("ComfortMagicBubbles.Configuration.BubbleRowEntries"), All,
            null,
            new[] { new ConfigFile(path, true), "Test - Row", "the test row", seed }, null);
    }

    private static ConfigEntry<T> Entry<T>(object row, string name)
    {
        return (ConfigEntry<T>)row.GetType().GetProperty(name, All).GetValue(row, null);
    }

    private static int[] Channels(object row)
    {
        return new[] { Entry<int>(row, "Red").Value, Entry<int>(row, "Green").Value, Entry<int>(row, "Blue").Value };
    }

    [Test]
    public void NewRow_HexShowsTheSeedColour()
    {
        object row = Create(_path, 255, 128, 0);

        Assert.That(Entry<string>(row, "HexEntry").Value, Is.EqualTo("#FF8000"));
    }

    [Test]
    public void TypingHex_MovesRedGreenBlue()
    {
        object row = Create(_path, 0, 0, 0);

        Entry<string>(row, "HexEntry").Value = "#1A2B3C";

        Assert.That(Channels(row), Is.EqualTo(new[] { 0x1A, 0x2B, 0x3C }));
    }

    [Test]
    public void TypingHexInLowerCaseWithoutHash_IsNormalised()
    {
        object row = Create(_path, 0, 0, 0);

        Entry<string>(row, "HexEntry").Value = "00ffff";

        Assert.That(Entry<string>(row, "HexEntry").Value, Is.EqualTo("#00FFFF"));
        Assert.That(Entry<int>(row, "Blue").Value, Is.EqualTo(255));
    }

    [Test]
    public void MovingAChannel_RewritesTheHex()
    {
        object row = Create(_path, 10, 20, 30);

        Entry<int>(row, "Green").Value = 255;

        Assert.That(Entry<string>(row, "HexEntry").Value, Is.EqualTo("#0AFF1E"));
    }

    [TestCase("")]
    [TestCase("#12")]
    [TestCase("blue")]
    [TestCase("#GGGGGG")]
    public void WrongHex_IsPutBackToTheColourOfTheThreeNumbers(string text)
    {
        object row = Create(_path, 10, 20, 30);

        Entry<string>(row, "HexEntry").Value = text;

        Assert.That(Entry<string>(row, "HexEntry").Value, Is.EqualTo("#0A141E"));
        Assert.That(Channels(row), Is.EqualTo(new[] { 10, 20, 30 }));
    }

    [Test]
    public void SetHex_FromTheHub_UpdatesTheHexEntryToo()
    {
        object row = Create(_path, 0, 0, 0);

        Assert.That((bool)row.GetType().GetMethod("SetHex", All).Invoke(row, new object[] { "#FFFFFF" }), Is.True);

        Assert.That(Entry<string>(row, "HexEntry").Value, Is.EqualTo("#FFFFFF"));
    }

    [Test]
    public void AHexLeftOverInTheFile_IsRewrittenFromTheChannels()
    {
        File.WriteAllText(_path, "[Test - Row]\n\nRed = 1\n\nGreen = 2\n\nBlue = 3\n\nHex = #FFFFFF\n");

        object row = Create(_path, 9, 9, 9);

        Assert.That(Entry<string>(row, "HexEntry").Value, Is.EqualTo("#010203"));
    }
}
