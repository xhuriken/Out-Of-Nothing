using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// Builds the scenes of the pages. The machines at work are in DemoMachines, the energy and the light in DemoPower.
/// </summary>
internal static partial class DemoScenes
{
    private const int HandOrder = 100;
    private static readonly Color HandColor = new Color(1f, 0f, 0.063f);
    private static readonly Color HandDot = new Color(1f, 0.41f, 0f);
    private static readonly Color Yellow = new Color(1f, 0.92f, 0.016f);

    /// <summary>
    /// Fills an empty stage with the scene of a page.
    /// </summary>
    public static void Build(DemoStage stage, DemoProps props, ItemData item, DocPage page)
    {
        switch (page.demo)
        {
            case DemoKind.Machine: ShowMachine(stage, props, item, page); break;
            case DemoKind.Click: Click(stage, item, page); break;
            case DemoKind.Swing: Swing(stage, item); break;
            case DemoKind.Fall: Fall(stage, item); break;
            case DemoKind.Circle: Circle(stage, item); break;
            case DemoKind.Rocket: Rocket(stage, item); break;
            case DemoKind.Jump: Jump(stage, item, page); break;
            case DemoKind.Hunt: Hunt(stage, item, page); break;
            case DemoKind.Eat: Eat(stage, props, item, page); break;
            case DemoKind.Buy: Buy(stage, props, page); break;
            case DemoKind.Overload: Overload(stage, item, page); break;
            case DemoKind.Filter: Filter(stage, props, page); break;
            case DemoKind.Hit: Hit(stage, item, page); break;
            case DemoKind.Energy: Power(stage, props, item, false); break;
            case DemoKind.Switch: Power(stage, props, item, true); break;
            case DemoKind.Upgrade: Upgrade(stage, props, item, page); break;
            case DemoKind.Pinball: PlayPinball(stage, props, page); break;
            case DemoKind.Beacon: Call(stage, props, page); break;
            case DemoKind.Beam: Shoot(stage, props, page); break;
            case DemoKind.Mirror: Reflect(stage, props, item, page); break;
            case DemoKind.Ignite: Ignite(stage, props, page); break;
            case DemoKind.Cook: Cook(stage, props, page); break;
            case DemoKind.Select: Select(stage, page); break;
            case DemoKind.Carry: Carry(stage, page); break;
            case DemoKind.Pen: Guard(stage, item, page); break;
        }
    }

    #region Hand

    /// <summary>
    /// The cursor of the game: a ring with a dot.
    /// </summary>
    private class Hand
    {
        private readonly DemoStage _stage;
        private readonly DemoActor _ring;
        private readonly DemoActor _dot;
        private readonly Disc _circle;

        public Vector2 Place { get => _ring.Place; set => _ring.Place = value; }

        public Hand(DemoStage stage, Vector2 place)
        {
            _stage = stage;
            _ring = stage.AddDisc(out _circle, HandColor, 0.17f, 0.06f, HandOrder);
            _dot = stage.AddDisc(out Disc _, HandDot, 0.05f, 0f, HandOrder);
            _ring.Place = _ring.End = place;
            _ring.Size = _dot.Size = 1f;
            _ring.IsWhole = _dot.IsWhole = false;
            stage.Always(time => _dot.Place = _ring.Place);
        }

        /// <summary>
        /// The dot opens, and the ring gets a bit smaller.
        /// </summary>
        public void Click(float start)
        {
            _stage.Play(start, 0.25f, progress =>
            {
                _ring.Size = Mathf.LerpUnclamped(0.8f, 1f, progress);
                _dot.Size = Mathf.LerpUnclamped(2.6f, 1f, progress);
            }, Ease.OutBack);
        }

        public float Go(float start, float duration, Vector2 place)
        {
            Vector2 from = _ring.End;
            _ring.End = place;
            return _stage.Play(start, duration, progress => _ring.Place = Vector2.Lerp(from, place, progress), Ease.InOutSine);
        }

        /// <summary>
        /// Holds or releases something: the ring is smaller and thicker.
        /// </summary>
        public void Hold(float start, bool isHolding)
        {
            _stage.Play(start, 0.12f, progress =>
            {
                float held = isHolding ? progress : 1f - progress;
                _ring.Size = 1f - 0.2f * held;
                _circle.Thickness = 0.06f * (1f + 0.5f * held);
            });
        }
    }

    #endregion

    #region Balls

