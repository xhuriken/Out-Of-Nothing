using System;
using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// The machines at work: what comes in, what the machine does, what leaves. The sides, the rhythm and the motions are the ones of their classes.
/// </summary>
internal static partial class DemoScenes
{
    private const float Beat = DemoStage.Beat;

    // Time before the first ball comes
    private const float Lead = 0.15f;

    // A caught ball waits a bit for the machine to get ready
    private const float Wait = 0.1f;

    private static readonly int EnergyId = Shader.PropertyToID("_Energy");
    private static readonly int IsFedId = Shader.PropertyToID("_IsFed");

    private static void ShowMachine(DemoStage stage, DemoProps props, ItemData item, DocPage page)
    {
        stage.View = new Vector2(5f, 4f);
        switch (item.previewPrefab.GetComponent<MachineEntity>())
        {
            case BlueOscillator _: Oscillate(stage, item, page); break;
            case ClickerMachine _: ClickInside(stage, item, page); break;
            case RedMaterialisatorMachine _: Materialise(stage, item, page); break;
            case PressMachine _: Press(stage, props, item, page); break;
            case CentrifugeMachine _: Spin(stage, item.previewPrefab, page); break;
            case AcceleratorMachine _: Accelerate(stage, props, item, page); break;
            case DefibrillatorMachine _: Revive(stage, item, page); break;
            case FusionMachine _: Fuse(stage, props, item, page); break;
            default: stage.AddMachine(item.previewPrefab, Vector2.zero); break;
        }
    }

    /// <summary>
    /// Moves the parts of a machine around its strikes.
    /// </summary>
    private static void Work(DemoStage stage, DemoActor machine, GameObject prefab, params float[] strikes)
    {
        switch (prefab.GetComponent<MachineEntity>())
        {
            case BlueOscillator _:
            {
                DemoPart points = new DemoPart(machine, "EP");
                DemoPart border = new DemoPart(machine, "bordure");
                DemoPart core = new DemoPart(machine, "Core");
                stage.Strike(strike =>
                {
                    float closed = strike.WindUp + strike.Hit;
                    points.Set(Vector2.zero, BlueOscillator.GetPointsSize(closed), 180f * closed);
                    border.Set(Vector2.zero, 1f, 180f * closed);
                    core.Set(Vector2.zero, strike.Pop);
                }, Beat, strikes);
                break;
            }

            case ClickerMachine _:
            {
                DemoPart hand = new DemoPart(machine, "Clicker");
                DemoPart target = new DemoPart(machine, "Target");
                stage.Strike(strike =>
                {
                    hand.Set(Vector2.up * (0.18f * strike.WindUp - 0.42f * strike.Hit));
                    target.Set(Vector2.zero, 1f - 0.1f * strike.Hit);
                }, Beat, strikes);
                break;
            }

            case RedMaterialisatorMachine _:
            {
                DemoPart first = new DemoPart(machine, "Pistons/Piston");
                DemoPart second = new DemoPart(machine, "Pistons/Piston 2");
                DemoPart ball = new DemoPart(machine, "ball");
                stage.Strike(strike =>
                {
                    first.Set(Vector2.up * (0.24f * strike.WindUp - 0.3f * strike.Hit));
                    second.Set(Vector2.up * (0.16f * strike.WindUp - 0.3f * strike.Hit));
                    ball.Set(Vector2.zero, strike.Pop);
                }, Beat, strikes);
                PushArrow(stage, machine, "Exit Arrow", Vector2.right, strikes);
                break;
            }

            case CentrifugeMachine _:
            {
                DemoPart hub = new DemoPart(machine, "Rotor");
                stage.Strike(strike => hub.Set(Vector2.zero, strike.Pop), 2f * Beat, strikes);
                break;
            }
        }
    }

    /// <summary>
    /// The arrow of the exit follows a ball that leaves, then comes back.
    /// </summary>
    private static void PushArrow(DemoStage stage, DemoActor machine, string path, Vector2 direction, params float[] times)
    {
        DemoPart arrow = new DemoPart(machine, path);
        stage.Always(time =>
        {
            float push = 0f;
            foreach (float start in times) push += DemoStrike.Fall(time - start, 0.35f);
            arrow.Set(direction * (0.1f * push));
        });
    }

