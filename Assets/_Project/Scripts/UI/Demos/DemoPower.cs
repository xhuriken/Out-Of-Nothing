using System.Collections.Generic;
using DG.Tweening;
using Shapes;
using UnityEngine;

/// <summary>
/// The scenes of the energy, of the light and of the large machines.
/// </summary>
internal static partial class DemoScenes
{
    #region Energy

    // A spark takes two ticks to go from a node to the next one, in beats
    private const float SparkFlight = 0.5f;

    // Space between two machines that a link crosses
    private const float LinkGap = 0.9f;

    /// <summary>
    /// A link and the moments when a spark leaves its first node.
    /// </summary>
    private struct Link
    {
        public DemoActor From;
        public DemoActor To;
        public float[] Leaves;
        public float Delay; // The same sparks, but later
    }

    /// <summary>
    /// A generator feeds a machine through a yellow ball. A battery stands between the two, and gives its sparks back when the generator is off.
    /// </summary>
    private static void Power(DemoStage stage, DemoProps props, ItemData item, bool isSwitched)
    {
        MachineEntity model = item.previewPrefab.GetComponent<MachineEntity>();
        if (model is BatteryMachine) Store(stage, props, item);
        else if (model == null) Connect(stage, props, props.generator, props.redMaterialiser, isSwitched); // The page of the yellow ball
        else if (model is GeneratorMachine) Connect(stage, props, item.previewPrefab, props.redMaterialiser, isSwitched);
        else Connect(stage, props, props.generator, item.previewPrefab, isSwitched);
    }

    private static void Connect(DemoStage stage, DemoProps props, GameObject source, GameObject target, bool isSwitched)
    {
        const float Off = 3.6f; // In beats
        const float On = 9.4f;
        stage.View = new Vector2(5.6f, 4.5f);
        float beats = isSwitched ? 12f : 8f;
        stage.Duration = beats * Beat;
        DemoActor generator = stage.AddMachine(source, new Vector2(-3.2f, 0f));
        DemoActor cable = stage.Add(props.yellow, new Vector2(-0.25f, 0.3f), 1f);
        DemoActor machine = stage.AddMachine(target, new Vector2(2.6f, 0f));

        List<float> sparks = new List<float>();
        int rate = source.GetComponent<GeneratorMachine>().SparksPerBeat;
        for (int i = 0; i < beats * rate; i++)
        {
            float beat = (float)i / rate;
            if (!isSwitched || beat < Off || beat > On) sparks.Add(beat * Beat);
        }
        float[] leaves = sparks.ToArray();
        ShowSource(stage, generator, rate, leaves, isSwitched ? Off * Beat : float.PositiveInfinity, On * Beat);
        ShowLinks(stage, props, new Link { From = generator, To = cable, Leaves = leaves }, new Link { From = cable, To = machine, Leaves = leaves, Delay = SparkFlight * Beat });

        // It strikes on the first beat of a measure, if its gauge is full
        float[] strikes = isSwitched ? new[] { 1f * Beat, 5f * Beat } : new[] { 2f * Beat, 6f * Beat };
        Work(stage, machine, target, strikes);
        bool isRed = target == props.redMaterialiser;
        float need = isRed ? 1f : 3f;
        stage.Always(time => machine.Look.ShowCharge(GetFill(stage, time, leaves, 2f * SparkFlight * Beat, strikes, need)));
        if (isRed)
        {
            foreach (float strike in strikes) stage.Send(stage.Add(props.red), strike, machine.Place, Vector2.right);
        }
        if (!isSwitched) return;

        Vector2 aside = new Vector2(-1.6f, -2.6f);
        Hand hand = new Hand(stage, aside);
        hand.Go((Off - 1f) * Beat, 0.5f, generator.Place + new Vector2(0.4f, -0.3f));
        hand.Click(Off * Beat);
        hand.Go((Off + 0.8f) * Beat, 0.6f, aside);
        hand.Go((On - 1f) * Beat, 0.5f, generator.Place + new Vector2(0.4f, -0.3f));
        hand.Click(On * Beat);
        hand.Go((On + 0.8f) * Beat, 0.6f, aside);
    }

