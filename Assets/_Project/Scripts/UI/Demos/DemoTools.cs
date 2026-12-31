using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// The scenes of what the player does with several things at once: the selection, the drawings, and the trash.
/// </summary>
internal static partial class DemoScenes
{
    #region Selection

    private static readonly int HalfId = Shader.PropertyToID("_Half");
    private static readonly int CornerId = Shader.PropertyToID("_Corner");
    private static readonly int BoxSizeId = Shader.PropertyToID("_Size");
    private static readonly int BoxStartId = Shader.PropertyToID("_Start");
    private static readonly int BoxShownId = Shader.PropertyToID("_Shown");

    private static readonly Vector2[] Group = { new Vector2(-0.8f, 0.7f), new Vector2(0.75f, 0.85f), new Vector2(0.1f, -0.65f) };

    /// <summary>
    /// Shows that something is selected, with the arcs of the game around its shape. They stay on it.
    /// </summary>
    private static DemoActor Surround(DemoStage stage, DemoProps props, DemoActor target, float start)
    {
        // The same as in SelectionHighlight
        const float Gap = 0.15f;
        const float Margin = 0.45f;
        const float MachineCorner = 0.3f;
        Vector2 half = target.Look.Size * 0.5f + Vector2.one * Gap;
        Vector2 quad = half + Vector2.one * Margin;
        DemoActor halo = stage.AddQuad(out MeshRenderer renderer, props.halo, quad * 2f, HandOrder - 1);
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetVector(HalfId, new Vector4(half.x, half.y, quad.x, quad.y));
        block.SetFloat(CornerId, target.Look.IsRound ? Mathf.Min(half.x, half.y) : MachineCorner);
        renderer.SetPropertyBlock(block);
        stage.Always(time =>
        {
            halo.Place = target.Place;
            halo.Turn = target.Turn;
        });
        stage.Play(start, 0.25f, progress => halo.Size = progress, Ease.OutBack);
        return halo;
    }

    /// <summary>
    /// The hand draws a box from a corner to another one.
    /// </summary>
    /// <returns>When it lets it go.</returns>
    private static float DrawBox(DemoStage stage, DemoProps props, Hand hand, float start, Vector2 from, Vector2 to)
    {
        const float PixelsPerUnit = 60f;
        const float Fade = 0.18f;
        hand.Hold(start - 0.1f, true);
        float drawn = hand.Go(start, 1.1f, to);
        hand.Hold(drawn, false);

        DemoActor box = stage.AddQuad(out MeshRenderer renderer, props.box, Vector2.one, HandOrder - 2);
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetVector(BoxStartId, new Vector4(from.x > to.x ? 1f : 0f, from.y > to.y ? 1f : 0f));
        stage.Always(time =>
        {
            Vector2 corner = time < drawn ? hand.Place : to;
            Vector2 size = new Vector2(Mathf.Abs(corner.x - from.x), Mathf.Abs(corner.y - from.y));
            box.Size = time > start && time < drawn + Fade ? 1f : 0f;
            box.Shape = size;
            box.Place = (from + corner) * 0.5f;
            block.SetVector(BoxSizeId, size * PixelsPerUnit);
            block.SetFloat(BoxShownId, 1f - GetPart(time - drawn, Fade));
            renderer.SetPropertyBlock(block);
        });
        return drawn;
    }

    /// <summary>
    /// The hand draws a box around the balls: they are all selected when it lets go.
    /// </summary>
    private static void Select(DemoStage stage, DemoProps props, DocPage page)
    {
        stage.View = new Vector2(4.6f, 3.6f);
        Vector2 from = new Vector2(-1.8f, 1.8f);
        Hand hand = new Hand(stage, from);
        float drawn = DrawBox(stage, props, hand, 0.6f, from, new Vector2(1.8f, -1.7f));
        foreach (DemoActor ball in AddGroup(stage, page, Vector2.zero)) stage.Shrink(Surround(stage, props, ball, drawn), drawn + 1.6f, 0.2f);
        hand.Go(drawn + 1.7f, 0.7f, from);
        stage.EndAfter(drawn + 2.4f);
    }

