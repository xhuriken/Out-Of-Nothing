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
        "bumper.ask", "bumper.win", "bumper.wrong", "bumper.turn", "bumper.cheat",
        "blue.show", "blue.ask",
        "brown.show", "brown.ask", "brown.win", "brown.cheat",
        "generator.ask", "generator.win", "generator.hint",
        "switch.ask", "switch.off", "switch.other", "switch.wake", "switch.hint", "switch.win",
        "trip.ask", "trip.on", "trip.aim", "trip.hint", "trip.win",
        "clicker.ask", "clicker.win", "clicker.lost",
        "selector.ask", "selector.win", "selector.slow", "selector.one", "selector.few",
        "battery.ask", "battery.win", "battery.lost",
        "green.show", "green.ask", "green.win", "green.cheat",
        "orange.show", "orange.ask", "orange.win", "orange.miss", "orange.lost",
        "pinball.ask", "pinball.win", "pinball.lost",
        "purple.show", "purple.ask", "purple.find.1", "purple.find.2", "purple.win", "purple.lost",
        "black.ask", "black.win", "black.cheat",
        "beat.ask", "beat.move", "beat.win",
        "wait.ask", "wait.short", "wait.win",
        "fire.ask", "fire.win", "fire.win.burned", "fire.burn", "fire.breathless",
        "alt"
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