    /// <summary>
    /// The real number of clicks, then what comes of it.
    /// </summary>
    private static void Click(DemoStage stage, ItemData item, DocPage page)
    {
        const float Interval = 0.3f;
        const float First = 0.7f;
        stage.View = new Vector2(3.6f, 2.8f);
        DemoActor ball = stage.Add(item.previewPrefab, Vector2.zero, 1f);
        Hand hand = new Hand(stage, new Vector2(0.55f, -0.5f));
        BallDataSO data = item.previewPrefab.GetComponent<BallEntity>().Data;
        int clicks = data.clicksRequiredForDuplication;
        float last = First + Interval * (clicks - 1);
        hand.Go(First - 0.4f, 0.3f, new Vector2(0.12f, -0.12f));
        for (int i = 0; i < clicks; i++)
        {
            hand.Click(First + Interval * i);
            stage.Squeeze(ball, First + Interval * i);
        }
        hand.Go(last + 0.15f, 0.4f, new Vector2(0.55f, -0.5f));

        if (page.leave.Count == 0)
        {
            float gone = stage.Shrink(ball, last + 0.05f);
            stage.Wave(last, Vector2.zero, 1.2f, data.color);
            stage.EndAfter(stage.GiveBirth(ball, gone + 0.8f, Vector2.zero, 0.4f));
            return;
        }

        Vector2 way = new Vector2(1f, 0.25f).normalized;
        float turn = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
        float split = stage.Play(last, 0.35f, progress =>
        {
            ball.Turn = turn;
            ball.Shape = new Vector2(1f + 0.4f * progress, 1f - 0.4f * progress);
        }, Ease.InQuad);

        // Both fly away. The new one leaves, and the first one comes back to its place for the next loop
        DemoActor child = stage.Add(page.leave[0]);
        child.End = way * 0.2f;
        float end = stage.Leave(child, split, way);
        stage.Play(split, 0.45f, progress =>
        {
            child.Turn = turn;
            ball.Shape = child.Shape = Vector2.LerpUnclamped(new Vector2(1.4f, 0.6f), Vector2.one, progress);
        }, Ease.OutElastic);
        Vector2 recoil = way * -1.6f;
        stage.Play(split, 0.7f, progress => ball.Place = recoil * progress, Ease.OutCubic);
        stage.EndAfter(Mathf.Max(end, stage.Play(split + 0.9f, 0.9f, progress => ball.Place = recoil * (1f - progress), Ease.InOutSine)));
    }

    private static void Swing(DemoStage stage, ItemData item)
    {
        const float Height = 2.5f;
        const float Speed = 2f;
        stage.View = new Vector2(4.4f, 3.5f);
        stage.Duration = 4f * Mathf.PI / Speed;
        DemoActor ball = stage.Add(item.previewPrefab, Vector2.zero, 1f);
        ball.IsWhole = true;
        stage.Always(time => ball.Place = Vector2.up * (Height * Mathf.Sin(time * Speed)));
    }

    /// <summary>
    /// It falls to the nearest wall, which throws it back. The bottom of the window is the wall.
    /// </summary>
    private static void Fall(DemoStage stage, ItemData item)
    {
        // The wall throws it back at 25 units per second, and it falls at 42 more each second
        const float Bounce = 1.19f;
        const float Height = 7.4f;
        const float Radius = 0.36f;
        stage.View = new Vector2(5.1f, 4.2f);
        stage.Duration = 4f * Bounce;
        float ground = Radius - stage.View.y;
        DemoActor ball = stage.Add(item.previewPrefab, Vector2.up * ground, 1f);
        ball.IsWhole = true;
        stage.Always(time =>
        {
            float part = time % Bounce / Bounce;
            float touch = Mathf.Clamp01(1f - Mathf.Min(part, 1f - part) / 0.04f);
            ball.Shape = new Vector2(1f + 0.18f * touch, 1f - 0.18f * touch);
            ball.Place = Vector2.up * (ground - 0.18f * Radius * touch + 4f * Height * part * (1f - part));
        });
    }

