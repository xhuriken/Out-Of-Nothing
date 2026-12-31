using UnityEngine;

/// <summary>
/// Draws the scene of the heritage over the whole view, with Heritage.shader. It works on two pictures of the real game:
/// the old world, that the hole deforms, and the First Ball alone. So nothing changes when it takes the place of the game, and the world can change behind it.
/// </summary>
public sealed class HeritageScreen
{
    // Over everything but the interface
    private const string Layer = "UI";
    private const int Order = 32000;

    // Half of the height of the old world in its picture: the walls, and the lines around them
    private const float WorldHalf = 22f;
    private const int MaxWorldPixels = 2880;
    private const int BallPixels = 1024;
    private const float BallHalf = 1f; // Its light is in its picture too
    private const int BallLayer = 31; // For the time of its picture

    private static readonly int WorldId = Shader.PropertyToID("_World");
    private static readonly int WorldHalfId = Shader.PropertyToID("_WorldHalf");
    private static readonly int BallLookId = Shader.PropertyToID("_BallLook");
    private static readonly int BallSizesId = Shader.PropertyToID("_BallSizes");
    private static readonly int CenterId = Shader.PropertyToID("_Center");
    private static readonly int ViewId = Shader.PropertyToID("_View");
    private static readonly int SheetId = Shader.PropertyToID("_Sheet");
    private static readonly int HoleId = Shader.PropertyToID("_Hole");
    private static readonly int FallId = Shader.PropertyToID("_Fall");
    private static readonly int BlowId = Shader.PropertyToID("_Blow");
    private static readonly int InsideId = Shader.PropertyToID("_Inside");
    private static readonly int BallId = Shader.PropertyToID("_Ball");
    private static readonly int ShieldId = Shader.PropertyToID("_Shield");
    private static readonly int RevealId = Shader.PropertyToID("_Reveal");

    private readonly ShaderQuad _quad;
    private readonly Camera _view;
    private RenderTexture _world;
    private RenderTexture _ball;

    public HeritageScreen(Material material, Transform parent, Camera view)
    {
        _view = view;
        _quad = new ShaderQuad("Screen", material, parent, Layer, Order) { IsShown = false };
    }

    /// <summary>
    /// Takes the picture of the old world, around the hole. The First Ball must not be in it.
    /// </summary>
    /// <param name="unit">Size of the zone, 1 for a height of 20.</param>
    public void PictureWorld(Vector2 center, float unit)
    {
        // As sharp as the screen, or the player would see the change
        int height = Mathf.Min(MaxWorldPixels, _view.pixelHeight * 2);
        _world = Create("Old World", Mathf.RoundToInt(height * _view.aspect), height);
        Take(_world, center, WorldHalf * unit, _view.cullingMask, _view.backgroundColor);
        _quad.Properties.SetTexture(WorldId, _world);
        _quad.Properties.SetVector(WorldHalfId, new Vector2(WorldHalf * _view.aspect, WorldHalf));
    }

    /// <summary>
    /// Takes the picture of the First Ball, with nothing around it.
    /// </summary>
    /// <param name="ring">Radius of its ring.</param>
    public void PictureBall(GameObject ball, float ring)
    {
        Renderer[] looks = ball.GetComponentsInChildren<Renderer>();
        int[] layers = System.Array.ConvertAll(looks, look => look.gameObject.layer);
        foreach (Renderer look in looks) look.gameObject.layer = BallLayer;
        _ball = Create("First Ball", BallPixels, BallPixels);
        Take(_ball, ball.transform.position, BallHalf, 1 << BallLayer, Color.black);
        for (int i = 0; i < looks.Length; i++) looks[i].gameObject.layer = layers[i];

        _quad.Properties.SetTexture(BallLookId, _ball);
        _quad.Properties.SetVector(BallSizesId, new Vector2(BallHalf, ring));
    }

    public void Draw(in HeritagePicture picture, float clock)
    {
        MaterialPropertyBlock values = _quad.Properties;
        values.SetVector(CenterId, picture.Center);
        values.SetVector(ViewId, new Vector4(picture.View, clock, picture.Light, picture.Dim));
        values.SetVector(SheetId, new Vector4(picture.Grip, picture.Flow, picture.Snap, 0f));
        values.SetVector(HoleId, new Vector4(picture.Hole, picture.Power, picture.Flash, 0f));
        values.SetVector(FallId, new Vector4(picture.Turn, picture.Disc, 0f, 0f));
        values.SetVector(BlowId, picture.Blow);
        values.SetVector(InsideId, new Vector4(picture.Inside, picture.Fall, picture.Gather, 0f));
        values.SetVector(BallId, new Vector4(picture.Ball.x, picture.Ball.y, picture.Ball.z, picture.Beat));
        values.SetVector(ShieldId, new Vector4(picture.Shield, picture.ShieldLight, picture.Heat, picture.Aura));
        values.SetFloat(RevealId, picture.Reveal);
        _quad.IsShown = true;
        _quad.Cover(_view);
        _quad.Apply();
    }

    public void Release()
    {
        Free(ref _world);
        Free(ref _ball);
    }

    /// <summary>
    /// The old world is gone from the screen: its picture is large.
    /// </summary>
    public void ForgetWorld() => _quad.Properties.SetTexture(WorldId, Texture2D.blackTexture);

    private RenderTexture Create(string name, int width, int height)
    {
        // Same colors as the screen: the ground is not the same with and without HDR.
        // The hole makes far things small: without the smaller copies, they would sparkle
        RenderTexture picture = new RenderTexture(width, height, 0, _view.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default)
        {
            name = name,
            useMipMap = true,
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Clamp,
            anisoLevel = 4
        };
        picture.Create();
        return picture;
    }

    private void Take(RenderTexture picture, Vector2 center, float half, int layers, Color background)
    {
        Camera camera = new GameObject("Picture Camera").AddComponent<Camera>();
        camera.CopyFrom(_view);
        camera.enabled = false;
        camera.targetTexture = picture;
        camera.cullingMask = layers;
        camera.backgroundColor = background;
        camera.rect = new Rect(0f, 0f, 1f, 1f);
        camera.aspect = (float)picture.width / picture.height;
        camera.orthographicSize = half;
        camera.transform.position = new Vector3(center.x, center.y, _view.transform.position.z);
        camera.Render();
        camera.targetTexture = null;
        Object.Destroy(camera.gameObject);
    }

    private static void Free(ref RenderTexture picture)
    {
        if (picture == null) return;
        picture.Release();
        Object.Destroy(picture);
        picture = null;
    }
}