    private static void Store(DemoStage stage, DemoProps props, ItemData item)
    {
        const float Off = 4.5f; // In beats
        const float On = 10.5f;
        stage.Duration = 12f * Beat;
        DemoActor battery = stage.AddMachine(item.previewPrefab, Vector2.zero);
        DemoActor generator = stage.AddMachine(props.generator, Vector2.zero);
        DemoActor machine = stage.AddMachine(props.redMaterialiser, Vector2.zero);
        float left = -(battery.Look.Size.x + generator.Look.Size.x) / 2f - LinkGap;
        float right = (battery.Look.Size.x + machine.Look.Size.x) / 2f + LinkGap;

        // The whole line is in the middle, with some room for the balls that leave
        float start = left - generator.Look.Size.x / 2f - 0.3f;
        float end = right + machine.Look.Size.x / 2f + 1.2f;
        float half = (end - start) / 2f;
        stage.View = new Vector2(half, half / 1.25f);
        Vector2 shift = Vector2.left * ((start + end) / 2f);
        battery.Place = shift;
        generator.Place = shift + Vector2.right * left;
        machine.Place = shift + Vector2.right * right;

        float[] inside = { 11f * Beat, 0f, 1f * Beat, 2f * Beat, 3f * Beat, 4f * Beat };
        float[] outside = { 5f * Beat, 6f * Beat, 7f * Beat, 8f * Beat, 9f * Beat, 10f * Beat };
        ShowSource(stage, generator, 1, inside, Off * Beat, On * Beat);
        ShowLinks(stage, props, new Link { From = generator, To = battery, Leaves = inside }, new Link { From = battery, To = machine, Leaves = outside });
        float[] strikes = { 6f * Beat, 10f * Beat };
        Work(stage, machine, props.redMaterialiser, strikes);
        Vector2 exit = machine.Place;
        foreach (float strike in strikes) stage.Send(stage.Add(props.red), strike, exit, Vector2.right);
        stage.Always(time =>
        {
            // The spark that arrives at the end of a loop is there when the next one starts
            float charge = 1f;
            foreach (float spark in inside) charge += GetPart(time - spark - SparkFlight * Beat, 0.15f);
            foreach (float spark in outside) charge -= GetPart(time - spark, 0.15f);
            battery.Look.ShowCharge(charge / inside.Length);
            machine.Look.ShowCharge(GetFill(stage, time, outside, SparkFlight * Beat, strikes, 1f));
        });

        Vector2 aside = generator.Place + new Vector2(1.7f, -2.6f);
        Hand hand = new Hand(stage, aside);
        hand.Go((Off - 1f) * Beat, 0.5f, generator.Place + new Vector2(0.4f, -0.3f));
        hand.Click(Off * Beat);
        hand.Go((Off + 0.8f) * Beat, 0.6f, aside);
        hand.Go((On - 1f) * Beat, 0.5f, generator.Place + new Vector2(0.4f, -0.3f));
        hand.Click(On * Beat);
        hand.Go((On + 0.6f) * Beat, 0.5f, aside);
    }

    /// <summary>
    /// Each spark that leaves turns off a bar of the generator. They all come back just before the next measure. Without current, it is dark and empty.
    /// </summary>
    /// <param name="off">When the hand turns it off.</param>
    /// <param name="on">When the hand turns it on again.</param>
    private static void ShowSource(DemoStage stage, DemoActor generator, int rate, float[] leaves, float off, float on)
    {
        const float Measure = 4f * Beat;
        const float Refill = 3.5f * Beat;
        const float DarkLight = 0.45f; // The same as in BeatGauge
        bool wasDark = false;
        stage.Always(time =>
        {
            bool isDark = time >= off && time < on;
            if (isDark != wasDark)
            {
                generator.Look.Paint(color => isDark ? new Color(color.r * DarkLight, color.g * DarkLight, color.b * DarkLight, color.a) : color);
                wasDark = isDark;
            }

            float first = Mathf.Floor(time / Measure) * Measure;
            float sent = 0f;
            foreach (float leave in leaves) sent += leave >= first && leave <= time && time - first < Refill ? 1f : 0f;
            generator.Look.ShowCharge(isDark ? 0f : 1f - sent / (4f * rate));
        });
    }