    /// <summary>
    /// It turns around the place where the hand dropped it.
    /// </summary>
    private static void Circle(DemoStage stage, ItemData item)
    {
        const float Radius = 2.8f;
        const float Speed = 4f;
        stage.View = new Vector2(4.5f, 3.6f);
        stage.Duration = 2f * Mathf.PI * Radius / Speed;
        DemoActor center = stage.AddDisc(out Disc _, item.previewPrefab.GetComponent<BallEntity>().Data.color * 0.35f, 0.07f, 0f, -1);
        center.Size = 1f;
        DemoActor ball = stage.Add(item.previewPrefab, Vector2.right * Radius, 1f);
        ball.IsWhole = true;
        stage.Always(time =>
        {
            float angle = time * Speed / Radius;
            ball.Place = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Radius;
        });
    }

    /// <summary>
    /// A click, a short tremble, and it is gone. It comes back by the other side.
    /// </summary>
    private static void Rocket(DemoStage stage, ItemData item)
    {
        const float Start = 1.1f;
        const float Tremble = 0.15f;
        const float Flight = 0.09f;
        stage.View = new Vector2(5f, 4f);
        DemoActor ball = stage.Add(item.previewPrefab, Vector2.zero, 1f);
        Hand hand = new Hand(stage, new Vector2(0.55f, -0.5f));
        Vector2 way = new Vector2(1f, 0.35f).normalized;
        hand.Go(Start - 0.4f, 0.3f, new Vector2(0.12f, -0.12f));
        hand.Click(Start);
        stage.Squeeze(ball, Start);
        stage.Play(Start, Tremble, progress => ball.Place = progress < 1f ? new Vector2(Mathf.Sin(progress * 40f), Mathf.Cos(progress * 31f)) * 0.05f : Vector2.zero);
        Vector2 edge = stage.GetEdge(Vector2.zero, way);
        stage.Play(Start + Tremble, Flight, progress =>
        {
            ball.Place = edge * progress;
            ball.Turn = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            ball.Shape = progress < 1f ? new Vector2(1.5f, 0.7f) : Vector2.one;
        });
        hand.Go(Start + 0.4f, 0.4f, new Vector2(0.55f, -0.5f));
        stage.Play(Start + 1.1f, 0.01f, progress => ball.Turn = 0f);
        stage.EndAfter(stage.Come(ball, Start + 1.2f, way, Vector2.zero));
    }

    /// <summary>
    /// It gets thin, vanishes, and opens again somewhere else with the balls that were around. Then it goes back.
    /// </summary>
    private static void Jump(DemoStage stage, ItemData item, DocPage page)
    {
        stage.View = new Vector2(4.6f, 3.6f);
        Vector2 left = new Vector2(-2f, -0.9f);
        Vector2 right = new Vector2(2f, 0.9f);
        List<(DemoActor ball, Vector2 shift)> balls = new List<(DemoActor, Vector2)> { (stage.Add(item.previewPrefab, left, 1f), Vector2.zero) };
        for (int i = 0; i < page.enter.Count; i++)
        {
            Vector2 shift = Quaternion.Euler(0f, 0f, 50f + 130f * i) * Vector2.right;
            balls.Add((stage.Add(page.enter[i], left + shift, 1f), shift));
        }

        Vector2 aside = new Vector2(0.5f, -0.45f);
        Hand hand = new Hand(stage, left + aside);
        Leap(0.9f, right);
        hand.Go(2f, 0.5f, right + aside);
        Leap(3f, left);
        hand.Go(4.1f, 0.5f, left + aside);
        stage.EndAfter(4.6f);

        void Leap(float start, Vector2 to)
        {
            hand.Click(start);
            stage.Squeeze(balls[0].ball, start);
            foreach ((DemoActor ball, Vector2 shift) in balls)
            {
                stage.Play(start + 0.12f, 0.1f, progress => ball.Shape = Vector2.Lerp(Vector2.one, new Vector2(0.1f, 1.7f), progress), Ease.InQuad);
                stage.Play(start + 0.22f, 0.45f, progress =>
                {
                    ball.Size = progress < 1f ? 0f : 1f;
                    ball.Place = to + shift;
                });
                stage.Play(start + 0.67f, 0.3f, progress =>
                {
                    ball.Size = 1f;
                    ball.Shape = Vector2.LerpUnclamped(new Vector2(0.1f, 1.7f), Vector2.one, progress);
                }, Ease.OutBack);
            }
        }
    }

    private static readonly int BiteId = Shader.PropertyToID("_Bite");
    private static readonly int GazeId = Shader.PropertyToID("_Look");

    private static void Hunt(DemoStage stage, ItemData item, DocPage page)
    {
        stage.View = new Vector2(4.6f, 3.6f);
        stage.EndAfter(Chase(stage, stage.Add(item.previewPrefab, Vector2.zero, 1f), page.enter, Vector2.zero));
    }