    /// <summary>
    /// The hand drags one of the selected balls, and the other ones follow.
    /// </summary>
    private static void Carry(DemoStage stage, DemoProps props, DocPage page)
    {
        stage.View = new Vector2(4.6f, 3.6f);
        Vector2 left = new Vector2(-2f, -0.4f);
        Vector2 way = new Vector2(3.8f, 0.7f);
        List<DemoActor> balls = AddGroup(stage, page, left);
        Hand hand = new Hand(stage, left + Group[0]);
        hand.Hold(0.4f, true);
        float there = hand.Go(0.6f, 1.2f, left + Group[0] + way);
        float back = hand.Go(there + 0.5f, 1.2f, left + Group[0]);
        hand.Hold(back + 0.1f, false);
        stage.Always(time =>
        {
            // The others are late, like behind an elastic
            for (int i = 0; i < balls.Count; i++)
            {
                float late = time - 0.06f * i;
                float go = Mathf.SmoothStep(0f, 1f, GetPart(late - 0.6f, 1.2f)) - Mathf.SmoothStep(0f, 1f, GetPart(late - there - 0.5f, 1.2f));
                balls[i].Place = i > 0 ? left + Group[i] + way * go : hand.Place;
            }
        });
        foreach (DemoActor ball in balls) Surround(stage, props, ball, 0f);
        stage.EndAfter(back + 0.3f);
    }

    private static List<DemoActor> AddGroup(DemoStage stage, DocPage page, Vector2 center)
    {
        List<DemoActor> group = new List<DemoActor>();
        for (int i = 0; i < page.enter.Count && i < Group.Length; i++) group.Add(stage.Add(page.enter[i], center + Group[i], 1f));
        return group;
    }

    /// <summary>
    /// The box goes over a machine and some balls, and only takes the balls. They stick together, then follow the hand.
    /// </summary>
    private static void Sort(DemoStage stage, DemoProps props, DocPage page)
    {
        const float Gather = 0.45f;
        const float ClusterRadius = 0.5f;
        stage.View = new Vector2(5f, 3.8f);
        stage.AddMachine(props.redMaterialiser, new Vector2(-1.7f, 0f));
        Vector2 center = new Vector2(1f, 0f);
        Vector2 from = new Vector2(-3.3f, 2.4f);
        Vector2 carried = new Vector2(1.6f, 1.2f);
        Hand hand = new Hand(stage, from);
        float drawn = DrawBox(stage, props, hand, 0.6f, from, new Vector2(3.1f, -2.4f));
        float held = hand.Go(drawn + 0.5f, 0.5f, center);
        hand.Hold(held, true);
        float there = hand.Go(held + 0.15f, 0.8f, center + carried);
        hand.Hold(there + 0.4f, false);
        float away = there + 0.7f;

        for (int i = 0; i < page.enter.Count; i++)
        {
            Vector2 side = Quaternion.Euler(0f, 0f, 45f + 360f * i / page.enter.Count) * Vector2.up;
            Vector2 home = center + new Vector2(side.x * 1.5f, side.y * 1.9f);
            Vector2 stuck = side * ClusterRadius;
            DemoActor ball = stage.Add(page.enter[i], home, 1f);
            stage.Always(time =>
            {
                float near = Mathf.SmoothStep(0f, 1f, GetPart(time - drawn - 0.15f, Gather)) - Mathf.SmoothStep(0f, 1f, GetPart(time - away, 0.7f));
                Vector2 middle = time < held ? center : hand.Place;
                ball.Place = Vector2.Lerp(home, middle + stuck, near);
            });
            stage.Shrink(Surround(stage, props, ball, drawn), away, 0.2f);
        }
        hand.Go(away + 0.7f, 0.6f, from);
        stage.EndAfter(away + 1.3f);
    }

    #endregion

    #region Drawing

    // A small factory, from its middle: a generator, its cable, and a machine
    private static readonly Vector2[] Factory = { new Vector2(-2.1f, 0f), new Vector2(-0.2f, 0.4f), new Vector2(1.7f, 0f) };

    // Size of the drawing on the screen of the blueprint
    private const float ScreenSize = 0.2f;

    private static DemoActor[] AddFactory(DemoStage stage, DemoProps props, Vector2 center, float size, bool isDrawing)
    {
        GameObject[] prefabs = { props.generator, props.yellow.prefab.gameObject, props.redMaterialiser };
        DemoActor[] factory = new DemoActor[prefabs.Length];
        for (int i = 0; i < prefabs.Length; i++)
        {
            factory[i] = stage.Add(prefabs[i], center + Factory[i] * size, size);
            if (isDrawing) BlueprintGhost.Tint(factory[i].Look, BlueprintGhost.FreeColor);
        }
        return factory;
    }

    private static void Put(DemoActor[] factory, Vector2 center, float size, float turn)
    {
        for (int i = 0; i < factory.Length; i++)
        {
            factory[i].Place = center + (Vector2)(Quaternion.Euler(0f, 0f, turn) * Factory[i] * size);
            factory[i].Size = size;
            factory[i].Turn = turn;
        }
    }

