using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// The points that the player pays or gets back, as small white dots between the score and a place of the world.
/// </summary>
public static class ScoreCoins
{
    private const int MaxCoins = 16;
    private const float Duration = 0.55f;
    private const float Delay = 0.03f;
    private const float Radius = 0.1f;
    private const float Spread = 0.5f;
    private const string SortingLayerName = "SomeParts";
    private const int SortingOrder = 70;
    private static readonly Vector2 ScorePlace = new Vector2(0.96f, 0.95f); // On the screen, from 0 to 1

    /// <summary>
    /// The points leave the score and fall on some places, one after the other.
    /// </summary>
    public static void Spend(List<Vector2> places, int points)
    {
        if (places.Count == 0 || !TryGetScore(out Vector2 score)) return;

        for (int i = 0; i < Mathf.Min(MaxCoins, points); i++) Throw(score, places[i % places.Count], i * Delay);
    }

    /// <summary>
    /// The points leave a place and go to the score.
    /// </summary>
    public static void GiveBack(Vector2 place, int points)
    {
        if (!TryGetScore(out Vector2 score)) return;

        for (int i = 0; i < Mathf.Min(MaxCoins, points); i++) Throw(place + Random.insideUnitCircle * Spread, score, i * Delay);
    }

    private static bool TryGetScore(out Vector2 score)
    {
        Camera view = Camera.main;
        score = view == null ? Vector2.zero : (Vector2)view.ViewportToWorldPoint(ScorePlace);
        return view != null;
    }

    private static void Throw(Vector2 start, Vector2 end, float delay)
    {
        Disc coin = new GameObject("Point").AddComponent<Disc>();
        coin.Radius = Radius * CameraController.ViewScale;
        coin.Color = Color.white;
        coin.SortingLayerID = SortingLayer.NameToID(SortingLayerName);
        coin.SortingOrder = SortingOrder;
        coin.transform.position = start;
        coin.transform.DOMove(end, Duration).SetDelay(delay).SetEase(Ease.InQuad).SetLink(coin.gameObject).OnComplete(() => Object.Destroy(coin.gameObject));
    }
}