    /// <summary>
    /// The balls come in one after the other. The black ball sees each one, jumps on it, then goes back.
    /// </summary>
    private static float Chase(DemoStage stage, DemoActor hunter, List<BallDataSO> preys, Vector2 home)
    {
        const float Interval = 2f;
        float[] bites = new float[preys.Count];
        for (int i = 0; i < preys.Count; i++)
        {
            Vector2 side = Quaternion.Euler(0f, 0f, 20f + 140f * i) * Vector2.right;
            Vector2 meal = home + side * 1.9f;
            DemoActor prey = stage.Add(preys[i]);
            float seen = stage.Come(prey, Lead + Interval * i, -side, meal);
            bites[i] = seen + 0.55f;
            Vector2 from = home;
            stage.Play(seen + 0.1f, 0.45f, progress => hunter.Place = Vector2.Lerp(from, meal, progress), Ease.InCubic);
            stage.Play(bites[i] - 0.08f, 0.1f, progress => prey.Size = 1f - progress);
            stage.Play(bites[i] + 0.2f, 0.7f, progress => hunter.Place = Vector2.Lerp(meal, from, progress), Ease.InOutSine);
        }

        stage.Always(time =>
        {
            float bite = 0f;
            foreach (float start in bites) bite = Mathf.Max(bite, Mathf.Clamp01(1f - Mathf.Abs(time - start) / 0.18f));
            int next = 0;
            while (next < bites.Length - 1 && time > bites[next] + 0.3f) next++;
            Vector2 gaze = Quaternion.Euler(0f, 0f, 20f + 140f * next) * Vector2.right;
            float interest = Mathf.Clamp01((bites[next] + 0.3f - time) / 0.3f) * Mathf.Clamp01((time - bites[next] + 1.4f) / 0.3f);
            hunter.Look.Draw(block =>
            {
                block.SetFloat(BiteId, bite);
                block.SetVector(GazeId, gaze * interest);
            });
        });
        return bites[bites.Length - 1] + 0.9f;
    }

    /// <summary>
    /// The data of the first ball holds the prefab of the red one: the item knows better.
    /// </summary>
    private static GameObject GetPrefab(BallDataSO ball, ItemData item)
    {
        return item.previewPrefab.TryGetComponent(out BallEntity model) && model.Data == ball ? item.previewPrefab : ball.prefab.gameObject;
    }

    /// <summary>
    /// The balls fall in the hole. The ones that also leave are thrown back.
    /// </summary>
    private static void Eat(DemoStage stage, DemoProps props, ItemData item, DocPage page)
    {
        const float Fall = 0.95f;
        stage.View = new Vector2(4.6f, 3.6f);
        DemoActor hole = stage.AddMachine(props.blackHole, Vector2.zero);
        float end = 0f;
        for (int i = 0; i < page.enter.Count; i++)
        {
            Vector2 side = Quaternion.Euler(0f, 0f, 165f + 130f * i) * Vector2.right;
            Vector2 from = stage.GetEdge(Vector2.zero, side);
            DemoActor ball = stage.Add(GetPrefab(page.enter[i], item), Vector2.zero);
            float start = Lead + 0.8f * i;

            // It comes slowly, then the pull takes it
            end = stage.Play(start, Fall, progress =>
            {
                ball.Place = from * (1f - 0.35f * progress - 0.65f * progress * progress * progress);
                ball.Size = Mathf.Clamp01((1f - progress) / 0.12f);
            });
            stage.Play(end - 0.04f, 0.3f, progress => hole.Size = 1f + 0.05f * (1f - progress), Ease.OutQuad);
            if (i >= page.leave.Count) continue;

            ball.End = Vector2.zero;
            DemoActor back = stage.Add(GetPrefab(page.leave[i], item), Vector2.zero);
            end = stage.Send(back, end + 0.25f, Vector2.zero, new Vector2(1f, 0.4f));
        }
        stage.EndAfter(end);
    }