    /// <summary>
    /// Counts the sparks that a machine got since its last strike.
    /// </summary>
    /// <param name="need">Sparks that fill its gauge.</param>
    private static float GetFill(DemoStage stage, float time, float[] leaves, float flight, float[] strikes, float need)
    {
        const float Step = 0.15f;
        float since = stage.Duration;
        foreach (float strike in strikes) since = Mathf.Min(since, Mathf.Repeat(time - strike, stage.Duration));
        float charge = 0f;
        foreach (float leave in leaves)
        {
            float age = Mathf.Repeat(time - leave - flight, stage.Duration);
            if (age < since - 0.01f) charge += Mathf.Clamp01(age / Step) / need;
        }
        return Mathf.Max(1f - Mathf.Clamp01(since / Step), Mathf.Min(1f, charge));
    }

    /// <summary>
    /// Draws the links with the arcs of the game. Their shader works in the world, so the ends go through the size of the window.
    /// </summary>
    private static void ShowLinks(DemoStage stage, DemoProps props, params Link[] links)
    {
        const float Strength = 0.9f;
        ElectricArcs arcs = Object.Instantiate(props.arcs, stage.Root);
        arcs.transform.localPosition = Vector3.zero;
        stage.Always(time =>
        {
            arcs.Clear();
            for (int i = 0; i < links.Length; i++)
            {
                Link link = links[i];
                Vector2 start = stage.Root.TransformPoint(GetSide(link.From, link.To.Place));
                Vector2 end = stage.Root.TransformPoint(GetSide(link.To, link.From.Place));

                // The last two sparks
                float last = stage.Duration;
                float before = stage.Duration;
                foreach (float leave in link.Leaves)
                {
                    float age = Mathf.Repeat(time - leave - link.Delay, stage.Duration);
                    if (age < last) (last, before) = (age, last);
                    else before = Mathf.Min(before, age);
                }
                Vector4 sparks = new Vector4(-last / Beat, SparkFlight, -before / Beat, SparkFlight);
                float growth = Mathf.Clamp01((stage.Age - 0.2f) / arcs.StrikeDuration);
                if (growth > 0f) arcs.Add(start, end, Strength, sparks, new Vector2(-before / Beat, 0f), 7 + i * 31, growth, false);
            }
            arcs.Show(0d);
            arcs.enabled = false; // The clock of the game is not the one of the scene
        });
        stage.Left += () =>
        {
            arcs.Clear();
            arcs.Show();
        };
    }

    /// <summary>
    /// Finds the side of a body that looks at a place.
    /// </summary>
    private static Vector2 GetSide(DemoActor body, Vector2 target)
    {
        Vector2 half = body.Look.Size / 2f;
        Vector2 way = target - body.Place;
        float part = Mathf.Min(half.x / Mathf.Max(0.001f, Mathf.Abs(way.x)), half.y / Mathf.Max(0.001f, Mathf.Abs(way.y)));
        return body.Place + way * Mathf.Min(1f, part);
    }

    #endregion

    #region Light

    /// <summary>
    /// One straight part of the beam of a laser. It is one of the squares of its prefab.
    /// </summary>
    private class LightRay
    {
        private const float HalfWidth = 2f;
        private static readonly int ColorId = Shader.PropertyToID("_BallColor");
        private static readonly int ShapeId = Shader.PropertyToID("_Shape");
        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private readonly MeshRenderer _renderer;
        private readonly DemoActor _laser;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        public LightRay(DemoActor laser, int number)
        {
            _laser = laser;
            _renderer = laser.Look.GetPart<MeshRenderer>($"Beam {number}");
        }

        /// <param name="before">Length of the beam before this part.</param>
        /// <param name="brightness">0 when the laser is off.</param>
        /// <param name="fade">Length on which it vanishes at its end.</param>
        public void Show(Vector2 from, Vector2 to, Color color, float before, float brightness, float fade)
        {
            Vector2 way = to - from;
            _renderer.enabled = brightness > 0f && way.sqrMagnitude > 0.01f;
            if (!_renderer.enabled) return;

            Transform body = _renderer.transform;
            body.localPosition = (from + to) / 2f - _laser.Place;
            body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            body.localScale = new Vector3(way.magnitude, 2f * HalfWidth, 1f);
            _block.SetColor(ColorId, color);
            _block.SetVector(ShapeId, new Vector4(way.magnitude, HalfWidth, 1.2f, before));
            _block.SetVector(FadeId, new Vector4(brightness, fade));
            _renderer.SetPropertyBlock(_block);
        }
    }