    /// <summary>
    /// The ball gets smaller until the strike, where another one takes its place.
    /// </summary>
    private static void Consume(DemoStage stage, DemoActor ball, float strike, float windUp)
    {
        stage.Play(strike - windUp, windUp, progress => ball.Size = 1f - progress * progress);
    }

    private static void Oscillate(DemoStage stage, ItemData item, DocPage page)
    {
        DemoActor machine = stage.AddMachine(item.previewPrefab, Vector2.zero);
        DemoActor ball = stage.Add(page.enter[0]);
        float strike = stage.Come(ball, Lead, Vector2.right, Vector2.zero) + Wait + Beat;
        Work(stage, machine, item.previewPrefab, strike);
        Consume(stage, ball, strike, Beat);
        stage.EndAfter(stage.Send(stage.Add(page.leave[0]), strike, Vector2.zero, Vector2.right));
        stage.Drain(machine, strike);
    }

    /// <summary>
    /// One click for each strike. The last one of a ball splits it and cuts its two halves, the other ones only let it go. A cut ball gets no click.
    /// </summary>
    private static void ClickInside(DemoStage stage, ItemData item, DocPage page)
    {
        Vector2 hold = new Vector2(0f, -0.2f);
        DemoActor machine = stage.AddMachine(item.previewPrefab, Vector2.zero);
        DemoActor ball = stage.Add(page.enter[0]);
        float held = stage.Come(ball, Lead, Vector2.right, hold);
        if (page.isCut)
        {
            DemoStage.Cut(ball, -90f);
            DemoPart hand = new DemoPart(machine, "Clicker");
            stage.Always(time =>
            {
                hand.Set(ClickerMachine.GetRefusal(time - held));
                float glow = ClickerMachine.GetRefusalGlow(time - held);
                machine.Look.Paint(color => color.maxColorComponent < 0.05f ? color : ClickerMachine.GetRefusedColor(color, glow));
            });
            stage.EndAfter(stage.Leave(ball, held + ClickerMachine.RefuseDuration, Vector2.right));
            return;
        }

        float strike = held + Wait + Beat;
        Work(stage, machine, item.previewPrefab, strike);
        stage.Squeeze(ball, strike);

        if (page.leave.Count > 1)
        {
            // The split takes one beat
            float split = stage.Split(ball, strike, Vector2.up, Beat);
            DemoActor parent = stage.Add(page.leave[0]);
            DemoActor child = stage.Add(page.leave[1]);
            DemoStage.Cut(parent, -90f);
            DemoStage.Cut(child, 90f);
            stage.Send(parent, split, hold, Vector2.right);
            stage.EndAfter(stage.Send(child, split, hold, Vector2.down));
            PushArrow(stage, machine, "Exit Arrow", Vector2.down, split);
        }
        else stage.EndAfter(stage.Leave(ball, strike + 0.05f, Vector2.right));
        stage.Drain(machine, strike);
    }

    private static void Materialise(DemoStage stage, ItemData item, DocPage page)
    {
        DemoActor machine = stage.AddMachine(item.previewPrefab, Vector2.zero);

        // Once per measure
        float[] strikes = { 2f * Beat, 6f * Beat };
        Work(stage, machine, item.previewPrefab, strikes);
        foreach (float strike in strikes) stage.Send(stage.Add(page.leave[0]), strike, Vector2.zero, Vector2.right);
        stage.Duration = 8f * Beat;
        stage.Drain(machine, strikes);
    }