    /// <summary>
    /// The balls of the shop are on a circle, from the top. The one that is bought opens in the center and leaves on its side.
    /// </summary>
    private static void Buy(DemoStage stage, DemoProps props, DocPage page)
    {
        const float Distance = 1.5f;
        const float SlotSize = 0.8f;
        const float Open = 0.75f;
        const float Pick = 2.2f;
        stage.View = new Vector2(4.6f, 3.6f);
        DemoActor shop = stage.AddMachine(props.shop, Vector2.zero);
        Vector2 aside = new Vector2(2.6f, -1.6f);
        Hand hand = new Hand(stage, aside);
        hand.Go(Open - 0.5f, 0.4f, new Vector2(0.1f, -0.1f));
        hand.Click(Open);
        stage.Play(Open, 0.18f, progress => shop.Size = 1f - 0.06f * (1f - progress), Ease.OutQuad);

        Vector2 way = Vector2.up;
        for (int i = 0; i < page.enter.Count; i++)
        {
            Vector2 side = Quaternion.Euler(0f, 0f, -360f * i / page.enter.Count) * Vector2.up;
            if (page.enter[i] == page.leave[0]) way = side;
            DemoActor slot = stage.Add(page.enter[i]);
            stage.Play(Open + 0.03f * i, 0.2f, progress =>
            {
                slot.Size = SlotSize * Mathf.Clamp01(progress);
                slot.Place = side * (Distance * progress);
            }, Ease.OutBack);
            stage.Play(Pick + 0.05f, 0.15f, progress =>
            {
                slot.Size = SlotSize * (1f - progress);
                slot.Place = side * (Distance * (1f - progress));
            }, Ease.InQuad);
        }

        hand.Go(Pick - 0.7f, 0.5f, way * Distance + new Vector2(0.1f, -0.1f));
        hand.Click(Pick);
        float end = stage.Send(stage.Add(page.leave[0]), Pick + 0.2f, Vector2.zero, way);
        hand.Go(Pick + 0.4f, 0.6f, aside);
        stage.EndAfter(Mathf.Max(end, Pick + 1f));
    }

    /// <summary>
    /// Each click throws the ball farther. The last one is too much: it explodes and pushes what is around.
    /// </summary>
    private static void Overload(DemoStage stage, ItemData item, DocPage page)
    {
        const float Interval = 0.55f;
        const float First = 0.7f;
        const float Reach = 3f;
        stage.View = new Vector2(4.8f, 3.8f);
        BallDataSO data = item.previewPrefab.GetComponent<BallEntity>().Data;
        DemoActor ball = stage.Add(item.previewPrefab, Vector2.zero, 1f);
        Hand hand = new Hand(stage, new Vector2(0.55f, -0.5f));
        int clicks = data.clicksRequiredForDuplication;
        Vector2 place = Vector2.zero;
        for (int i = 0; i < clicks; i++)
        {
            float start = First + Interval * i;
            hand.Go(start - 0.3f, 0.25f, place + new Vector2(0.12f, -0.12f));
            hand.Click(start);
            stage.Squeeze(ball, start);
            if (i == clicks - 1) break;

            Vector2 from = place;
            Vector2 to = i % 2 == 0 ? new Vector2(-0.35f - 0.2f * i, 0.2f * (i - 1)) : new Vector2(0.35f + 0.2f * i, 0.15f * i);
            if (i == clicks - 2) to = Vector2.zero;
            place = to;
            stage.Play(start, 0.4f, progress => ball.Place = Vector2.Lerp(from, to, progress), Ease.OutCubic);
        }

        float burst = First + Interval * (clicks - 1) + 0.12f;
        stage.Play(burst, 0.06f, progress => ball.Size = 1f - progress);
        stage.Wave(burst, Vector2.zero, Reach, data.color);
        float end = burst;
        for (int i = 0; i < page.enter.Count; i++)
        {
            Vector2 side = Quaternion.Euler(0f, 0f, 200f + 140f * i) * Vector2.right;
            DemoActor other = stage.Add(page.enter[i], side * 2f, 1f);
            end = stage.Leave(other, burst + 0.05f, side);

            // Others take their places
            stage.GiveBirth(other, burst + 1.2f, side * 2f, 0.4f);
        }
        hand.Go(burst + 0.3f, 0.5f, new Vector2(0.55f, -0.5f));
        stage.EndAfter(Mathf.Max(end, stage.GiveBirth(ball, burst + 1.2f, Vector2.zero, 0.4f)));
    }

    #endregion

    #region Tools