    private static readonly int BallColorId = Shader.PropertyToID("_BallColor");
    private static readonly int CountId = Shader.PropertyToID("_Count");
    private static readonly int FireId = Shader.PropertyToID("_Fire");
    private static readonly int HeatId = Shader.PropertyToID("_Heat");
    private static readonly int RadiusId = Shader.PropertyToID("_Radius");

    // Places in the laser: its tank and the tip of its barrel
    private const float TankPlace = -1.705f;
    private const float BeamStart = 4.3f;

    private static void ShowLaser(DemoActor laser, Color color, float count, float fire)
    {
        laser.Look.Draw(block =>
        {
            block.SetColor(BallColorId, color);
            block.SetFloat(CountId, count);
            block.SetFloat(FireId, fire);
        });
    }

    /// <summary>
    /// The balls fill the tank, the beam comes, then the tank burns them one after the other.
    /// </summary>
    private static void Shoot(DemoStage stage, DemoProps props, DocPage page)
    {
        stage.View = new Vector2(7f, 5.6f);
        stage.Duration = 12f * Beat;
        Vector2 place = new Vector2(-2.6f, 0f);
        DemoActor laser = stage.AddMachine(props.laser, place);
        LightRay ray = new LightRay(laser, 1);
        Vector2 tank = place + Vector2.right * TankPlace;
        Vector2[] ways = { Vector2.right, Vector2.down, Vector2.up };
        float[] arrivals = new float[page.enter.Count];
        for (int i = 0; i < arrivals.Length; i++)
        {
            DemoActor ball = stage.Add(page.enter[i]);
            arrivals[i] = stage.Come(ball, Lead + 0.5f * i, ways[i % ways.Length], tank);
            stage.Play(arrivals[i] - 0.1f, 0.1f, progress => ball.Size = 1f - progress);
        }

        const float Burnt = 4.6f;
        const float BurnTime = 0.8f;
        float off = Burnt + BurnTime * (arrivals.Length - 1);
        Color color = page.enter[0].color;
        Vector2 tip = place + Vector2.right * BeamStart;
        Vector2 end = new Vector2(stage.View.x, 0f);
        stage.Always(time =>
        {
            int count = 0;
            for (int i = 0; i < arrivals.Length; i++) count += time >= arrivals[i] && time < Burnt + BurnTime * i ? 1 : 0;
            float fire = GetPart(time - arrivals[0], 0.3f) * (1f - GetPart(time - off, 0.5f));
            ShowLaser(laser, color, count, fire);
            ray.Show(tip, end, color, 0f, fire, 2f);
        });
    }

    /// <summary>
    /// A mirror turns slowly in the beam, and sends it away.
    /// </summary>
    private static void Reflect(DemoStage stage, DemoProps props, ItemData item, DocPage page)
    {
        stage.View = new Vector2(7.4f, 5.9f);
        stage.Duration = 10f * Beat;
        Vector2 place = new Vector2(-3.6f, -2.4f);
        DemoActor laser = stage.AddMachine(props.laser, place);
        DemoActor mirror = stage.AddMachine(item.previewPrefab, new Vector2(3.8f, place.y));
        LightRay first = new LightRay(laser, 1);
        LightRay second = new LightRay(laser, 2);
        Color color = page.enter[0].color;
        Vector2 tip = place + Vector2.right * BeamStart;
        stage.Always(time =>
        {
            mirror.Turn = 50f + 9f * Mathf.Cos(2f * Mathf.PI * time / stage.Duration);
            float angle = 2f * mirror.Turn * Mathf.Deg2Rad;
            Vector2 way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float length = mirror.Place.x - tip.x;
            ShowLaser(laser, color, 6f, 1f);
            first.Show(tip, mirror.Place, color, 0f, 1f, 0f);
            second.Show(mirror.Place, stage.GetEdge(mirror.Place, way), color, length, 1f, 2.5f);
        });
    }