    /// <summary>
    /// Each ball is crushed by a bite. With three of them, the jaws open wide, then slam.
    /// </summary>
    private static void Press(DemoStage stage, DemoProps props, ItemData item, DocPage page)
    {
        DemoActor machine = stage.AddMachine(item.previewPrefab, Vector2.zero);
        Vector2[] ways = { Vector2.right, Vector2.down, Vector2.up };
        float[] bites = new float[page.enter.Count];
        for (int i = 0; i < bites.Length; i++)
        {
            DemoActor ball = stage.Add(page.enter[i]);
            bites[i] = (2f + 2f * i) * Beat;
            float way = stage.View.x;
            if (i > 0) way = stage.View.y;
            stage.Come(ball, bites[i] - Wait - 0.4f - (way - 1.2f) / DemoStage.Speed, ways[i % ways.Length], Vector2.zero);
            stage.Play(bites[i], 0.05f, progress => ball.Size = 0f);
            stage.Wave(bites[i], Vector2.zero, 1.4f, page.enter[i].color);
        }

        float slam = bites[bites.Length - 1] + 2f * Beat;
        BallDataSO result = page.leave[0];
        DemoActor crushed = stage.AddDisc(out Disc core, page.enter[0].color, 0.3f, 0f, 0);
        DemoPart[] jaws = System.Array.ConvertAll(new[] { "Jaw Top Right", "Jaw Top Left", "Jaw Bottom Left", "Jaw Bottom Right" }, path => new DemoPart(machine, path));
        stage.Always(time =>
        {
            int count = 0;
            foreach (float bite in bites) count += time >= bite ? 1 : 0;
            crushed.Size = count > 0 && time < slam ? 1f : 0f;
            float fill = (float)count / bites.Length;
            core.Radius = result.radius * Mathf.Lerp(0.5f, 1f, fill);
            core.Color = Color.Lerp(page.enter[0].color, result.color, fill);

            float close = GetJaws(time, bites, slam);
            for (int i = 0; i < jaws.Length; i++)
            {
                Vector2 corner = new Vector2(i is 0 or 3 ? 1f : -1f, i < 2 ? 1f : -1f);
                jaws[i].Set(corner * (-close / Mathf.Sqrt(2f)));
            }
            machine.Look.ShowCharge(stage.GetCharge(time, slam), close / Mathf.Sqrt(2f));
        });

        // It comes out flat, then takes its shape back
        DemoActor born = stage.Add(result);
        stage.Wave(slam, Vector2.zero, 2.5f, result.color);
        stage.Play(slam, 0.45f, progress =>
        {
            born.Size = 1f;
            born.Shape = Vector2.LerpUnclamped(new Vector2(1.5f, 0.5f), Vector2.one, progress);
        }, Ease.OutElastic);
        stage.EndAfter(stage.Leave(born, slam + 0.08f, Vector2.right));
    }

    /// <summary>
    /// How far the jaws are from their place. Each ball leaves them a bit more closed.
    /// </summary>
    private static float GetJaws(float time, float[] bites, float slam)
    {
        const float Notch = 0.085f;
        float rest = 0f;
        for (int i = 0; i <= bites.Length; i++)
        {
            bool isSlam = i == bites.Length;
            float since = time - (isSlam ? slam : bites[i]);
            float ready = isSlam ? Beat : 0.25f;
            float open = isSlam ? -0.12f : rest - 0.08f;
            float shut = isSlam ? 0.47f : 0.4f;
            if (since < -ready) return rest;
            if (since < -0.06f) return Mathf.SmoothStep(rest, open, (since + ready) / (ready - 0.06f));
            if (since < 0f) return Mathf.Lerp(open, shut, Mathf.Pow(1f + since / 0.06f, 2f));

            float next = isSlam ? 0f : rest + Notch;
            if (since < 0.08f) return shut;
            if (since < 0.36f) return DOVirtual.EasedValue(shut, next, (since - 0.08f) / 0.28f, Ease.OutQuad);
            rest = next;
        }
        return rest;
    }