    /// <summary>
    /// The balls come from below and the bumper throws them on the side of its arrow. With a filter, the other ones go through.
    /// </summary>
    private static void Filter(DemoStage stage, DemoProps props, DocPage page)
    {
        const float PushSpeed = 22f;
        Vector2 hold = new Vector2(0.4f, 0f);
        stage.View = new Vector2(4.6f, 3.6f);
        DemoActor bumper = stage.AddMachine(props.bumper, Vector2.zero);
        bumper.Turn = 90f; // Its arrow goes down in the prefab
        DemoPart body = new DemoPart(bumper, "Visual");
        BallDataSO filter = page.leave.Count > 0 ? page.leave[0] : null;
        if (filter != null) SetFilter(bumper, filter.color, 1f);

        List<float> pushes = new List<float>();
        float end = 0f;
        for (int i = 0; i < page.enter.Count; i++)
        {
            DemoActor ball = stage.Add(page.enter[i]);
            float start = Lead + 1.3f * i;
            Vector2 from = stage.GetEdge(hold, Vector2.down);
            if (filter != null && page.enter[i] != filter)
            {
                ball.End = from;
                end = stage.Leave(ball, start, Vector2.up);
                continue;
            }

            float caught = stage.Play(start, stage.View.y / DemoStage.Speed, progress =>
            {
                ball.Size = 1f;
                ball.Place = Vector2.Lerp(from, hold, progress);
            });
            pushes.Add(caught + 0.08f);
            Vector2 to = stage.GetEdge(hold, Vector2.right);
            end = stage.Play(caught + 0.08f, (to.x - hold.x) / PushSpeed * 1.6f, progress => ball.Place = Vector2.Lerp(hold, to, progress), Ease.OutQuad);
        }

        stage.Always(time =>
        {
            float bump = 0f;
            foreach (float push in pushes) bump += time < push ? 0f : Mathf.Sin(Mathf.PI * Mathf.Clamp01((time - push) / 0.233f));
            body.Set(Vector2.zero, 1f + 0.15f * bump);
        });
        stage.EndAfter(end);
    }

    /// <summary>
    /// Gives the color of a ball to a bumper.
    /// </summary>
    private static void SetFilter(DemoActor bumper, Color color, float amount)
    {
        Triangle edge = bumper.Look.GetPart<Triangle>("Visual");
        Triangle heart = bumper.Look.GetPart<Triangle>("Visual/GameObject");
        bumper.Look.Paint(rest => rest);
        heart.Color = Color.Lerp(heart.Color, color, amount);
        Color dark = color * 0.65f;
        dark.a = 1f;
        edge.Color = Color.Lerp(edge.Color, dark, amount);
    }

    /// <summary>
    /// The red ball waits in the box. Something heavy falls on the plate, and on the next beat a new ball leaves.
    /// </summary>
    private static void Hit(DemoStage stage, ItemData item, DocPage page)
    {
        const float Stroke = 0.95f;
        stage.View = new Vector2(5f, 4.4f);
        Vector2 place = new Vector2(0f, -2.2f);
        float plate = place.y + 1.99f + 0.637f + 0.36f;
        DemoActor machine = stage.AddMachine(item.previewPrefab, place);
        DemoPart head = new DemoPart(machine, "Piston");
        DemoPart box = new DemoPart(machine, "Box");
        Disc core = machine.Look.GetPart<Disc>("Box/CENTER/Core");

        DemoActor inside = stage.Add(page.enter[0]);
        float ready = stage.Come(inside, Lead, Vector2.right, place);
        DemoActor heavy = stage.Add(page.enter[1]);
        float fall = ready + 0.1f;
        float hit = stage.Play(fall, 0.35f, progress =>
        {
            heavy.Size = 1f;
            heavy.Place = new Vector2(0f, Mathf.Lerp(stage.View.y, plate, progress));
        }, Ease.InQuad);
        stage.Play(hit, 0.06f, progress => heavy.Place = new Vector2(0f, plate - Stroke * progress), Ease.OutQuad);
        float end = stage.Play(hit + 0.06f, 0.4f, progress => heavy.Place = new Vector2(0f, Mathf.Lerp(plate - Stroke, stage.View.y, progress)), Ease.OutQuad);

        // It strikes on the beat that comes
        float strike = hit + Beat;
        stage.Play(strike, 0.05f, progress => inside.Size = 1f - progress);
        end = Mathf.Max(end, stage.Send(stage.Add(page.leave[0]), strike, place, Vector2.right));
        stage.Always(time =>
        {
            float down = time < hit ? 0f : time < hit + 0.06f ? (time - hit) / 0.06f : 1f - DOVirtual.EasedValue(0f, 1f, GetPart(time - hit - 0.06f, 0.45f), Ease.OutBack);
            head.Set(Vector2.down * (Stroke * down));
            box.Set(Vector2.down * (0.07f * DemoStrike.Fall(time - strike, 0.3f)));

            // The energy waits around the ball
            float charge = time < hit || time >= strike ? 0f : GetPart(time - hit, 0.15f);
            core.Radius = 0.24f * Mathf.Sqrt(charge);
        });
        stage.EndAfter(end);
    }

