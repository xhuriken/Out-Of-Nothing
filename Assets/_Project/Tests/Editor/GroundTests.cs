using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

/// <summary>
/// Checks the ground map: every heavy body bends the real ground, however many there are. It reads the same textures as the background.
/// </summary>
public class GroundTests : BallPlayModeTests
{
    [UnityTest]
    public IEnumerator Ground_BendsUnderEveryBrownBall()
    {
        CreateCamera();
        Create("Main/ZONE");
        yield return null;
        var balls = new BallEntity[40];
        for (int i = 0; i < balls.Length; i++) balls[i] = Spawn("BrownBallSO", new Vector2(i % 8 * 2f - 7f, i / 8 * 2f - 4f));
        yield return null;
        yield return null;

        foreach (BallEntity ball in balls)
        {
            ReadGround(ball.transform.position, out Vector4 bend, out _);
            Assert.Greater(bend.w, 0.5f, $"the ground does not feel the ball at {ball.transform.position}");
        }
    }

    [UnityTest]
    public IEnumerator Ground_IsNotTornByAPile_AndIsFlatWithoutBodies()
    {
        CreateCamera();
        Vector2 center = new Vector2(4f, 3f);
        Vector2 place = center + new Vector2(0.4f, 0.4f);
        CreateWeight(center);
        yield return null;
        yield return null;
        ReadGround(place, out Vector4 alone, out Vector4 aloneLight);
        Assert.Greater(alone.x, 0.1f, "the ground is pulled to the body");
        Assert.Greater(alone.y, 0.1f, "the ground is pulled to the body");

        for (int i = 0; i < 99; i++) CreateWeight(center);
        yield return null;
        yield return null;
        ReadGround(place, out Vector4 pile, out Vector4 pileLight);
        Assert.AreEqual(alone.x, pile.x, 0.01f);
        Assert.AreEqual(alone.y, pile.y, 0.01f);
        Assert.AreEqual(aloneLight.w, pileLight.w, 0.01f);

        foreach (GroundWeight weight in Object.FindObjectsByType<GroundWeight>(FindObjectsSortMode.None)) Object.Destroy(weight.gameObject);
        yield return null;
        yield return null;
        Assert.AreEqual(Vector4.zero, Shader.GetGlobalVector("_GroundArea"), "nothing is drawn nor read");
    }

    [UnityTest]
    public IEnumerator Shop_PushesTheGroundAway_WhereverItGoes()
    {
        CreateCamera();
        Shop shop = Create("Machines/Shop", new Vector2(4f, -2f)).GetComponentInChildren<Shop>();
        yield return null;
        yield return null;
        AssertPushed(shop);

        Vector2 start = shop.transform.position;
        shop.transform.position = start + new Vector2(-8f, 4f);
        yield return Play(2f);
        AssertPushed(shop);
        ReadGround(start, out Vector4 left, out _);
        Assert.Less(left.w, 0.01f, "nothing stays behind it");
    }

    [UnityTest]
    public IEnumerator FirstBall_LightsTheGroundUnderIt_WhenItMoves()
    {
        CreateCamera();
        Transform ball = Create("Balls/FirstBall", new Vector2(3f, 2f)).transform;
        yield return null;
        yield return null;
        AssertLit(ball);

        Vector2 start = ball.position;
        ball.position = start + new Vector2(-6f, -3f);
        yield return Play(2f);
        AssertLit(ball);
        ReadGround(start, out _, out Vector4 left);
        Assert.Less(left.w, 0.01f, "nothing stays behind it");
    }

    private static void AssertPushed(Shop shop)
    {
        ReadGround((Vector2)shop.transform.position + Vector2.right * 1.6f, out Vector4 bend, out Vector4 light);
        Assert.Less(bend.x, -0.1f, "the ground goes away from the shop");
        Assert.Greater(light.w, 0.3f);
    }

    private static void AssertLit(Transform ball)
    {
        ReadGround(ball.position, out _, out Vector4 light);
        Assert.Greater(light.w, 0.3f);
        Assert.Greater(light.z, light.y, "it is violet");
    }

    private static void CreateCamera()
    {
        var camera = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        camera.transform.position = Vector3.back * 10f;
        camera.orthographic = true;
        camera.orthographicSize = 12f;
    }

    private static void CreateWeight(Vector2 position)
    {
        var body = new GameObject("Weight");
        body.transform.position = position;
        body.AddComponent<GroundWeight>();
    }

    /// <summary>
    /// Reads the map at a place, like the background does (ReadGroundMap in ElasticGround.hlsl).
    /// </summary>
    /// <param name="bend">x and y: where the ground goes, w: how much the bodies are felt there.</param>
    /// <param name="light">x, y and z: color, w: strength.</param>
    private static void ReadGround(Vector2 place, out Vector4 bend, out Vector4 light)
    {
        bend = ReadPixel("_GroundBend", place);
        float felt = bend.w;
        bend /= Mathf.Max(felt, 0.0001f);
        light = ReadPixel("_GroundLight", place) / Mathf.Max(felt, 0.0001f);
        bend.w = felt;
    }

    private static Vector4 ReadPixel(string map, Vector2 place)
    {
        Vector4 area = Shader.GetGlobalVector("_GroundArea");
        Texture texture = Shader.GetGlobalTexture(map);
        int x = (int)((place.x - area.x) * area.z * texture.width);
        int y = (int)((place.y - area.y) * area.w * texture.height);

        AsyncGPUReadbackRequest pixels = AsyncGPUReadback.Request(texture, 0, TextureFormat.RGBAFloat);
        pixels.WaitForCompletion();
        return pixels.GetData<Vector4>()[y * texture.width + x];
    }
}