    /// <summary>
    /// The two balls turn faster and faster while they fall to the center, and their colors mix.
    /// </summary>
    /// <param name="push">Brings the second ball to a place, when a bumper does it. It returns the moment it arrives.</param>
    private static void Spin(DemoStage stage, GameObject prefab, DocPage page, Func<DemoActor, Vector2, float> push = null)
    {
        const float Slot = 0.8f;
        const float WaitingSpin = 70f;
        const float FusionSpin = 900f;
        const float Braking = 700f;
        float windUp = 2f * Beat;

        DemoActor machine = stage.AddMachine(prefab, Vector2.zero);
        DemoActor first = stage.Add(page.enter[0]);
        DemoActor second = stage.Add(page.enter[1]);
        BallDataSO result = page.leave[0];
        stage.Come(first, Lead, Vector2.down, Vector2.right * Slot);
        Vector2 slot = Vector2.left * Slot;
        float full = push != null ? push(second, slot) : stage.Come(second, Lead + 0.5f, Vector2.right, slot);
        float strike = full + Wait + windUp;

        // The rotor has three blades: it stops where another blade was, so nobody sees the loop
        float total = GetTurn(float.PositiveInfinity);
        float exact = Mathf.Max(1f, Mathf.Round(total / 120f)) * 120f / total;
        Transform rotor = machine.Look.GetPart<Transform>("Rotor");
        stage.Always(time =>
        {
            float turn = GetTurn(time) * exact;
            rotor.localRotation = Quaternion.Euler(0f, 0f, turn);
            rotor.localScale = Vector3.one * new DemoStrike(time - strike < -windUp ? 10f : time - strike, windUp).Pop;

            float progress = Mathf.Clamp01(1f + (time - strike) / windUp);
            Mix(first, turn, progress, time >= full);
            Mix(second, turn + 180f, progress, time >= full);
        });

        PushArrow(stage, machine, "Output/Arrow Up", Vector2.right, strike);
        PushArrow(stage, machine, "Output/Arrow Down", Vector2.right, strike);
        stage.EndAfter(Mathf.Max(stage.Send(stage.Add(result), strike, Vector2.zero, Vector2.right), strike + FusionSpin / Braking));
        stage.Drain(machine, strike);

        void Mix(DemoActor ball, float angle, float progress, bool isTurning)
        {
            float amount = progress * progress;
            ball.Look.Paint(color => Color.Lerp(color, result.color * color.maxColorComponent, amount));
            if (!isTurning) return;

            float radians = angle * Mathf.Deg2Rad;
            ball.Place = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * (Slot * (1f - amount));
            ball.Size = progress < 1f ? 1f : 0f;
        }

        float GetTurn(float time)
        {
            float waiting = Mathf.Clamp(time - full, 0f, Wait);
            float fusing = Mathf.Clamp(time - full - Wait, 0f, windUp);
            float braking = Mathf.Clamp(time - strike, 0f, FusionSpin / Braking);
            return WaitingSpin * (waiting + fusing) + (FusionSpin - WaitingSpin) * fusing * fusing / (2f * windUp) + FusionSpin * braking - 0.5f * Braking * braking * braking;
        }
    }