    /// <summary>
    /// A part of a factory is selected. The hand clicks the blueprint, and the drawing goes on its screen.
    /// </summary>
    private static void Scan(DemoStage stage, DemoProps props, ItemData item)
    {
        const float Click = 1.7f;
        stage.View = new Vector2(4.8f, 3.8f);
        Vector2 home = new Vector2(0f, 1.3f);
        Vector2 screen = new Vector2(0f, -1.6f);
        DemoActor[] factory = AddFactory(stage, props, home, 1f, false);
        DemoActor blueprint = stage.AddMachine(item.previewPrefab, screen);
        DemoActor[] drawing = AddFactory(stage, props, home, 0f, true);
        foreach (DemoActor thing in factory) stage.Shrink(Surround(stage, props, thing, 0.35f), Click + 0.1f, 0.2f);

        Vector2 aside = new Vector2(2.9f, -2f);
        Hand hand = new Hand(stage, aside);
        hand.Go(Click - 0.7f, 0.6f, screen + new Vector2(0.3f, -0.3f));
        hand.Click(Click);
        stage.Play(Click, 0.18f, progress => blueprint.Size = 1f - 0.06f * (1f - progress), Ease.OutQuad);
        float drawn = stage.Play(Click + 0.1f, 0.55f, progress => Put(drawing, Vector2.Lerp(home, screen, progress), Mathf.Lerp(1f, ScreenSize, progress), 0f), Ease.InOutCubic);
        hand.Go(drawn + 0.3f, 0.6f, aside);
        stage.Play(drawn + 1.9f, 0.25f, progress => Put(drawing, screen, ScreenSize * (1f - progress), 0f), Ease.InQuad);
        stage.EndAfter(drawn + 2.1f);
    }

    /// <summary>
    /// The hand takes the drawing out of the blueprint, turns it, and builds it.
    /// </summary>
    private static void Build(DemoStage stage, DemoProps props, ItemData item)
    {
        const float Click = 0.9f;
        const float BirthStep = 0.12f;
        stage.View = new Vector2(5f, 3.8f);
        Vector2 screen = new Vector2(-3.1f, -1f);
        Vector2 ground = new Vector2(1.6f, 0.2f);
        DemoActor blueprint = stage.AddMachine(item.previewPrefab, screen);
        DemoActor[] picture = AddFactory(stage, props, screen, ScreenSize, true);
        DemoActor[] drawing = AddFactory(stage, props, screen, 0f, true);
        DemoActor[] factory = AddFactory(stage, props, ground, 0f, false);

        Hand hand = new Hand(stage, new Vector2(-1.4f, -2.4f));
        hand.Go(Click - 0.6f, 0.5f, screen);
        hand.Click(Click);
        stage.Play(Click, 0.18f, progress => blueprint.Size = 1f - 0.06f * (1f - progress), Ease.OutQuad);
        float there = hand.Go(Click + 0.35f, 0.9f, ground);
        float turned = there + 0.8f;
        float built = turned + 0.45f;
        hand.Click(built);
        stage.Always(time =>
        {
            Put(picture, screen, ScreenSize, 0f);
            if (time < Click || time > built) return;

            // Three steps of the wheel
            float turn = 0f;
            for (int i = 0; i < 3; i++) turn += 30f * Mathf.SmoothStep(0f, 1f, GetPart(time - there - 0.1f - 0.22f * i, 0.16f));
            Put(drawing, hand.Place, Mathf.Lerp(ScreenSize, 1f, DOVirtual.EasedValue(0f, 1f, GetPart(time - Click, 0.3f), Ease.OutCubic)), turn);
        });

        float end = built;
        for (int i = 0; i < factory.Length; i++)
        {
            DemoActor thing = factory[i];
            Vector2 place = ground + (Vector2)(Quaternion.Euler(0f, 0f, 90f) * Factory[i]);
            end = stage.Play(built + BirthStep * i, 0.45f, progress =>
            {
                thing.Place = place;
                thing.Turn = 90f;
                thing.Size = 1f;
                thing.Look.ShowBirth(progress);
            });
            stage.Shrink(thing, built + 2.2f);
        }
        hand.Go(built + 0.4f, 0.7f, new Vector2(-1.4f, -2.4f));
        stage.EndAfter(built + 2.4f);
    }

    #endregion

    #region Bumper

    // Around the bumper, where it wears a ball
    private static readonly Vector2 BumperPoint = new Vector2(-1.05f, 0f);

