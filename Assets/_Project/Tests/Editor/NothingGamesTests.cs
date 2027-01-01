using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Checks that every line the games of Nothing can say is in the file, for a young Nothing and for an old one.
/// </summary>
public class NothingGamesTests
{
    // The lines of each game. Update it with the games
    private static readonly string[] _lines =
    {
        "throw.ask", "throw.ask.again", "throw.ask.old", "throw.win", "throw.twice", "throw.cheat", "throw.miss", "throw.miss.again",
        "bumper.show", "bumper.ask", "bumper.win", "bumper.wrong", "bumper.turn", "bumper.cheat",
        "blue.show", "blue.ask", "blue.win", "blue.cheat",
        "brown.show", "brown.ask", "brown.win", "brown.cheat",
        "generator.show", "generator.ask", "generator.win", "generator.hint",
        "switch.show", "switch.ask", "switch.off", "switch.other", "switch.wake", "switch.hint", "switch.win",
        "trip.show", "trip.ask", "trip.on", "trip.aim", "trip.hint", "trip.win",
        "clicker.show", "clicker.ask", "clicker.win", "clicker.lost",
        "selector.show", "selector.ask", "selector.win", "selector.slow", "selector.one", "selector.few",
        "battery.show", "battery.ask", "battery.win", "battery.lost",
        "green.show", "green.ask", "green.win", "green.cheat",
        "orange.show", "orange.ask", "orange.win", "orange.miss", "orange.lost",
        "pinball.show", "pinball.ask", "pinball.win", "pinball.lost",
        "purple.show", "purple.ask", "purple.find.1", "purple.find.2", "purple.win", "purple.lost",
        "black.show", "black.ask", "black.win", "black.cheat",
        "beat.show", "beat.ask", "beat.win", "beat.early", "beat.late",
        "wait.show", "wait.ask", "wait.short", "wait.win", "wait.cheat",
        "fire.show", "fire.ask", "fire.win", "fire.win.burned", "fire.burn", "fire.breathless",
        "alt", "pass.1", "pass.2", "pass.3"
    };

    [Test]
    public void EveryLineOfTheGamesIsThere()
    {
        var lines = new Dictionary<string, Remark>();
        foreach (Remark remark in NothingLines.Load().lines) lines[remark.id] = remark;

        foreach (string id in _lines)
        {
            Assert.That(lines.ContainsKey("game." + id), id);
            Remark remark = lines["game." + id];
            Assert.That(remark.Kind, Is.EqualTo(RemarkKind.Game), id);
            Assert.That(remark.text, Is.Not.Empty, id);
            Assert.That(remark.young, Is.Not.Empty, id);
        }
    }
}