    /// <summary>
    /// The beam heats a cold body until it lights. Without it, the body gets cold again.
    /// </summary>
    private static void Ignite(DemoStage stage, DemoProps props, DocPage page)
    {
        const float On = 0.5f;
        const float Lit = 3.4f;
        const float Off = 5.4f;
        const float Cold = 0.12f;
        const float Hot = 0.54f;
        stage.View = new Vector2(7.4f, 5.9f);
        stage.Duration = 12f * Beat;
        Vector2 place = new Vector2(-3.6f, 0f);
        DemoActor laser = stage.AddMachine(props.laser, place);
        DemoActor sun = stage.AddMachine(props.sun, new Vector2(4.4f, 0f));
        SunMachine model = props.sun.GetComponent<SunMachine>();
        LightRay ray = new LightRay(laser, 1);
        Color color = page.enter[0].color;
        Vector2 tip = place + Vector2.right * BeamStart;
        stage.Wave(Lit, sun.Place, 2.9f, new Color(1f, 0.7f, 0.2f));
        stage.Always(time =>
        {
            float fire = GetPart(time - On, 0.3f) * (1f - GetPart(time - Off, 0.4f));
            float heat = Mathf.Lerp(Cold, 0.34f, GetPart(time - On, Lit - On));
            if (time > Lit) heat = Mathf.Lerp(0.34f, Hot, DOVirtual.EasedValue(0f, 1f, GetPart(time - Lit, 0.6f), Ease.OutCubic));
            heat = Mathf.Lerp(heat, Cold, Mathf.SmoothStep(0f, 1f, (time - Off - 0.4f) / 1.6f));
            float radius = model.GetRadius(heat);
            sun.Look.Draw(block =>
            {
                block.SetFloat(HeatId, heat);
                block.SetFloat(RadiusId, radius);
            });
            ShowLaser(laser, color, 6f, fire);
            ray.Show(tip, sun.Place + Vector2.left * (radius * 0.9f), color, 0f, fire, 0f);
        });
    }

    /// <summary>
    /// A ball stays near the edge of the Sun until it burns, which takes much longer in the game. If nothing leaves, the ball touches the Sun and is gone.
    /// </summary>
    private static void Cook(DemoStage stage, DemoProps props, DocPage page)
    {
        const float CookDuration = 2.6f;
        stage.View = new Vector2(5.6f, 4.5f);
        stage.AddMachine(props.sun, new Vector2(-1.9f, 0f));
        DemoActor ball = stage.Add(page.enter[0]);
        if (page.leave.Count == 0)
        {
            Vector2 edge = new Vector2(0.4f, 0.2f);
            float touch = stage.Come(ball, Lead + 0.4f, new Vector2(-1f, -0.3f), edge);
            stage.Shrink(ball, touch - 0.1f, 0.2f);
            stage.Wave(touch, edge, 0.9f, page.enter[0].color);
            stage.EndAfter(touch + 1f);
            return;
        }

        BallDataSO result = page.leave[0];
        Vector2 place = new Vector2(1.2f, 0.4f);
        float start = stage.Come(ball, Lead, new Vector2(-1f, -0.3f), place);
        float done = start + CookDuration;
        stage.Always(time =>
        {
            float heat = GetPart(time - start, CookDuration);
            ball.Look.Paint(color => Color.Lerp(color, result.color * color.maxColorComponent, heat));
            if (heat > 0f && heat < 1f) ball.Place += new Vector2(Mathf.Sin(time * 47f), Mathf.Cos(time * 39f)) * (0.03f * heat);
        });
        stage.Play(done, 0.01f, progress => ball.Size = 0f);
        DemoActor fire = stage.Add(result);
        stage.GiveBirth(fire, done, place, 0.35f);
        stage.EndAfter(stage.Leave(fire, done + 0.6f, new Vector2(1f, 0.3f)));
    }

    #endregion

    #region Large machines