    /// <summary>
    /// The hand gives a ball to a machine. A bumper melts it and takes its color, the other ones wear it on their ring.
    /// </summary>
    private static void Upgrade(DemoStage stage, DemoProps props, ItemData item, DocPage page)
    {
        if (item.previewPrefab.TryGetComponent(out BumperMachine _)) Teach(stage, props, page);
        else Adorn(stage, props, page);
    }

    /// <summary>
    /// In the craft mode, the hand picks the ball, then the bumper, which shows its new color at once. At the end of the mode, the ball melts in it.
    /// </summary>
    private static void Teach(DemoStage stage, DemoProps props, DocPage page)
    {
        const float First = 0.8f;
        const float Second = 1.7f;
        const float End = 2.7f;
        stage.View = new Vector2(4f, 3.2f);
        Vector2 place = new Vector2(-1.9f, -1.1f);
        DemoActor bumper = stage.AddMachine(props.bumper, Vector2.zero);
        bumper.Turn = 90f;
        DemoActor ball = stage.Add(page.enter[0], place, 1f);
        Vector2 aside = new Vector2(1.6f, -2f);
        Hand hand = new Hand(stage, aside);
        hand.Go(First - 0.6f, 0.5f, place + new Vector2(0.12f, -0.12f));
        hand.Click(First);
        hand.Go(Second - 0.6f, 0.5f, new Vector2(0.12f, -0.12f));
        hand.Click(Second);
        hand.Go(Second + 0.4f, 0.6f, aside);
        foreach ((DemoActor picked, float start) in new[] { (ball, First), (bumper, Second) })
        {
            DemoActor ring = AddRing(stage, picked.Place, picked == ball ? 0.45f : 1.25f);
            stage.Play(start, 0.25f, progress => ring.Size = progress, Ease.OutBack);
            stage.Shrink(ring, End, 0.15f);
        }

        stage.Play(End, 0.25f, progress =>
        {
            ball.Place = Vector2.Lerp(place, Vector2.zero, progress);
            ball.Size = 1f - progress;
        }, Ease.InQuad);
        stage.EndAfter(stage.GiveBirth(ball, End + 2f, place, 0.4f));
        stage.Always(time => SetFilter(bumper, page.enter[0].color, GetPart(time - Second, 0.3f) * (1f - GetPart(time - End - 2f, 0.3f))));
    }

    /// <summary>
    /// The ring around what is selected.
    /// </summary>
    private static DemoActor AddRing(DemoStage stage, Vector2 place, float radius)
    {
        Color color = Yellow;
        color.a = 0.85f;
        DemoActor ring = stage.AddDisc(out Disc _, color, radius, 0.06f, HandOrder - 1);
        ring.Place = place;
        return ring;
    }

    /// <summary>
    /// The hand carries a ball from a corner to a place, lets it go and leaves.
    /// </summary>
    private static float Bring(DemoStage stage, DemoActor ball, float start, Vector2 place)
    {
        Vector2 corner = new Vector2(-stage.View.x, -stage.View.y);
        Hand hand = new Hand(stage, corner);
        hand.Hold(0f, true);
        float given = hand.Go(start, 1.1f, place);
        stage.Play(start, 1.1f, progress =>
        {
            ball.Size = 1f;
            ball.Place = hand.Place;
        });
        hand.Hold(given, false);
        hand.Go(given + 0.3f, 0.8f, corner);
        return given;
    }

