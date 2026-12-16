unsafe partial class Film
{
    static Q[] mesh = new Q[1500000];
    record Cut(int i, string id, int frame);
    record Song(int frames, Cut[] cuts, float[] beats, float[] kick, float[] snare, float[] hat, float[] notes);
    static Song music;
    static float[] bands, hits, stomps, steps;
    static void ReadMusic()
    {
        music = System.Text.Json.JsonSerializer.Deserialize<Song>(File.ReadAllText("out/edit.json"));
        bands = MemoryMarshal.Cast<byte, float>(File.ReadAllBytes("out/bands.bin")).ToArray();
        hits = music.kick.Concat(new float[] { 17.41f, 37.99f, 56.26f, 74.55f, 90.55f, 111.13f, 129.49f, 170.47f, 175.32f, 175.64f, 180.76f, 186.87f }).Order().Aggregate(new System.Collections.Generic.List<float>(), (a, x) => { if (a.Count == 0 || x - a[^1] > .09f) a.Add(x); return a; }).ToArray();
        // Limit the cadence while preserving the original kick track for the music.
        var plants = new System.Collections.Generic.List<float>();
        float Strength(float h) => bands[(int)Round(h * 100) * 3 + 2];
        foreach (float h in hits.Where(h => h < 129.12f))
        {
            if (plants.Count == 0 || h - plants[^1] >= .4f) plants.Add(h);
            else if (plants.Count > 1 && Strength(h) > Strength(plants[^1])) plants[^1] = h;
        }
        steps = plants.ToArray();
        stomps = music.beats.Where(b => b >= 129.4f && b < 166).ToArray();
    }
    static V X = V.UnitX, Y = V.UnitY, Z = V.UnitZ, O = V.Zero;
    static float Sat(float a) => Math.Clamp(a, 0, 1);
    static float E(float a, float b, float x) { float q = Sat((x - a) / (b - a)); return q * q * (3 - 2 * q); }
    static float L(float a, float b, float x) => a + (b - a) * x;
    static int Idx(float[] a, float t) => Array.FindLastIndex(a, v => v <= t);
    static float Pulse(float[] a, float t, float k) { int i = Idx(a, t); return i < 0 ? 0 : Exp(-k * (t - a[i])); }
    static float t, p, dt, kick, snare, hat, mid, ht, beat, wind, phase, pace, offset, ride, breach, dive, rise, surge;
    static int shot;
    // Same crest curves as ground() in world.glsl. Anchor feet, prints and the camera to the ridge.
    static bool OnCrest => shot is >= 1 and <= 8 or 10 or 11 or 51 or 57;
    static float Ridge(float x) => 1.48f * Sin(.176f * x) + .52f * Sin(.361f * x) + .22f * Sin(.63f * x);
    static V Path(float x) => OnCrest
        ? new V(x, .47f * Sin(.252f * x + 1.24f) + .13f * Sin(.51f * x) - (shot == 11 ? .4f * x : 0), Ridge(x))
        : new V(x, 0, 0);
    static V FootPath(float x, float side)
    {
        V pt = Path(x);
        if (OnCrest) pt.Y -= Abs(side) * ((side > 0 ? .33f : .53f) + (shot == 51 ? .29f : 0) - .045f * Sin(1.6f * x));
        return pt + side * Z;
    }
    static float Step(float time)
    {
        int n = Idx(steps, time);
        if (n < 0) return 0; // Both shutter samples start on the same foot.
        if (n + 1 == steps.Length) return n;
        float a = steps[n], b = steps[n + 1];
        // Preserve momentum through quick steps, then settle into longer rests.
        float span = Min(.72f, b - a);
        float q = Sat(1 - (b - time) / span);
        float v0 = n > 0 && b - a <= .72f ? span / Max(span, a - steps[n - 1]) : 0;
        float v1 = n + 2 < steps.Length && steps[n + 2] - b <= .72f ? span / Max(span, steps[n + 2] - b) : 0;
        return n + q * q * (3 - 2 * q) + q * (1 - q) * ((1 - q) * v0 - q * v1);
    }
    // The hammer and its rings use the same beat timestamps, including the first downstroke.
    static float HammerPhase()
    {
        int i = Math.Max(0, Idx(stomps, t));
        float period = stomps[1] - stomps[0];
        float cycle = (t - stomps[i]) / period;
        return cycle - Floor(cycle);
    }
    static float BackStep(int side) => side > 0 ? E(129.64f, 130.29f, t) : E(130.47f, 131.22f, t);
    static float PlantLift() => .54f * (1 - E(129.12f, 129.466f, t));
    static float MountLoad() => 1 - E(203.55f, 204.98f, t);
    static Q BuriedWorm(float time)
    {
        float height = 1.8f + 2.6f * E(147.7f, 165, time) + Surge(time) * .18f + E(192.4f, 200.6f, time) * 2.8f;
        return new Q(MoundX(time), 0, -6, height * (1 - E(200.65f, 202.45f, time)));
    }
    static float Head(float time) => (time - 203.4f) * 10;
    static float Weave(float x) => 3 * Sin(.096f * x);
    static float Surge(float time) => 4 * E(180.72f, 183.9f, time) + 5 * E(186.86f, 189.32f, time) + 3 * E(190.8f, 192.4f, time);
    static float MoundX(float time) => time < 170 ? L(48, 22, Sat((time - 147.7f) / 18.3f)) : 22 - Surge(time) - 10 * Pow(Sat((time - 192.4f) / 8.28f), 1.65f);
    // Directions live in the scene. The camera may rotate, roll and zoom independently.
    static V Direction(float yaw, float elevation) =>
        new(Sin(yaw) * Cos(elevation), Sin(elevation), -Cos(yaw) * Cos(elevation));

    static void Sky(int s, float a)
    {
        // Azimuth and elevation in radians. Only sunrise and the time lapse animate the sun.
        (float yaw, float pitch, float radius) = s switch
        {
            4 => (.235f, L(-.135f, .144f, E(0, 1.8f, dt)), .204f),
            5 => (.235f, .202f, .201f),
            6 => (.89f, .202f, .164f),
            8 => (-1.37f, .31f, .245f),
            9 => (.11f, .128f, .176f),
            10 => (-.21f, .215f, .123f),
            11 => (.05f, .17f, .109f),
            13 => (1.79f, .39f, .138f),
            15 => (1.54f, .38f, .131f),
            16 => (1.27f, .25f, .113f),
            18 or 19 => (-.84f, .21f, .113f),
            28 => (.17f, .156f, .151f),
            30 => (L(1.02f,.86f,a), L(.435f,.239f,a), .14f),
            >= 31 and <= 36 => (.86f, L(.239f,.183f,E(178.72f,200.6f,t)), .14f),
            37 => (-.315f,.173f,.14f),
            38 or 41 or 42 => (.24f,.137f,.202f),
            39 => (-1.12f, .119f, .155f),
            43 => (1.46f, .126f, .17f),
            _ => (.295f, .192f, .111f)
        };
        u[46] = new(Direction(yaw, pitch), radius);
        u[47] = new(Direction(.215f, .295f), .188f);
        u[48] = new(Direction(.518f, .401f), .076f);
    }

    // Editorial camera cues stay independent of the drum and thumper tracks.
    // Ease in over three frames, then settle without a rebound.
    static float LensAccent(int shotIndex, float time)
    {
        (float onset, float strength) = shotIndex switch
        {
            4  => (17.41f, .014f),   // First step
            37 => (200.67f, .018f),  // Breach
            52 => (283.64f, .020f),  // First ring after the blackout
            _  => (0f, 0f)
        };
        float age = time - onset;
        return strength * E(0, .12f, age) * (1 - E(.12f, .64f, age));
    }

    static void Stage(int f, float subframe)
    {
        t = (f + subframe) / 25f;
        if (t >= 214.48f && t < 214.68f) t = 214.48f;
        var cut = music.cuts.Last(c => c.frame <= Round(t * 25)); shot = cut.i; int s = shot;
        dt = t - cut.frame / 25f; p = dt * 25 / ((s == 57 ? music.frames : music.cuts[s + 1].frame) - cut.frame);
        float a = E(-.14f, 1.14f, p);
        kick = Pulse(hits, t + .012f, 12); snare = Pulse(music.snare, t, 6); hat = Pulse(music.hat, t, 17);
        mid = ht = 0; for (int j = -4; j <= 4; j++) { int b = Math.Clamp((int)(t * 100) + j, 0, bands.Length / 3 - 1) * 3; mid += bands[b] / 9; ht += bands[b + 1] / 9; }
        beat = Pulse(music.beats, t, 7);
        float note = Pulse(music.notes, t, 5);
        wind = s == 29 ? .16f * (1 - a) : s == 49 ? 0 : .26f + mid * .48f + snare * .65f + (s < 4 ? note : 0) + (s == 17 ? 2.2f * E(91.8f, 92.1f, t) * (1 - E(92.7f, 94.6f, t)) : 0);
        float end = s switch { <= 8 => 17.4f, 10 => 47.1f, 11 => 56.2f, >= 13 and <= 17 => 74.5f, 18 or 19 => 99.7f, 20 => 111.1f, 21 => 120.2f, _ => 0 };
        bool walking = end > 0 && s >= 4 && s != 16 && s != 17;
        pace = s == 11 ? .58f : .68f; offset = -pace * Floor(Step(end + .08f));
        if (s >= 13 && s <= 17) offset = -2.3f - pace * Step(88.2f);
        if (s == 18 || s == 19) offset = -2 - pace * Step(99.7f);
        phase = walking ? Step(t) : 0;
        float x = walking ? phase * pace + offset : 0;
        float anchor = walking ? offset + pace * (Step(t - .24f) + Step(t - .12f) + Step(t) + Step(t + .12f) + Step(t + .24f)) / 5 : 0;
        if (s == 16 || s == 17) x = anchor = -2.3f;
        float retreat = 1.65f * E(184.2f, 186.8f, t);
        if (s >= 22 && s <= 37) x = anchor = -1.52f - retreat + .79f * (1 - .5f * (BackStep(-1) + BackStep(1)));
        V feet = Path(x), at = Path(anchor), pole = O;
        if (s == 51) feet = at = Path(0);
        ride = Head(t); breach = E(200.65f, 202.45f, t); rise = 6 * E(244.5f, 246.95f, t) - 5 * E(247.2f, 253, t);
        dive = 82 * E(302f, 310.65f, t) - 13;
        surge = Surge(t);
        float mx = MoundX(t);
        float moundH = s < 27 || s > 37 ? 0 : BuriedWorm(t).W;
        V mound = new(mx, 0, -6), head = s == 37 ? new V(0, -4.9f + 12 * breach, -6) : new V(ride, 2 + rise, Weave(ride));
        V rider = O;
        if (s >= 37 && s <= 48 || s == 51 || s == 55) { rider = Worm(); if (s >= 38 && s <= 48) feet = rider; }
        V cam = O, aim = O; float lens = 1.2f, roll = 0;
        void C(V from, V to, float l = 1.2f, float r = 0) { cam = from; aim = to; lens = l; roll = r; }
        void F(V from, V to, float l = 1.2f, float r = 0) => C(at + from, at + to, l, r);
        switch (s)
        {
            case 0: C(new(-22 + 12 * p, 1 + 6 * a, 14 - 11 * p), new(2, 1, -45), 1.12f); break;
            case 1:
                float along = -12 + 6.4f * p;
                C(Path(along) + new V(0, 4.65f - 1.4f * a, 1.2f), Path(4) + new V(0, -1.02f, -1.4f), 1.49f); break;
            case 2: C(new(-3, 1.1f, 28 - 7 * a), new(-4, 1.9f, 0), 2.1f); break;
            case 3: C(new(-1, .85f, 10 - 5 * a), new(-.45f, 1, 0), 1.38f); break;
            case 4: F(new(-2 - 10 * p, 1 + 15 * a, 7 + 27 * a), new(1, .7f, 0), 1.03f); break;
            case 5: F(new(-3 + 6 * p, .8f, 7.5f), new(1.05f, .89f, 0), 1.56f); break;
            case 6: F(new(-4.4f + .9f * p, .72f + .5f * p, 1.05f), new(0, .64f, 0), 1.07f); break;
            case 7: F(new(-5, 17 - 10 * p, 4), new(.7f, 0, 0), 1.06f, .19f - .3f * p); break;
            case 8: F(new(4.5f - a, .68f, .6f), new(0, 1, 0), 1.21f); break;
            case 9:
            case 50:
            case 54:
                {
                    float z = 50 - 16 * dt, dx = 10 * Sin(dt * .69f);
                    C(new(dx, 8.7f + 1.5f * Sin(dt), z), new(dx + 5 * Cos(dt * .69f), s == 54 ? 8 : s == 50 ? 6.6f : 3.3f, z - 25), .94f, .13f * Sin(dt * 1.14f)); break;
                }
            case 10: F(new(-9 + 16 * p, 1.45f, 34 - 13 * p), new(4, 1, 0), 1.74f); break;
            case 11: F(new(9 - 6 * p, 3 + 6 * a, 14), new(.7f, -.1f, 0), 1.46f, -.08f); break;
            case 12: C(new(-62 + 33 * p, 62 - 30 * a, 30), new(-23, 0, 0), 1.04f, -.28f + .24f * p); break;
            case 13: F(new(-6, 1.3f + 2 * p, 2.4f), new(3, 3, 0), .96f); break;
            case 14: F(new(-1, .4f, 6.6f), new(1, .5f, -1), 1.25f); break;
            case 15: C(new(-19 + 6 * p, 1.55f, .5f), new(0, 4.8f, 0), 1.07f); break;
            case 16: C(new(-5, .99f, 2), new(-2, 1.24f, 0), 1.46f); break;
            case 17 when f < 2299:
                // Track low through the ribs before the 91.96 s snare.
                float rush = E(90.35f, 92.15f, t);
                C(new(-17 + 11 * rush, 1.02f + 1.24f * rush, 1.7f - 1.4f * rush), new(-1, 2.35f, 0), 1.06f); break;
            case 17:
                // Reverse outside the jaw and pull up as the gust moves down the skeleton.
                float reveal = E(91.63f, 95.26f, t);
                float drift = E(93.7f, 100.6f, t);
                C(new(4 + 16 * reveal - 32 * drift, 1.72f + 21 * reveal + 17 * drift, 1.5f + 22 * reveal + 35 * drift),
                  new(-3 - 18 * drift, 2.35f + reveal, 0), 1.16f + .18f * drift, -.16f * Sin(PI * reveal)); break;
            case 18: F(new(10 + 8 * p, 1.24f + 2 * p, 3 + 5 * p), new(-1, 2.3f, 0), 1.56f); break;
            case 19: F(new(-9 + 4 * p, 1, 0), new(1, .8f, 0), 1.1f); break;
            case 20: F(new(6 - 10 * p, 2.2f, 23 - 6 * a), new(1.9f, .3f, 0), 3.7f); break;
            case 21: F(new(6 - 7 * p, 2 - .7f * a, 6), new(.74f, .85f, 0), 1.48f); break;
            case 22: C(new(-1 + 4 * p, 1.1f + 1.6f * a, 4.5f - 1.6f * p), new(-.31f, .68f, 0), 1.36f); break;
            case 23: C(new(1, 9 - 3 * p, 1), O, 1.16f, p * .58f); break;
            case 24: C(new(.58f, 1.19f, 1.27f - .29f * p), new(0, 1.18f, 0), 1.75f); break;
            case 25: C(new(8, 1 + 5 * a, 21), O, 1.65f); break;
            case 26: C(new(3.2f - .8f * a, 2.45f, 3.9f), new(-.67f, .92f, 0), 1.62f); break;
            case 27: C(new(-6, 2.22f, 6), new(3, 1.35f, -.5f), 1.19f); break;
            case 28: C(new(30 + 5 * p, 2, 22), new(mx, 2, -6), 1.91f); break;
            case 29: F(new(.88f - .47f * a, 1.56f, 2.2f - 1.07f * a), new(.13f, 1.43f, 0), 1.8f); break;
            case 30: C(new(-6, 1.6f + 3 * a, 12), new(2, 1.6f, 0), 1.23f); break;
            case 31: F(new(-1.6f, 1.5f, 2.1f), new(.26f, 1.5f, 0), 1.88f); break;
            case 32: C(new(-4, 1.34f, 7), new(4, 1.7f, -2), 1.19f); break;
            case 33: F(new(2, 1, 3.8f), new(.44f, .83f, 0), 1.47f); break;
            case 34: C(new(5, 27 - 6 * p, 4), new(6, 0, -3), 1.15f, -.27f); break;
            case 35: F(new(-3, 1, 3), new(.44f, 1.1f, 0), 1.43f); break;
            case 36: C(new(mx - 8 - 7 * p, 2 + 3 * p, 1 + 8 * p), new(mx - 2, 2.6f, -6), .95f, .046f * Sin(dt * 2)); break;
            case 37: C(new(8.5f * (1 - a), 2.33f + 4.32f * a, 15 - 14 * a), new(0, 3.12f + 4 * breach, -6), 1.22f); break;
            case 38 when f < 5137:
                // Read the grip before cutting wide on the beat.
                float turn = .54f * MountLoad();
                V grip = rider + 4.12f * new V(0, Cos(turn) - 1, Sin(turn));
                C(grip + new V(.9f - dt, -.68f + 1.72f * E(203.4f, 205.48f, t), 3.28f + 1.35f * dt),
                  grip + new V(.03f, .59f, .38f * MountLoad()), 1.58f); break;
            case 38: C(head + new V(-12 + 11 * p, 7, 26), head + new V(-5, 1, 0), 1.28f); break;
            case 39: C(head + new V(23 - 9 * p, 4, 5 - 8 * p), head, 1.28f); break;
            case 40: C(head + new V(-23, 48 - 13 * p, 6), head - X * 12, 1.01f, -.4f + .65f * p); break;
            case 41: C(rider + new V(3 - 6 * p, 1.3f, 6 + p), rider + Y * .64f, 1.46f); break;
            case 42: C(head + new V(-15, 8, 58 - 14 * p), head - X * 9, 1.99f); break;
            case 43: C(rider + new V(-19 + 8 * p, 6, 6), rider + 2 * X, 1.1f, -.095f); break;
            case 44: C(head + new V(-5, 5, 22 - 9 * p), head - X * 4, 1.33f); break;
            case 45: C(head + new V(21 - 6 * p, 4, 12), head - X * 2, 1.15f); break;
            case 46: C(head + new V(7, 3 - 4 * p, 22), head - X * 4, 1.21f); break;
            case 47: C(rider + new V(5 - 8 * p, 1, 10 - 6 * a), rider + Y * .73f, 1.25f); break;
            case 48: C(head + new V(6, 6, 36), head - X * 7, 1.41f); break;
            case 49: C(new(0, 5, 20), new(0, 4 + 4 * a, -20), 1.16f); break;
            case 51: C(new(-8 + 11 * p, 4.45f + .42f * p, 11), new(1, 2.44f, 0), 1.04f); break;
            case 52: C(new(0, 28 - 12 * a, 26), O, 1.06f); break;
            case 53: C(new(-46 + 65 * p, 72 - 29 * p, 21), new(10, 0, -6), 1.01f, -.32f + .6f * p); break;
            case 55:
            case 56:
                // One camera for the entire dive and coda. Keep a nonzero horizontal offset at the pole.
                float pull = Sat((t - 302.12f) / (314.6f - 302.12f));
                float tilt = E(301.55f, 311.86f, t);
                C(new(17 * (1 - tilt) + .09f * tilt * (23f / 28), 14 + 76 * pull * (.36f + .64f * pull), 28 - 27.91f * tilt),
                  new(-6 * (1 - tilt), 0, 0), 1.25f, .13f * pull); break;
            case 57: C(new(-7, 3.8f, 21 + 10 * p), new(-4.4f, 3.2f, 0), 1.68f); break;
        }
        Sky(s, a);
        float slam = Pulse(stomps, t, 13);
        if (s >= 22 && s <= 37 && s != 29) Thumper(PlantLift(), slam);
        if (s >= 12 && s <= 19) Bones();
        if (s >= 2 && s <= 8 || s == 10 || s == 11 || s >= 13 && s <= 23 || s == 25 || s == 26 || s == 27 || s >= 29 && s <= 48 || s == 51 || s == 57) Walker(feet, walking, s >= 38 && s <= 48);
        V dir = V.Normalize(aim - cam), right = V.Normalize(V.Cross(dir, Y)), up = V.Cross(right, dir);
        u[0] = new(t, s, p, dt);
        u[1] = new(cam, lens * (1 + LensAccent(s, t)));
        u[2] = new(dir, roll);
        u[3] = new(right * Cos(roll) + up * Sin(roll), 0);
        u[4] = new(up * Cos(roll) - right * Sin(roll), 0);
        u[5] = new(kick, snare, hat, wind); u[6] = new(mid, ht, note, beat); u[7] = new(feet, 0); u[8] = new(mound, moundH);
        u[9] = new(aim, 0); u[10] = new(head, dive);
        u[45] = new(Pulse(music.hat, t, 8), Pulse(hits, t, 7), subframe, 0);
        float size = Math.Clamp(V.Distance(cam, aim) * 1.6f, 7, 90);
        if (s >= 13 && s <= 19) size = Max(22, size);
        V sun = s == 18 || s == 19 ? Direction(-.84f, .21f) :
            V.Normalize(new V(.64f, s >= 20 && s < 30 ? 1.18f : s == 30 ? 1.18f - .92f * a : .27f, -.85f));
        u[11] = new(sun, size);
        u[12] = new(surge, t, slam, 0);
        // Sample the same motion used by the mesh at possible emission times.
        // Reconstructing history also makes a seek or a still match a continuous render.
        if (s >= 27 && s <= 37)
            for (int j = 0; j <= 12; j++) u[50 + j] = BuriedWorm(t - j * .1f);
        int n = 0;
        void Ring(V point, float age, float speed, float force)
        {
            if (age < 0 || n >= 14) return;
            u[64 + n] = new(age, speed, Round((t - age) * 100), force);
            u[14 + n++] = new(point.X, point.Z, .08f + age * speed, force * (1 - E(.15f, 2.24f, age)));
        }
        if (s == 4) Ring(FootPath(.34f, .112f), t - 17.41f, 15, 2.7f);
        if (s == 52) Ring(O, t - 283.64f, 27, 3.95f);
        if (s >= 22 && s <= 28) foreach (var h in stomps) if (h <= t && t - h < 2.24f) Ring(O, t - h, 6, 1.28f);
        float[] events = walking ? steps : hits;
        int last = Idx(events, t + .009f);
        for (int i = last; i >= 0 && i > last - 18; i--)
        {
            float h = events[i], age = Max(0, t - h), z = 50 - 16 * (h - cut.frame / 25f);
            V pt = walking ? FootPath(i * pace + offset + .5f * pace, (.5f - i % 2) * .224f) : feet;
            if (walking && i > last - 14) u[30 + last - i] = new(pt, 1);
            if (age > 2.24f) continue;
            // Do not relocate pulses to a new source at a cut.
            if (s == 16 || s == 17 || (s == 18 || s == 38 || s == 55) && h < cut.frame / 25f) continue;
            if (s == 4 && Abs(h - 17.41f) < .09f) continue;
            // While the mechanism runs, only its impact clock can start a wave.
            if (s >= 22 && s <= 28) continue;
            float speed = 4, force = 1;
            if (s == 9 || s == 50 || s == 54) { pt = new(9 * Sin(i * 13.2f) + 10 * Sin((dt - age) * .69f), 0, z - 26); speed = 12; force = 1.4f; }
            if (s == 12 || s == 53) { pt = new((s == 12 ? -19 : 0) + 31 * Cos(i * 41f), 0, 22 * Sin(i * 63.3f)); speed = 18; force = 1.7f; }
            if (s == 20 || s == 21) speed = 8;
            if (s >= 27 && s <= 36 && Abs(MoundX(h) - MoundX(h + .09f)) < .006f) continue;
            if (s >= 27 && s <= 37) { pt = new V(MoundX(h), 0, -6); speed = 10; }
            if (s >= 38 && s <= 48) { pt = new(Head(h) - 4, 0, Weave(Head(h) - 4)); speed = 14; force = 1.45f; }
            if (s == 51) { pt = Circle(h); speed = 9; }
            if (s == 52 && h <= 283.73f) continue;
            if (s == 52 || s == 55 || s == 56)
            {
                pt = O;
                speed = s == 56 && h > 314 ? 87 : 18;
                force = s == 56 ? 1 + Sat((h - 311) / 3) * 2.4f : 1;
            }
            if (s >= 4 && s != 49 && s != 57 && s != 29) Ring(pt, age, speed, force);
        }
        u[13] = new(n, walking ? 1 : 0, s == 51 ? Circle(t).X : 0, s == 51 ? Circle(t).Z : 0);
    }
}