    /// <summary>
    /// A purple ball vanishes in the beam of a beacon and opens again in its core, with the balls that were around. They leave on the other side.
    /// </summary>
    private static void Call(DemoStage stage, DemoProps props, DocPage page)
    {
        const float Start = 1f;
        const float Gone = Start + 0.22f;
        const float Back = Gone + 0.45f;
        stage.View = new Vector2(7.4f, 5.9f);
        Vector2 place = new Vector2(3f, 0f);
        Vector2 far = new Vector2(-4.8f, 0f);
        DemoActor beacon = stage.AddMachine(props.beacon, place);
        for (int side = -1; side <= 1; side += 2)
        {
            Line line = new GameObject("Side").AddComponent<Line>();
            stage.AddShape(line, Color.white, -6).Size = 1f;
            line.Start = new Vector2(place.x - 4.3f, 1.5f * side);
            line.End = new Vector2(-stage.View.x, 1.5f * side);
            line.Thickness = 0.06f;
            line.ColorMode = Line.LineColorMode.Double;
            Color color = page.enter[0].color;
            color.a = 0.5f;
            line.ColorStart = color;
            color.a = 0f;
            line.ColorEnd = color;
        }

        Vector2 aside = far + new Vector2(0.5f, -0.45f);
        Hand hand = new Hand(stage, aside);
        hand.Go(Start - 0.45f, 0.35f, far + new Vector2(0.12f, -0.12f));
        hand.Click(Start);
        hand.Go(Start + 0.4f, 0.4f, aside);
        float end = 0f;
        for (int i = 0; i < page.enter.Count; i++)
        {
            Vector2 from = i == 0 ? far : far + (Vector2)(Quaternion.Euler(0f, 0f, 60f + 130f * i) * Vector2.right);
            DemoActor ball = stage.Add(page.enter[i], from, 1f);
            if (i == 0) stage.Squeeze(ball, Start);
            stage.Play(Start + 0.12f, 0.1f, progress => ball.Shape = Vector2.Lerp(Vector2.one, new Vector2(0.1f, 1.7f), progress), Ease.InQuad);
            stage.Play(Gone, 0.01f, progress => ball.Size = 0f);
            float exit = Back + 0.08f * i;
            stage.Play(exit, 0.3f, progress => ball.Shape = Vector2.LerpUnclamped(new Vector2(0.1f, 1.7f), Vector2.one, progress), Ease.OutBack);
            ball.End = place;
            end = stage.Leave(ball, exit, Vector2.right);
            stage.GiveBirth(ball, Back + 1.6f, from, 0.4f);
        }
        stage.EndAfter(Mathf.Max(end, Back + 2f));
        stage.Drain(beacon, Back);
    }

    /// <summary>
    /// A hit on a target, or on the core of the pinball.
    /// </summary>
    private struct PinballHit
    {
        public float Time;
        public int Target; // -1 for the core
        public bool IsYellow;
    }