    /// <summary>
    /// A red materialiser works before and after: a green or a blue ball changes its beat, the other ones add a strike.
    /// </summary>
    private static void Adorn(DemoStage stage, DemoProps props, DocPage page)
    {
        const float PearlSize = 0.45f;
        stage.View = new Vector2(5f, 4f);
        DemoActor machine = stage.AddMachine(props.redMaterialiser, Vector2.zero);
        DemoActor pearl = stage.Add(page.enter[0]);
        Vector2 ring = new Vector2(0f, -0.8f);
        float given = Bring(stage, pearl, 1.2f, ring);
        stage.Play(given, 0.35f, progress => pearl.Size = Mathf.Lerp(1f, PearlSize, progress), Ease.OutBack);

        BallBehavior behavior = page.enter[0].prefab.GetComponent<BallBehavior>();
        float[] strikes = behavior is FireBallBehavior ? new[] { 1.5f * Beat, 6f * Beat, 8f * Beat } : new[] { 1.5f * Beat, 7f * Beat };
        Work(stage, machine, props.redMaterialiser, strikes);
        float end = 0f;
        foreach (float strike in strikes)
        {
            end = stage.Send(stage.Add(props.red), strike, Vector2.zero, Vector2.right);
            if (strike > given) stage.Play(strike, 0.4f, progress => pearl.Size = PearlSize * (1f + 0.35f * (1f - progress)), Ease.OutQuad);
        }
        stage.Play(end + 0.1f, 0.25f, progress => pearl.Size = PearlSize * (1f - progress), Ease.InQuad);
        stage.EndAfter(end + 0.2f);
        stage.Drain(machine, strikes);
    }

    #endregion

    #region Selection

    private static readonly Vector2[] Group = { new Vector2(-0.8f, 0.7f), new Vector2(0.75f, 0.85f), new Vector2(0.1f, -0.65f) };

    /// <summary>
    /// The hand draws a box around the balls, and rings mark them.
    /// </summary>
    private static void Select(DemoStage stage, DocPage page)
    {
        stage.View = new Vector2(4.6f, 3.6f);
        Vector2 from = new Vector2(-1.8f, 1.8f);
        Vector2 to = new Vector2(1.8f, -1.7f);
        List<(DemoActor, DemoActor ring)> balls = AddGroup(stage, page, Vector2.zero, 0f);
        Hand hand = new Hand(stage, from);
        hand.Hold(0.5f, true);
        const float Start = 0.6f;
        float drawn = hand.Go(Start, 1.1f, to);

        DemoActor box = stage.AddShape(new GameObject("Box").AddComponent<Rectangle>(), Yellow, HandOrder - 2);
        Rectangle area = box.Body.GetComponent<Rectangle>();
        stage.Always(time =>
        {
            box.Size = time > Start && time < drawn + 0.25f ? 1f : 0f;
            Vector2 size = hand.Place - from;
            box.Place = from + size / 2f;
            area.Width = Mathf.Abs(size.x);
            area.Height = Mathf.Abs(size.y);
            Color color = Yellow;
            color.a = 0.12f * (1f - GetPart(time - drawn, 0.25f));
            area.Color = color;
        });

        hand.Hold(drawn, false);
        for (int i = 0; i < balls.Count; i++)
        {
            DemoActor ring = balls[i].ring;
            stage.Play(drawn + 0.05f * i, 0.25f, progress => ring.Size = progress, Ease.OutBack);
            stage.Shrink(ring, drawn + 1.6f, 0.2f);
        }
        hand.Go(drawn + 1.7f, 0.7f, from);
        stage.EndAfter(drawn + 2.4f);
    }

    /// <summary>
    /// The hand drags one ball and the others follow, there and back.
    /// </summary>
    private static void Carry(DemoStage stage, DocPage page)
    {
        stage.View = new Vector2(4.6f, 3.6f);
        Vector2 left = new Vector2(-2f, -0.4f);
        Vector2 way = new Vector2(3.8f, 0.7f);
        List<(DemoActor ball, DemoActor ring)> balls = AddGroup(stage, page, left, 1f);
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
                if (i > 0) balls[i].ball.Place = left + Group[i] + way * go;
                else balls[i].ball.Place = hand.Place;
                balls[i].ring.Place = balls[i].ball.Place;
            }
        });
        stage.EndAfter(back + 0.3f);
    }

    private static List<(DemoActor ball, DemoActor ring)> AddGroup(DemoStage stage, DocPage page, Vector2 center, float ringSize)
    {
        List<(DemoActor, DemoActor)> group = new List<(DemoActor, DemoActor)>();
        for (int i = 0; i < page.enter.Count && i < Group.Length; i++)
        {
            DemoActor ball = stage.Add(page.enter[i], center + Group[i], 1f);
            DemoActor ring = AddRing(stage, center + Group[i], 0.45f);
            ring.Size = ringSize;
            group.Add((ball, ring));
        }
        return group;
    }

    #endregion
}
