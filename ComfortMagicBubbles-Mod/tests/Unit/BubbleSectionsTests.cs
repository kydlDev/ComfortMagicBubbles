// BubbleSectionsTests.cs - The names of the bubble kinds and the move of the config values saved by version 1.0.0 ...

using System;
using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.UnitTests;

/// <summary>
///     The names of the bubble kinds and the move of the config values saved by version 1.0.0 (user, 2026-11-16:
///     English in-game names of the staves, "Appearance" instead of "Look", Reflection as a switch).
/// </summary>
[TestFixture]
public class BubbleSectionsTests
{
    [TestCase(BubbleKind.StaffShield, "Staff of Protection", "Staff of Shield")]
    [TestCase(BubbleKind.FrostOrbs, "Northern Vengeance", "Staff of Frost Orbs")]
    [TestCase(BubbleKind.GoblinShield, "Goblin Shaman shield", "Goblin Shaman shield")]
    public void Kind_HasItsEnglishInGameName_AndRemembersTheOldOne(BubbleKind kind, string name, string old)
    {
        Assert.Multiple(() =>
        {
            Assert.That(BubbleSections.Kind(kind), Is.EqualTo(name));
            Assert.That(BubbleSections.OldKind(kind), Is.EqualTo(old));
            Assert.That(BubbleSections.AppearanceOf(kind), Is.EqualTo(name + " - Appearance"));
        });
    }

    [TestCase("Staff of Shield - Look", "Staff of Protection - Appearance")]
    [TestCase("Staff of Shield - Yourself", "Staff of Protection - Yourself")]
    [TestCase("Staff of Shield - Player: Bjorn", "Staff of Protection - Player: Bjorn")]
    [TestCase("Staff of Frost Orbs - Look", "Northern Vengeance - Appearance")]
    [TestCase("Staff of Frost Orbs - Tamed animals", "Northern Vengeance - Tamed animals")]
    [TestCase("Goblin Shaman shield - Look", "Goblin Shaman shield - Appearance")]
    [TestCase("Goblin Shaman shield - Other creatures", "Goblin Shaman shield - Other creatures")]
    [TestCase("Staff of Protection - Appearance", "Staff of Protection - Appearance")]
    [TestCase("Northern Vengeance - Look", "Northern Vengeance - Look")]
    [TestCase("Auto-fade", "Auto-fade")]
    [TestCase("General", "General")]
    [TestCase("Staff of Shield", "Staff of Shield")]
    [TestCase("", "")]
    [TestCase(null, null)]
    public void Migrate_MovesTheSectionsOfVersionOne_AndLeavesEverythingElse(string saved, string expected)
    {
        Assert.That(BubbleSections.Migrate(saved), Is.EqualTo(expected));
    }

    [TestCase("Staff of Protection - Appearance", true)]
    [TestCase("Goblin Shaman shield - Appearance", true)]
    [TestCase("Staff of Protection - Yourself", false)]
    [TestCase("Appearance", false)]
    [TestCase("Staff of Protection - Appearance 2", false)]
    [TestCase(null, false)]
    public void IsAppearance_OnlyTheMainSettingsSections(string section, bool expected)
    {
        Assert.That(BubbleSections.IsAppearance(section), Is.EqualTo(expected));
    }

    // The Colour panel at the end of a staff's F6 tab draws the colour sections of THAT staff instead of plain entries
    // (user, 2026-11-17).
    [TestCase(BubbleKind.StaffShield, "Staff of Protection - Yourself", true)]
    [TestCase(BubbleKind.StaffShield, "Staff of Protection - Other players", true)]
    [TestCase(BubbleKind.StaffShield, "Staff of Protection - Player: Bjornita", true)]
    [TestCase(BubbleKind.StaffShield, "Staff of Protection - Appearance",
        false)] // the staff's own settings stay plain entries
    [TestCase(BubbleKind.StaffShield, "Northern Vengeance - Yourself", false)] // another staff's panel draws that one
    [TestCase(BubbleKind.FrostOrbs, "Northern Vengeance - Tamed animals", true)]
    [TestCase(BubbleKind.FrostOrbs, "Northern Vengeance - Appearance", false)]
    [TestCase(BubbleKind.StaffShield, "Staff of Protection", false)] // no separator: not a section of the kind
    [TestCase(BubbleKind.StaffShield, "Staff of Protection - ",
        true)] // a blank row name is still a colour section of the kind
    [TestCase(BubbleKind.StaffShield, "General", false)]
    [TestCase(BubbleKind.StaffShield, "Auto-fade", false)]
    [TestCase(BubbleKind.StaffShield, "DebugLog", false)]
    [TestCase(BubbleKind.StaffShield, "", false)]
    [TestCase(BubbleKind.StaffShield, null, false)]
    public void IsColour_OnlyTheColourSectionsOfThatKind(BubbleKind kind, string section, bool expected)
    {
        Assert.That(BubbleSections.IsColour(section, kind), Is.EqualTo(expected));
    }

    [Test]
    public void IsColour_EveryKind_OwnsItsColourSections_AndNoOtherKindDoes()
    {
        foreach (BubbleKind kind in Enum.GetValues(typeof(BubbleKind)))
        {
            string section = BubbleSections.Kind(kind) + " - Yourself";
            foreach (BubbleKind other in Enum.GetValues(typeof(BubbleKind)))
            {
                Assert.That(BubbleSections.IsColour(section, other), Is.EqualTo(other == kind),
                    $"'{section}' for {other}");
            }

            Assert.That(BubbleSections.IsColour(BubbleSections.AppearanceOf(kind), kind), Is.False,
                "the appearance section of " + kind);
        }
    }

    // Reflection was 0-100 (only 100 kept the game's shine): 100 becomes ON, everything lower OFF.
    [TestCase("Staff of Protection - Appearance", "Reflection", "100", "true")]
    [TestCase("Staff of Protection - Appearance", "Reflection", "99", "false")]
    [TestCase("Staff of Protection - Appearance", "Reflection", "0", "false")]
    [TestCase("Staff of Protection - Appearance", "Reflection", " 40 ", "false")]
    [TestCase("Staff of Protection - Appearance", "Reflection", "true", "true")]
    [TestCase("Staff of Protection - Appearance", "Reflection", "false", "false")]
    [TestCase("Staff of Protection - Appearance", "Reflection", null, null)]
    [TestCase("Staff of Protection - Appearance", "Opacity", "40", "40")]
    [TestCase("Staff of Protection - Yourself", "Reflection", "40", "40")]
    [TestCase("Auto-fade", "Reflection", "40", "40")]
    public void MigrateValue_TurnsTheOldReflectionNumberIntoASwitch(string section, string key, string saved,
        string expected)
    {
        Assert.That(BubbleSections.MigrateValue(section, key, saved), Is.EqualTo(expected));
    }
}