    /// <summary>
    /// The balls bounce between the circle and the core. The targets are where the first ball hits the circle.
    /// </summary>
    private static void PlayPinball(DemoStage stage, DemoProps props, DocPage page)
    {
        const float Relight = 3f;
        const float GameDuration = 5f;
        stage.View = new Vector2(7.2f, 5.8f);
        DemoActor core = stage.AddMachine(props.pinballCore, Vector2.zero);
        DemoPart heart = new DemoPart(core, "Border");
        Color lit = core.Look.GetPart<Disc>("Border").Color;

        List<Vector2> places = new List<Vector2>();
        List<PinballHit> hits = new List<PinballHit>();
        bool isDark = page.enter[0] == props.yellow;
        for (int i = 0; i < page.enter.Count; i++)
        {
            DemoActor ball = stage.Add(page.enter[i]);
            float start = Lead + 0.4f * i;
            Vector2[] path = Bounce(stage, start, i, places, hits, page.enter[i] == props.yellow);
            stage.Play(start, GameDuration, progress =>
            {
                float step = progress * (path.Length - 1);
                int before = Mathf.Min((int)step, path.Length - 2);
                ball.Size = 1f;
                ball.Place = Vector2.Lerp(path[before], path[before + 1], step - before);
            });
            stage.Shrink(ball, start + GameDuration, 0.2f);
        }

        for (int i = 0; i < places.Count; i++)
        {
            int number = i;
            DemoActor target = stage.AddMachine(props.pinballTarget, places[i]);
            Disc border = target.Look.GetPart<Disc>("Visual/Border");
            DemoPart body = new DemoPart(target, "Visual");
            DemoActor light = stage.AddDisc(out Disc disc, lit, 0.36f, 0f, -2);
            light.Place = places[i];
            light.Size = 1f;
            stage.Always(time =>
            {
                float since = float.PositiveInfinity;
                bool isYellow = isDark;
                foreach (PinballHit hit in hits)
                {
                    if (hit.Target != number || hit.Time > time) continue;
                    since = Mathf.Min(since, time - hit.Time);
                    isYellow = hit.IsYellow;
                }

                // A yellow ball lights it up, another one turns it off for a while
                bool isUntouched = float.IsPositiveInfinity(since);
                bool isOn = isUntouched ? !isDark : isYellow || since > Relight;
                border.Color = lit;
                disc.Radius = isOn ? 0.36f : 0.36f * (isUntouched ? 0.5f : Mathf.Clamp01(since / Relight));
                disc.Color = isOn ? lit : new Color(lit.r * 0.3f, lit.g * 0.3f, lit.b * 0.3f);
                body.Set(Vector2.zero, 1f + 0.3f * DemoStrike.Fall(since, 0.25f));
            });
        }

        stage.Always(time =>
        {
            float pop = 0f;
            foreach (PinballHit hit in hits) pop = Mathf.Max(pop, hit.Target < 0 ? DemoStrike.Fall(time - hit.Time, 0.25f) : 0f);
            heart.Set(Vector2.zero, 1f + 0.12f * pop);
        });

        float end = Lead + GameDuration + 0.4f * (page.enter.Count - 1) + 0.2f;
        if (page.leave.Count > 0) end = stage.Send(stage.Add(page.leave[0]), end, Vector2.zero, Vector2.right);
        stage.EndAfter(end);
    }

    /// <summary>
    /// Computes the way of a ball in the circle, once for all.
    /// </summary>
    private static Vector2[] Bounce(DemoStage stage, float start, int number, List<Vector2> targets, List<PinballHit> hits, bool isYellow)
    {
        const float Step = 1f / 60f;
        const float Speed = 7f;
        const float Circle = 5f - 0.36f - 0.4f;
        const float Core = 1f + 0.36f;
        const int MaxTargets = 3;
        Vector2[] path = new Vector2[301];
        Vector2 way = Quaternion.Euler(0f, 0f, 90f * number) * new Vector2(1f, -0.12f).normalized;
        Vector2 place = stage.GetEdge(Quaternion.Euler(0f, 0f, 90f * number) * new Vector2(0f, 1.5f), -way);
        bool isInside = false;
        for (int i = 0; i < path.Length; i++)
        {
            path[i] = place;
            place += way * (Speed * Step);
            Vector2 side = place.normalized;
            float distance = place.magnitude;
            isInside |= distance < Circle - 0.2f;
            if (!isInside) continue;

            if (distance > Circle && Vector2.Dot(way, side) > 0f)
            {
                way = Vector2.Reflect(way, side);
                int hit = targets.FindIndex(target => Vector2.Angle(target, side) < 14f);
                if (hit < 0 && targets.Count < MaxTargets && targets.TrueForAll(target => Vector2.Angle(target, side) > 30f))
                {
                    hit = targets.Count;
                    targets.Add(side * 5f);
                }
                if (hit >= 0) hits.Add(new PinballHit { Time = start + i * Step, Target = hit, IsYellow = isYellow });
            }
            else if (distance < Core && Vector2.Dot(way, side) < 0f)
            {
                way = Vector2.Reflect(way, side);
                hits.Add(new PinballHit { Time = start + i * Step, Target = -1 });
            }
        }
        return path;
    }

    /// <summary>
    /// The black ball lives in the fence, and the balls come in by themselves.
    /// </summary>
    private static void Guard(DemoStage stage, ItemData item, DocPage page)
    {
        stage.View = new Vector2(6.8f, 5.4f);
        Vector2 center = new Vector2(0f, 0.6f);
        stage.AddMachine(item.previewPrefab, new Vector2(0f, -4.56f));
        DemoActor hunter = stage.Add(page.enter[0], center, 1f);
        stage.EndAfter(Chase(stage, hunter, page.enter.GetRange(1, page.enter.Count - 1), center));
    }

    #endregion
}
