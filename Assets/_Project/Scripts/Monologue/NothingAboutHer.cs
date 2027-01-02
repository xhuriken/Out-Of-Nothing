using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What Nothing says about the Rainbow Hole. She makes, he undoes: he judges what she made, gives her orders, and never says that he likes her.
/// The words about her have her colors, and the ball he judges has its own. She listens as soon as he speaks of her, from the edge of the view if the player does not see her.
/// She answers with her moods only. NothingVoice still decides if he talks, and each line comes once.
/// </summary>
public class NothingAboutHer
{

    // A ball is often a step of a wish, and he is quiet for 15 seconds after a step
    private const float Patience = 30f;
    private const float Gap = 300f; // Seconds of play between two lines about her

    private const float ReplyDelay = 6f;
    private const float MoodDelay = 1.2f;
    private const float StayDelay = 90f;
    private const float FarDelay = 60f;
    private const float FarWay = 6f; // How much farther the player must take her

    private const int OrderMeals = 150;
    private const double CopyTime = 2400d;
    private const float KeptTime = 480f;

    private const string BlueId = "BlueBall";

    private readonly NothingVoice _voice;
    private readonly NothingSenses _senses;
    private readonly List<(float time, Func<bool> isTrue, Action act)> _next = new List<(float, Func<bool>, Action)>();
    private Shop _shop;
    private double _lastLine = double.NegativeInfinity;
    private bool _wasClose;
    private bool _wasHeld;
    private float _startDistance;

    public NothingAboutHer(NothingVoice voice, NothingSenses senses)
    {
        _voice = voice;
        _senses = senses;
    }

    private VoiceMemory Memory => _voice.Memory;
    private float Distance => _senses.Hole != null ? Vector2.Distance(_shop.transform.position, _senses.Hole.transform.position) : 0f;

    public void Listen()
    {
        _voice.Said += OnSaid;
        BlackHole.Eaten += OnEaten;
        Trash.Thrown += OnThrownAway;
    }

    public void StopListening()
    {
        _voice.Said -= OnSaid;
        BlackHole.Eaten -= OnEaten;
        Trash.Thrown -= OnThrownAway;
    }

    private void Suggest(string id, float patience = Patience, float delay = 0f, Func<Component> where = null, BallDataSO ball = null)
    {
        if (_shop != null && Memory.playTime - _lastLine >= Gap) _voice.Suggest(id, patience, word: ball == null ? string.Empty : Name(ball), delay: delay, where: where);
    }

    /// <summary>
    /// The name of a ball, in its color.
    /// </summary>
    private static string Name(BallDataSO ball) => $"<color=#{ColorUtility.ToHtmlStringRGB(JournalPage.GetReadable(ball.color))}>{WishManager.GetName(ball)}</color>";

    #region What he notices

    private void OnEaten(BallEntity ball, double points)
    {
        if (ball.Maker is RedMaterialisatorMachine && !ball.IsFromHand) Suggest("her.machine", ball: ball.Data);
        else if (ball.Data.id == BlueId) Suggest("her.blue", ball: ball.Data);
        else if (ball.Behavior is OrangeBallBehavior) Suggest("her.orange", ball: ball.Data);
        else if (ball.Behavior is PurpleBallBehavior) Suggest("her.purple", ball: ball.Data);
    }

    private void OnThrownAway(IDraggable thing)
    {
        // He first finds out that there is a trash
        if (thing is BallEntity && Memory.said.Contains("trash.first")) Suggest("her.trash");
    }

    /// <summary>
    /// Looks at where she is, and at her balls. Call it a few times per second.
    /// </summary>
    public void Look()
    {
        if (_shop == null)
        {
            _next.Clear();
            _shop = UnityEngine.Object.FindAnyObjectByType<Shop>();
            if (_shop == null) return;

            _wasClose = _shop.IsNearHole;
            _wasHeld = false;
        }

        Reply();
        LookAtPlace();

        if (Memory.counts.eaten >= OrderMeals) Suggest("her.order", 1.5f);
        if (Memory.playTime >= CopyTime) Suggest("her.copy", 1.5f);
        BallEntity kept = FindKeptBall();
        if (kept != null) Suggest("her.kept", 1.5f, where: () => kept);

        // Just before he can eat her
        if (Memory.said.Contains("heritage.hint") && Heritage.CanBegin) _voice.Suggest("her.end");
    }

    private void LookAtPlace()
    {
        bool isClose = _shop.IsNearHole;
        bool isHeld = _shop.IsBeingDragged;
        if (isHeld && !_wasHeld) _startDistance = Distance;
        if (isClose && !_wasClose && isHeld) Suggest("her.near");
        if (!isHeld && _wasHeld && Distance > _startDistance + FarWay) Suggest("her.far");
        _wasClose = isClose;
        _wasHeld = isHeld;
    }

    /// <summary>
    /// Finds a ball in the view that the player bought, and that has done nothing for a long time.
    /// </summary>
    private static BallEntity FindKeptBall()
    {
        foreach (BallEntity ball in BallSystem.Balls)
        {
            bool isBought = ball.Data.id == BlueId || ball.Behavior is OrangeBallBehavior or PurpleBallBehavior;
            if (isBought && ball.IdleTime >= KeptTime && !ball.IsProcessing && !ball.IsAttracted && ball.Pen == null && CameraController.IsInView(ball.transform.position, 0f)) return ball;
        }
        return null;
    }

    #endregion

    #region What follows

    private void OnSaid(string id)
    {
        if (!id.StartsWith("her.") || _shop == null) return;

        _lastLine = Memory.playTime;
        _shop.Listen();
        switch (id)
        {
            case "her.blue":
                Feel(Mood.Anger);
                Add(ReplyDelay, null, () => Answer("her.blue.after"));
                break;
            case "her.orange":
                Feel(Mood.Anger);
                break;
            case "her.purple":
                Feel(Mood.Joy);
                break;
            case "her.order":
                Feel(Mood.Refusal);
                Add(ReplyDelay, null, () => Answer("her.order.after"));
                break;
            case "her.near":
                Add(StayDelay, () => _shop.IsNearHole, () => Answer("her.near.after"));
                break;
            case "her.trash":
                Feel(Mood.Sadness);
                break;
            case "her.copy":
                Feel(Mood.Refusal);
                break;
            case "her.far":
                Feel(Mood.Sadness);
                Add(FarDelay, () => Distance > _startDistance + FarWay, () => Answer("her.far.after"));
                break;
        }
    }

    private void Answer(string id)
    {
        _voice.SayInGame(id, null);
        _shop.Listen();
    }

    private void Feel(Mood mood) => _next.Add((Time.time + MoodDelay, null, () => _shop.Feel(mood)));

    private void Add(float delay, Func<bool> isTrue, Action act) => _next.Add((Time.time + delay, isTrue ?? (() => true), act));

    /// <summary>
    /// Does what comes after a line. A word waits until he can talk, and is dropped if it makes no sense anymore.
    /// </summary>
    private void Reply()
    {
        for (int i = _next.Count - 1; i >= 0; i--)
        {
            var (time, isTrue, act) = _next[i];
            bool isWord = isTrue != null;
            if (Time.time < time || isWord && !_voice.CanSpeak()) continue;

            _next.RemoveAt(i);
            if (!isWord || isTrue()) act();
        }
    }

    #endregion
}