    /// <summary>
    /// The two balls run on the ring, each one its own way, until they crash in the detector. A green ball in the center is the motor.
    /// </summary>
    private static void Accelerate(DemoStage stage, DemoProps props, ItemData item, DocPage page)
    {
        float windUp = 2f * Beat;
        bool isMotorNew = page.enter.Count > 2;
        DemoActor machine = stage.AddMachine(item.previewPrefab, Vector2.zero);
        DemoActor motor = stage.Add(props.green, Vector2.zero, isMotorNew ? 0f : 1f);
        float ready = isMotorNew ? stage.Come(motor, Lead, Vector2.right, Vector2.zero) : 0f;
        int offset = isMotorNew ? 1 : 0;
        DemoActor first = stage.Add(page.enter[offset]);
        DemoActor second = stage.Add(page.enter[offset + 1]);
        stage.Come(first, Mathf.Max(Lead, ready - 0.3f), Vector2.down, Vector2.up);
        float strike = stage.Come(second, Mathf.Max(Lead, ready - 0.3f) + 0.35f, Vector2.up, Vector2.down) + Wait + windUp;

        stage.Play(strike - windUp, windUp, progress =>
        {
            float angle = (90f - 1170f * progress * progress * progress) * Mathf.Deg2Rad;
            first.Place = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            second.Place = new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle));
            first.Size = second.Size = progress < 1f ? 1f - 0.5f * progress : 0f;
        });

        Disc hub = machine.Look.GetPart<Disc>("Rotor/Hub");
        Disc rail = machine.Look.GetPart<Disc>("Rail");
        Color hubColor = hub.Color;
        Color railColor = rail.Color;
        DemoPart detector = new DemoPart(machine, "Detector");
        stage.Always(time =>
        {
            float heat = time < strike ? Mathf.Clamp01(1f + (time - strike) / windUp) : DemoStrike.Fall(time - strike, 0.4f);
            rail.Color = Color.Lerp(railColor, Color.white, heat * heat);
            hub.Color = time >= ready && motor.Size > 0f ? props.green.color : hubColor;
            detector.Set(Vector2.zero, 1f + 0.5f * DemoStrike.Fall(time - strike, 0.4f));
            if (time < ready) return;

            // The motor turns around the center. At the end of the loop it is back to its first angle
            float angle = 2f * Mathf.PI * Mathf.Round(stage.Duration * 240f / 360f) * time / stage.Duration;
            motor.Place += new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.05f;
        });

        PushArrow(stage, machine, "Output/Arrow Up", Vector2.right, strike);
        PushArrow(stage, machine, "Output/Arrow Down", Vector2.right, strike);
        float end = stage.Send(stage.Add(page.leave[0]), strike, Vector2.right, Vector2.right);
        if (isMotorNew) stage.Shrink(motor, end + 0.2f);
        stage.EndAfter(end + 0.3f);
        stage.Drain(machine, strike);
    }

    private static readonly int BallsId = Shader.PropertyToID("_Balls");
    private static readonly int LinesId = Shader.PropertyToID("_Lines");
    private static readonly int SinceId = Shader.PropertyToID("_Since");
    private static readonly int LifeId = Shader.PropertyToID("_Life");
    private static readonly int ShockId = Shader.PropertyToID("_Shock");
    private static readonly int MergeId = Shader.PropertyToID("_Merge");

    /// <summary>
    /// A dead ball in the center, a ball on each side. Each shock melts one, then the heart beats and another ball takes the body.
    /// </summary>
    private static void Revive(DemoStage stage, ItemData item, DocPage page)
    {
        const float Distance = 2f;
        const float ShockInterval = 1f; // Faster than the real one, to stay short
        const float FusionDuration = 1.4f;
        stage.View = new Vector2(6f, 4.8f);
        DemoActor machine = stage.AddMachine(item.previewPrefab, Vector2.zero);

        // The body, then red, blue and green
        DemoActor body = stage.Add(page.enter[0]);
        stage.Come(body, Lead, Vector2.down, Vector2.zero);
        DemoActor[] souls = new DemoActor[3];
        float full = 0f;
        for (int i = 0; i < souls.Length; i++)
        {
            float angle = (90f + 120f * i) * Mathf.Deg2Rad;
            Vector2 side = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            souls[i] = stage.Add(page.enter[i + 1]);
            full = stage.Come(souls[i], Lead + 0.25f * (i + 1), -side, side * Distance);
        }

        float[] shocks = { full + 0.15f, full + 0.15f + ShockInterval, full + 0.15f + 2f * ShockInterval };
        float heart = shocks[2] + 0.65f;
        float birth = heart + FusionDuration;
        for (int i = 0; i < souls.Length; i++)
        {
            DemoActor soul = souls[i];
            stage.Play(shocks[i], 0.4f, progress => soul.Size = 1f - progress);
            stage.Wave(shocks[i], Vector2.zero, 1.4f, new Color(0.7f, 0.85f, 1f));
            stage.Play(shocks[i], 0.4f, progress => body.Size = 1f + 0.3f * (1f - progress), Ease.OutElastic);
        }
        stage.Play(birth, 0.01f, progress => body.Size = 0f);
        stage.Wave(birth, Vector2.zero, 2.2f, new Color(0.86f, 0.86f, 0.92f));

        stage.Always(time =>
        {
            Vector3 melted = new Vector3(GetPart(time - shocks[0], 0.4f), GetPart(time - shocks[1], 0.4f), GetPart(time - shocks[2], 0.4f));
            float fusion = GetPart(time - heart, FusionDuration);
            float fade = 1f - GetPart(time - birth, 0.3f);
            float shock = 0f;
            foreach (float start in shocks) shock += DemoStrike.Fall(time - start, 0.5f);
            Color living = new Color(0.08f, 0.04f, 0.08f);
            float life = Mathf.Max((melted.x + melted.y + melted.z) / 6f, fusion);
            body.Look.Paint(color => Color.Lerp(color, living, life));

            machine.Look.Draw(block =>
            {
                block.SetVector(BallsId, new Vector4(IsHeld(0), IsHeld(1), IsHeld(2)));
                block.SetVector(LinesId, melted * fade);
                block.SetVector(SinceId, new Vector4(GetSince(shocks[0]), GetSince(shocks[1]), GetSince(shocks[2]), GetSince(heart)));
                block.SetFloat(EnergyId, time < birth ? 1f - (melted.x + melted.y + melted.z) / 3f : GetPart(time - birth - 0.3f, stage.Duration - birth - 0.5f));
                block.SetFloat(IsFedId, 1f);
                block.SetFloat(LifeId, GetPart(time - heart, 0.3f) * fade);
                block.SetFloat(ShockId, shock);
                block.SetFloat(MergeId, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.76f, 1f, fusion)) * fade);
            });

            float GetSince(float start) => time < start || time > birth + 0.3f ? -1f : time - start;
            float IsHeld(int i) => time < full ? 0f : 1f - melted[i];
        });

        DemoActor born = stage.Add(page.leave[0]);
        stage.Play(birth, 0.6f, progress =>
        {
            born.Size = Mathf.Max(0.01f, progress);
            born.Place = Vector2.zero;
        }, Ease.OutElastic);
        born.End = Vector2.zero;

        // Between the blue and the green side
        stage.EndAfter(stage.Leave(born, birth + 0.6f, Vector2.down));
    }

    private static float GetPart(float since, float duration) => Mathf.Clamp01(since / duration);

    private static readonly int GaugesAId = Shader.PropertyToID("_GaugesA");
    private static readonly int GaugesBId = Shader.PropertyToID("_GaugesB");
    private static readonly int FusionId = Shader.PropertyToID("_Fusion");
    private static readonly int PetalsAId = Shader.PropertyToID("_PetalsA");
    private static readonly int PetalsBId = Shader.PropertyToID("_PetalsB");
    private static readonly int DrainId = Shader.PropertyToID("_Drain");
    private static readonly int GlowId = Shader.PropertyToID("_Glow");
    private static readonly int PressId = Shader.PropertyToID("_Press");
    private static readonly int DockId = Shader.PropertyToID("_Dock");

    // The dock is on the right of the machine, which makes room for it
    private static readonly Vector2 FusionPlace = new Vector2(-2.2f, 0f);

    private static void Fuse(DemoStage stage, DemoProps props, ItemData item, DocPage page)
    {
        stage.View = new Vector2(6.8f, 5.4f);
        DemoActor machine = stage.AddMachine(item.previewPrefab, FusionPlace);
        if (page.enter.Count == 0) Bloom(stage, props, machine);
        else Feed(stage, machine, page);
    }

    /// <summary>
    /// The heart first, then each color by its own entry.
    /// </summary>
    private static void Feed(DemoStage stage, DemoActor machine, DocPage page)
    {
        const float Swallow = 0.35f;
        DemoActor heart = stage.Add(page.enter[0]);
        float start = stage.Come(heart, Lead, Vector2.right, FusionPlace) - 0.2f;
        float[] times = new float[6];
        for (int i = 0; i < times.Length; i++)
        {
            times[i] = float.PositiveInfinity;
            if (i + 1 >= page.enter.Count) continue;

            float angle = (i + 0.5f) * 60f * Mathf.Deg2Rad;
            Vector2 side = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            DemoActor ball = stage.Add(page.enter[i + 1]);
            times[i] = stage.Come(ball, start + 0.35f * i, -side, FusionPlace + side * 2.02f);
            stage.Play(times[i], Swallow, progress => ball.Size = progress < 1f ? Mathf.Lerp(1f, 0.3f, progress) : 0f, Ease.InQuad);
        }

        float full = times[page.enter.Count - 2] + Swallow;
        stage.EndAfter(full + 1.8f);
        float end = stage.Duration - 0.9f;
        stage.Shrink(heart, end, 0.4f);
        stage.Always(time =>
        {
            float left = 1f - GetPart(time - end, 0.6f);
            machine.Look.Draw(block =>
            {
                block.SetVector(GaugesAId, new Vector4(GetGauge(0), GetGauge(1), GetGauge(2), GetGauge(3)));
                block.SetVector(GaugesBId, new Vector4(GetGauge(4), GetGauge(5)));
                block.SetFloat(FusionId, 0.3f * GetPart(time - full, end - full) * left);
            });

            float GetGauge(int i) => 0.5f * GetPart(time - times[i], Swallow) * left;
        });
    }

    /// <summary>
    /// The end of the fusion, with the numbers of the machine: the colors fall in the heart, the shell cracks and blooms, and a Sun jumps to the dock.
    /// </summary>
    private static void Bloom(DemoStage stage, DemoProps props, DemoActor machine)
    {
        const float DockDistance = 5f;
        const float Open = 1.12f;
        float crack = 0.6f + 1.1f;
        float bloom = crack + 0.4f;
        float press = bloom + 0.4f;
        float jump = press + 0.55f;
        float land = jump + 0.36f;
        float leave = land + 1.3f;
        DemoActor heart = stage.Add(props.yellow, FusionPlace, 1f);
        DemoActor sun = stage.Add(props.sun, FusionPlace);
        sun.IsWhole = true;
        SunMachine model = props.sun.GetComponent<SunMachine>();
        stage.Shrink(heart, 0.6f, 0.4f);
        stage.Play(crack, 0.4f, progress => sun.Size = 0.8f);
        stage.Play(bloom, 0.4f, progress => sun.Size = Mathf.LerpUnclamped(0.8f, 0.95f, progress), Ease.OutBack);
        stage.Play(press, 0.44f, progress => sun.Size = Mathf.Lerp(0.95f, 0.68f, progress), Ease.InOutSine);
        stage.Play(jump, 0.36f, progress =>
        {
            sun.Place = FusionPlace + Vector2.right * (DockDistance * Mathf.Pow(progress, 1f / 0.7f));
            sun.Size = Mathf.Lerp(0.68f, 1f, progress) + 0.42f * Mathf.Sin(Mathf.PI * progress);
        });
        stage.Wave(bloom, FusionPlace, 2.2f, new Color(1f, 0.8f, 0.3f));
        stage.Shrink(sun, leave, 0.35f);
        stage.GiveBirth(heart, leave + 0.3f, FusionPlace, 0.4f);
        stage.EndAfter(leave + 0.5f);

        stage.Always(time =>
        {
            float drain = Mathf.SmoothStep(0f, 1f, (time - 0.6f) / 1.1f) * (1f - Mathf.SmoothStep(0f, 1f, (time - land - 0.35f) / 0.5f));
            float petals = 0.1f * GetPart(time - crack, 0.06f);
            if (time >= bloom) petals = DOVirtual.EasedValue(0.1f, 1f, GetPart(time - bloom, 0.4f), Ease.OutBack);
            float held = Mathf.SmoothStep(0f, 1f, (time - press) / 0.44f);
            if (time >= press) petals = Mathf.Lerp(1f, Open, held);
            float glow = time < crack ? 0.5f * drain : Mathf.Max(0f, 1f - 0.3f * held - 0.7f * GetPart(time - jump, 0.36f) - 0.3f * GetPart(time - land, 0.5f));
            float grip = time < land ? 0f : (1f - Mathf.Exp(-(time - land) * 26f)) * (1f - GetPart(time - leave, 0.3f));

            machine.Look.Draw(block =>
            {
                float fusion = time < crack ? 1f : 0f;
                float gauge = time < crack ? 0.5f : 0.5f * GetPart(time - leave, 0.6f);
                block.SetVector(GaugesAId, Vector4.one * gauge);
                block.SetVector(GaugesBId, new Vector4(gauge, gauge));
                block.SetFloat(FusionId, Mathf.Max(fusion, GetPart(time - leave, 0.6f)));
                block.SetVector(PetalsAId, new Vector4(GetPetal(0), GetPetal(1), GetPetal(2), GetPetal(3)));
                block.SetVector(PetalsBId, new Vector4(GetPetal(4), GetPetal(5)));
                block.SetFloat(DrainId, drain);
                block.SetFloat(GlowId, glow);
                block.SetFloat(PressId, time < jump ? held : 0f);
                block.SetVector(DockId, new Vector4(grip, 0f, time < jump || time > jump + 2f ? -1f : time - jump));
            });

            // It is still warm from the machine, then it gets cold
            float heat = Mathf.Lerp(0.64f, 0.12f, GetPart(time - land, leave - land));
            float radius = model.GetRadius(heat);
            sun.Look.Draw(block =>
            {
                block.SetFloat(HeatId, heat);
                block.SetFloat(RadiusId, radius);
            });

            float GetPetal(int i)
            {
                float close = GetPart(time - jump - 0.12f - 0.045f * i, 0.13f);
                return petals * (1f - close * close);
            }
        });
    }
}