    /// <summary>
    /// The first ball of the page is on the bumper, which only lights up on its beat. A ball that comes then is thrown, the next one goes through.
    /// </summary>
    private static void Gate(DemoStage stage, DemoProps props, DocPage page)
    {
        const int Measure = 4;
        const int Measures = 2;
        const float Lit = 2f; // The beat that it plays
        const float WornSize = 0.45f;
        Vector2 hold = new Vector2(0.4f, 0f);
        stage.View = new Vector2(4.6f, 3.6f);
        stage.Duration = Measures * Measure * Beat;
        DemoActor bumper = stage.AddMachine(props.bumper, Vector2.zero);
        bumper.Turn = 90f;
        DemoActor worn = stage.Add(page.enter[0], BumperPoint, WornSize);

        // From the edge to the bumper
        float way = (hold.y - stage.GetEdge(hold, Vector2.down).y) / DemoStage.Speed;
        List<float> pushes = new List<float>();
        for (int i = 0; i < Measures; i++)
        {
            float lit = (i * Measure + Lit) * Beat;
            DemoActor thrown = stage.Add(page.enter[1]);
            Rise(stage, thrown, lit - way, hold);
            pushes.Add(lit + 0.05f);
            Push(stage, thrown, lit + 0.05f, hold);
            stage.Play(lit, 0.4f, progress => worn.Size = WornSize * (1f + 0.35f * (1f - progress)), Ease.OutQuad);
            if (i < Measures - 1) Cross(stage, stage.Add(page.enter[1]), lit + 2f * Beat - way, hold);
        }
        BumpOn(stage, new DemoPart(bumper, "Visual"), pushes);

        bool wasDark = false;
        stage.Always(time =>
        {
            float beat = time / Beat % Measure;
            bool isDark = beat < Lit || beat >= Lit + 1f;
            if (isDark == wasDark) return;

            wasDark = isDark;
            bumper.Look.Paint(color => isDark ? new Color(color.r * BeatGauge.DarkLight, color.g * BeatGauge.DarkLight, color.b * BeatGauge.DarkLight, color.a) : color);
        });
    }

    /// <summary>
    /// A blue ball waits in the centrifuge. A bumper throws a yellow one in it, with its spark.
    /// </summary>
    private static void Deliver(DemoStage stage, DemoProps props, DocPage page)
    {
        Vector2 hold = new Vector2(-3.1f, 0f);
        stage.View = new Vector2(5f, 3.6f);
        DemoActor bumper = stage.AddMachine(props.bumper, hold + Vector2.left * 0.4f);
        bumper.Turn = 90f;
        Spin(stage, props.centrifuge, page, (ball, slot) =>
        {
            float caught = Rise(stage, ball, Lead + 0.5f, hold);
            BumpOn(stage, new DemoPart(bumper, "Visual"), new List<float> { caught + 0.08f });
            return stage.Play(caught + 0.08f, 0.35f, progress => ball.Place = Vector2.Lerp(hold, slot, progress), Ease.OutQuad);
        });
    }

    #endregion

    #region Trash

    /// <summary>
    /// The hand clicks on a machine: it shrinks, and its points go to the score.
    /// </summary>
    private static void Refund(DemoStage stage, DemoProps props)
    {
        const float Click = 1.4f;
        const int Coins = 9;
        stage.View = new Vector2(4.4f, 3.4f);
        Vector2 aside = new Vector2(2f, -2f);
        DemoActor machine = stage.AddMachine(props.redMaterialiser, Vector2.zero);
        Hand hand = new Hand(stage, aside);
        hand.Go(Click - 0.8f, 0.7f, new Vector2(0.15f, -0.15f));
        hand.Click(Click);
        stage.Play(Click, 0.16f, progress => machine.Size = 1f - progress, Ease.InBack);

        Vector2 score = stage.GetEdge(Vector2.zero, new Vector2(0.8f, 0.6f));
        float end = Click;
        for (int i = 0; i < Coins; i++)
        {
            DemoActor coin = stage.AddDisc(out Disc _, Color.white, 0.1f, 0f, HandOrder - 1);
            Vector2 from = Quaternion.Euler(0f, 0f, 137.5f * i) * Vector2.right * (0.5f * Mathf.Sqrt((i + 1f) / Coins));
            end = stage.Play(Click + 0.1f + 0.03f * i, 0.55f, progress =>
            {
                coin.Size = progress < 1f ? 1f : 0f;
                coin.Place = Vector2.Lerp(from, score, progress);
            }, Ease.InQuad);
        }
        hand.Go(end, 0.7f, aside);
        stage.EndAfter(stage.Play(end + 1f, 0.4f, progress =>
        {
            machine.Size = 1f;
            machine.Look.ShowBirth(progress);
        }));
    }

    #endregion
}
