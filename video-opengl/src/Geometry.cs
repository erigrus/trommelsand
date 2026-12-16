unsafe partial class Film
{
    static void Quad(V a, V b, V c, V d, float m)
    {
        mesh[count++] = new(a, m); mesh[count++] = new(b, m); mesh[count++] = new(c, m);
        mesh[count++] = new(c, m); mesh[count++] = new(d, m); mesh[count++] = new(a, m);
    }
    static void Tube(V a, V b, float r, float q, float m, int sides = 10)
    {
        V n = V.Normalize(b - a), i = V.Normalize(V.Cross(n, Abs(n.Y) < .92f ? Y : Z)), j = V.Cross(n, i);
        V prev = i;
        for (int k = 1; k <= sides; k++)
        {
            float w = k * (Tau / sides); V v = i * Cos(w) + j * Sin(w);
            Quad(a + prev * r, b + prev * q, b + v * q, a + v * r, m); prev = v;
        }
    }
    static void Skin(int rows, int cols, Func<int, float, V> fn, float mat)
    {
        Span<V> prev = stackalloc V[cols + 1];
        for (int j = 0; j <= rows; j++)
        {
            V old = O, last = O;
            for (int i = 0; i <= cols; i++)
            {
                V pt = fn(j, i * (Tau / cols)), o = prev[i];
                if (j * i != 0) Quad(old, o, pt, last, mat);
                last = pt; old = o; prev[i] = pt;
            }
        }
    }
    static void Ball(V c, float x, float y, float z, float m)
    {
        Skin(9, 16, (j, w) => { float h = j * PI / 9 - PI / 2; return c + new V(x * Cos(w) * Cos(h), y * Sin(h), z * Sin(w) * Cos(h)); }, m);
    }
    // Sweep a single sleeve of cloth around the bend. Adjacent sections share
    // their entire rim, including on the outside of a raised knee.
    static void Leg(V hip, V knee, V ankle, V lateral)
    {
        V thigh = V.Normalize(knee - hip), shin = V.Normalize(ankle - knee);
        const float reach = .145f;
        Skin(8, 20, (row, angle) =>
        {
            float u = Sat((row - 1) / 6f);
            V tangent = V.Normalize(V.Lerp(thigh, shin, u));
            V front = V.Normalize(V.Cross(lateral, tangent));
            V side = V.Cross(tangent, front);
            // Quadratic bend tangent to the two straight sections.
            V center = knee + reach * (u * u * shin - (1 - u) * (1 - u) * thigh);
            float radius = L(.098f, .077f, u) + .009f * Sin(PI * u);
            if (row == 0) { center = hip; radius = .115f; }
            if (row == 8) { center = ankle; radius = .055f; }
            return center + radius * (Cos(angle) * front + Sin(angle) * side);
        }, 1);
    }
    // A curved sole rolls through push-off and heel strike around the ankle.
    static void Boot(V ankle, V heading, float pitch)
    {
        V side = V.Normalize(V.Cross(heading, Y));
        V toe = heading * Cos(pitch) + Y * Sin(pitch);
        V normal = Y * Cos(pitch) - heading * Sin(pitch);
        V center = ankle + .047f * toe - .033f * normal;
        Skin(8, 14, (j, angle) =>
        {
            float lat = PI * (j / 8f - .5f);
            return center + .077f * Sin(lat) * normal +
                Cos(lat) * (.169f * Cos(angle) * toe + .081f * Sin(angle) * side);
        }, 1);
    }
    static void Walker(V root, bool moving, bool riding)
    {
        int firstVertex = count;
        float climb = riding ? MountLoad() : 0;
        float clock = shot == 29 ? 166 + .25f * dt : t;
        float gait = moving ? phase : shot == 33 ? retreatPhase() : 0;
        float retreatPhase() => E(184.2f, 186.8f, t) * 4;
        float stride = moving ? .5f * pace : riding ? .32f : shot == 33 ? .195f : .124f;
        float load = moving ? Sin(PI * gait) : 0;
        float swing = moving ? Cos(PI * gait) : 0;
        float bob = .052f * load * load;
        float lean = riding ? .22f : shot == 35 ? .14f : moving ? .077f + .026f * Cos(2 * PI * gait) : .045f;
        V heading = X;
        if (OnCrest)
        {
            V tangent = Path(root.X + .2f) - Path(root.X - .2f);
            heading = V.Normalize(new V(tangent.X, 0, tangent.Z));
        }
        V lateral = V.Cross(heading, Y);
        if (shot == 22) bob = .044f * Abs(Sin(PI * (BackStep(-1) + BackStep(1))));
        lean += climb * .23f;
        V hip = root + Y * ((riding ? .73f - .26f * climb : moving ? .855f : .89f) + bob)
            - lean * .36f * heading + lateral * (.055f * load);
        V chest = hip + Y * (.49f - .27f * bob) + heading * lean - lateral * (.028f * load);
        V neck = chest + .105f * Y;
        foreach (int sign in new[] { -1, 1 })
        {
            float step = gait + (sign > 0 ? 0 : 1); step -= 2 * Floor(step * .5f);
            float lift = (moving || shot == 33) && step > 1 ? -.175f * Sin(PI * step) : 0;
            float dx = stride * (step < 1 ? 1 - step * 2 : 2 * step - 3);
            if (shot == 33) dx = -dx;
            if (shot == 22)
            {
                // In world space the support ankle stays put during the other foot's swing.
                float back = BackStep(sign);
                dx = -.73f + sign * .124f - .79f * back - root.X;
                lift = .155f * Sin(PI * back);
            }
            float pitch = 0;
            V ankle = root + X * dx + Z * sign * (riding ? .27f : .112f) + Y * (.091f + lift);
            if (moving)
            {
                float flight = Sat(step - 1);
                float arc = Sin(PI * flight);
                // Keep the planted foot fixed. Let the trailing heel rise before the knee swings forward.
                if (step > 1)
                {
                    dx += pace * (E(.05f, .95f, flight) - flight);
                    lift = arc * (.147f + .046f * Cos(PI * flight));
                }
                float x = root.X + dx;
                pitch = Atan((Path(x + .1f).Y - Path(x - .1f).Y) * 5)
                    - .47f * Sin(2 * PI * flight) * arc;
                ankle = FootPath(x, sign * (.112f + .024f * arc)) + Y * (.11f + lift);
            }
            V joint = hip + .098f * lateral * sign + .041f * swing * sign * heading;
            V knee = (joint + ankle) * .5f + X * (.075f + .75f * lift + (riding ? .14f : 0));
            if (moving)
            {
                // Two rigid leg segments. Bend in the plane of travel as the ankle rises.
                V leg = ankle - joint;
                V bend = V.Normalize(V.Cross(lateral, leg));
                knee = (joint + ankle) * .5f + bend * Sqrt(Max(.0025f, .438f * .438f - .25f * leg.LengthSquared()));
            }
            Leg(joint, knee, ankle, lateral);
            for (int j = 0; j < 5; j++) Tube(V.Lerp(ankle, knee, .09f + j * .106f), V.Lerp(ankle, knee, .18f + j * .106f), .071f + .004f * j, .069f + .004f * j, 2);
            Boot(ankle, heading, pitch);
            float reachPhase = sign * swing;
            V shoulder = chest + .191f * sign * lateral - Y * (.04f - .018f * load * sign) - heading * (.051f * reachPhase);
            V elbow = shoulder - Y * .285f + lateral * sign * .048f - heading * (.08f + dx * .38f);
            V hand = elbow + heading * (riding ? .26f : .13f - dx * .29f) - Y * (riding ? .08f : .235f);
            if (moving)
            {
                float angle = -.13f - .46f * reachPhase - .07f * load * sign;
                elbow = shoulder + .304f * (Sin(angle) * heading - Cos(angle) * Y) + .043f * sign * lateral;
                angle += .58f - .12f * reachPhase;
                hand = elbow + .268f * (Sin(angle) * heading - Cos(angle) * Y);
            }
            if (shot == 22 && sign == 1)
            {
                float reach = 1 - E(129.53f, 130.23f, t);
                hand = V.Lerp(hand, new V(-.09f, 1.04f + PlantLift(), .034f), reach);
                elbow = V.Lerp(elbow, (hand + shoulder) * .5f - Y * .063f, reach);
            }
            if (climb > 0)
            {
                V grip = root + X * (.67f + sign * .13f) + Y * .23f + Z * sign * .34f;
                hand = V.Lerp(hand, grip, climb);
                elbow = V.Lerp(elbow, (hand + shoulder) * .5f + Z * sign * .155f, climb);
            }
            Tube(shoulder, elbow, .103f, .082f, 3); Tube(elbow, hand, .084f, .052f, 2); Ball(hand, .056f, .083f, .06f, 1);
            if (riding) Tube(hand, root + X * 1.52f + Z * sign * .55f - Y * .28f, .012f, .012f, 4);
        }
        Tube(hip - Y * .13f, hip + Y * .14f, .22f, .164f, 1); Tube(hip, chest, .17f, .226f, 2);
        for (int k = 0; k < 4; k++) Tube(hip + Y * (.05f + k * .038f), hip + Y * (.084f + k * .038f), .196f, .195f, k == 2 ? 4 : 1);
        Tube(chest + Z * .19f, hip - Z * .18f + X * .16f, .034f, .038f, 4);
        float flow = (riding ? 1.12f : .36f) + wind * .27f + bob * 1.35f;
        Skin(24, 56, (j, b) =>
        {
            float h = j / 24f, ang = b * .87f + .13f * PI, fold = .034f * Sin(ang * 11 + 3 * h + Sin(h * 6 - clock * 4)) + .012f * Sin(ang * 22 + h);
            float rad = .226f + .225f * h + fold;
            float wave = h * h * (.078f * Sin(ang * 5 - clock * 4) + .065f * Sin(9 * h - clock * 6 + ang));
            return neck + new V(rad * Cos(ang) - flow * Pow(h, 1.56f) + wave, -.06f - h * 1.18f + flow * h * h * .32f + wave, rad * Sin(ang) * 1.22f + .105f * h * (load - .6f * swing) + .125f * h * h * Sin(h * 8 - clock * 4));
        }, 3);
        V head = neck + Y * (.165f - .18f * bob) + heading * (.047f + .16f * bob);
        for (int side = -1; side <= 1; side += 2)
        {
            V anchor = neck + Z * side * .17f + .104f * X;
            Tube(anchor, anchor + .16f * X - .07f * Y, .021f, .034f, 5);
            Ball(anchor, .043f, .045f, .051f, 4);
        }
        Ball(head + .055f * X, .138f, .183f, .134f, 1);
        for (int j = 0; j < 4; j++) Ball(head + .084f * X - Y * (.032f + j * .018f), .135f, .047f, .142f, j == 1 ? 2 : 1);
        Skin(19, 38, (j, b) =>
        {
            float h = j / 19f, ang = b * .884f + .116f * PI, rad = (.176f + .08f * h) * Sqrt(Sat(h * 4)) * (1 + .051f * Sin(7 * ang + h * 2));
            return head + new V(rad * Cos(ang) + .034f - .093f * h, .226f - .474f * h, rad * .86f * Sin(ang));
        }, 3);
        for (int j = 0; j < 5; j++) Ball(neck + Y * (j * .037f - .06f) + X * (.01f * j), .264f - j * .012f, .079f, .243f - j * .012f, j == 3 ? 4 : 2);
        for (int k = 0; k < 2; k++)
        {
            V A = neck - Z * (.15f - .12f * k);
            for (int j = 1; j <= 26; j++)
            {
                float h = j / 26f;
                V B = neck - X * (h * (1.09f + flow * .71f)) + Y * (.08f * Sin(12 * h - clock * 5 + k) * h + .16f * h * Sin(h * 4 - clock * 2) - .22f * h * k) + Z * (.1f * Sin(h * 6 + clock * 3) * h - .15f + .12f * k);
                Quad(A, B, B - Y * (.098f - .05f * h), A - Y * (.098f - .05f * h), k == 0 ? 4 : 3); A = B;
            }
        }
        if (climb > 0)
        {
            // Swing the entire braced pose around the rounded armour, including the reins.
            float angle = .54f * climb;
            V axis = root - 4.12f * Y;
            for (int i = firstVertex; i < count; i++)
            {
                Q q = mesh[i];
                float dy = q.Y - axis.Y, dz = q.Z - axis.Z;
                q.Y = axis.Y + dy * Cos(angle) - dz * Sin(angle);
                q.Z = axis.Z + dy * Sin(angle) + dz * Cos(angle);
                mesh[i] = q;
            }
        }
        if (shot < 22) { V a = chest - X * .29f + Z * .27f + Y * .25f, b = hip - X * .34f - Z * .21f - Y * .16f; Tube(a, b, .036f, .036f, 1); Tube(a, V.Lerp(a, b, .215f), .078f, .075f, 2); Tube(a, a + Y * .03f, .079f, .07f, 4); }
    }
    static void Thumper(float y, float pulse)
    {
        V baseP = Y * y;
        Tube(baseP - .24f * Y, baseP + 1.62f * Y, .079f, .061f, 5, 24);
        for (int i = 0; i < 3; i++)
        {
            float b = i * Tau / 3; V end = baseP + .44f * (Cos(b) * X + Sin(b) * Z);
            Tube(baseP + Y * .41f, end, .04f, .026f, 5); Tube(end - Y * .11f, end + .06f * Y, .078f, .045f, 1);
        }
        for (int i = 0; i < 16; i++) { V r = baseP + Y * (.46f + .026f * i); Tube(r, r + Y * .018f, .096f, .096f, i % 4 == 0 ? 4 : 2, 20); }
        float cycle = HammerPhase();
        V hammer = baseP + Y * (.89f + (t < 166 ? .38f * E(0, .68f, cycle) * (1 - E(.79f, 1, cycle)) : 0));
        for (int i = 0; i < 9; i++)
        {
            V r = hammer + Y * i * .037f; float w = i == 0 || i == 8 ? .178f : .155f;
            Tube(r, r + .038f * Y, w, w, i == 1 || i == 6 ? 4 : i == 4 ? 1 : 5, 32);
        }
        Tube(hammer + .334f * Y, hammer + .36f * Y, .18f, .04f, 5, 32);
        Ball(baseP + 1.62f * Y, .103f, .041f, .103f, 4);
    }
    static void Bones()
    {
        var rng = new Random(543); float R() => rng.NextSingle();
        for (int i = 0; i < 17; i++)
        {
            float x = -i * 2.85f, rad = (7.1f - i * .145f) * (1 + .051f * Sin(i * 13)), z = 1.6f * Sin(i * .41f);
            foreach (int side in new[] { -1, 1 })
            {
                if (i != 0 && R() < .13f) continue;
                float end = i == 0 ? 1.607f : R() < .29f ? R() * .98f : 1.04f + .5f * R();
                int rows = i == 0 ? 50 : 29;
                Skin(rows, 13, (j, b) =>
                {
                    float f = (float)j / rows, ang = L(-.73f, end, f), r = (i == 0 ? .97f : .72f - .54f * f) * (.95f + .086f * Sin(j * .9f + i) + .084f * Cos(3 * b));
                    V n = new(0, Sin(ang), side * Cos(ang));
                    return new V(x + (i == 0 ? 0 : 2.2f * Sin(f * 3.25f)), rad * .52f, z) + n * (rad + r * Cos(b)) + X * (r * Sin(b) * .81f);
                }, 6);
                if (i == 0) for (int j = 0; j < 54; j++)
                {
                    float angle = L(-.6f, 1.57f, j / 54f); if (R() < .12f) continue;
                    V n = new(0, Sin(angle), side * Cos(angle)), root = new V(0, rad * .52f, z) + n * (rad - .54f);
                    float len = .81f + R() * 1.14f; V mid = root - n * (len * .55f) + X * .19f;
                    Tube(root, mid, .165f, .091f, 7); Tube(mid, root - n * len + X * (.2f + R() * .53f), .093f, .004f, 7);
                }
            }
            for (int j = 0; j < 5; j++) Ball(new(x + R(), -.11f, z + (R() > .5f ? 1 : -1) * rad * .87f), .73f * R(), .75f * R(), .8f * R(), 6);
        }
    }
    static V Circle(float h) => new(19 * Cos((h - 272) * .49f), -7.25f, -26 + 11 * Sin((h - 272) * .49f));
    static V Worm()
    {
        V Center(float d)
        {
            if (shot == 37) return new V(.72f * Sin(d * .21f), -4.9f + 12 * breach - .089f * d * d, -6 - d * .89f);
            if (shot == 51) return Circle(t - d * .125f);
            if (shot == 55) { float k = d - dive, b = .5f * (k + Sqrt(k * k + 14)); return new V(-b, k - b + 1.35f + .5f * Sin(.35f * b), 3 * Sin(.19f * b) * E(0, 15, b)); }
            float x = ride - d;
            return new V(x, 1.55f + rise * Exp(-d * .075f) + 1.08f * Cos(x * .22f) - .091f * d, Weave(x));
        }
        (V n, V y, V z) Basis(float d) { V n = V.Normalize(Center(d - .1f) - Center(d + .1f)), z = V.Normalize(V.Cross(n, shot != 55 && Abs(n.Y) > .95f ? X : Y)); return (n, V.Cross(z, n), z); }
        float Radius(float d) => (shot == 37 ? 5.15f : 4.08f) * (1 - .32f * E(26, 52, d) - .65f * E(36, 52, d)) * (1 + .033f * Sin(d * 1.1f - t * 3) * snare);
        V rider = O;
        for (int i = 0; i < 36; i++)
        {
            float d = i * 1.45f;
            var (n, y, z) = Basis(d); V center = Center(d); float r = Radius(d);
            if (i == 4) rider = center + y * (r * 1.013f);
            if (center.Y < -13) continue;
            Skin(7, 84, (j, b) =>
            {
                float h = j / 7f;
                float taper = i == 35 ? 1 - E(.32f, 1, h) : 1;
                  float scale = .955f + .056f * Sin(PI * h) + .034f * Sin(2.8f * h) + .022f * Cos(14 * b + .22f * i) + .01f * Sin(33 * b + i);
                return center + n * (1 - 2.04f * h + .16f * Sin(14 * b)) + r * taper * scale * (y * Cos(b) + z * Sin(b));
            }, 8 + i % 4 * .1f);
            if (i >= 33) continue;
            for (int k = 0; k < 14; k++)
            {
                float b = k * Tau / 14; V normal = Cos(b) * y + Sin(b) * z;
                V c = center + normal * r * 1.041f;
                float scale = 1 - E(25, 33, i);
                Tube(c + n * .55f, c - n * 1.18f * scale + normal * (.197f * scale), .148f * scale, .014f, 9, 6);
            }
        }
        if (shot != 55 || dive < 6)
        {
            var (n, y, z) = Basis(0); V c = Center(0); float r = Radius(0);
            V Rad(float b) => Cos(b) * y + Sin(b) * z;
            for (int i = 0; i < 4; i++)
            {
                float rr = r * (1 - i * .15f); V root = c + n * (1.04f - .34f * i);
                Skin(9, 112, (j, b) => { float h = j / 9f; return root + Rad(b) * (rr - .19f * r * h + .05f * Cos(29 * b)) + n * (.17f * Sin(h * PI) - .38f * h); }, i == 0 ? 9 : 10);
                int teeth = 72 - i * 7;
                for (int j = 0; j < teeth; j++)
                {
                    float ang = j * Tau / teeth + i;
                    V a = root + Rad(ang) * rr * .925f, b = a - Rad(ang) * rr * (.095f + .073f * Sin(j * 21)) + n * .3f;
                    Tube(a, b, .115f, .047f, 11, 6); Tube(b, b - Rad(ang + .14f) * rr * .219f - n * .36f, .051f, .002f, 11, 6);
                }
            }
            Tube(c - n * 1.06f, c - n * 1.18f, r * .51f, .001f, 1, 64);
        }
        return rider;
    }
}
