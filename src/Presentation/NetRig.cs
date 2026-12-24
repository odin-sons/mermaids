using UnityEngine;

namespace Siren
{
    internal sealed partial class Rig
    {
        internal Player netTarget;
        internal Vector3 netAim,
            netOrigin;
        internal bool caught;
        GameObject net;
        Material twine;
        long closedAt = -1;
        LineRenderer[] strands;
        float nextFoam;
        Player fitted;
        Transform left,
            right,
            hips;

        void FitNet()
        {
            if (fitted == netTarget)
                return;
            fitted = netTarget;
            var targetRig = fitted.GetComponentInChildren<Animator>();
            left = right = hips = null;
            if (!targetRig || !targetRig.isHuman)
                return;
            left = targetRig.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            right = targetRig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            hips = targetRig.GetBoneTransform(HumanBodyBones.Hips);
        }

        void CastNet(ActionId action, float t)
        {
            if (action != ActionId.Net || !netTarget)
            {
                if (net && net.activeSelf)
                {
                    if (bubbles && closedAt >= 0)
                    {
                        var last = strands[16].GetPosition(0);
                        for (int i = 0; i < 36; i++)
                            Emit(
                                last + Radial(i) * .45f,
                                Radial(i) * .8f + Vector3.up * .64f,
                                .09f,
                                .45f,
                                new Color(.34f, 1, .75f, .8f)
                            );
                    }
                    closedAt = -1;
                    net.SetActive(false);
                }
                return;
            }
            float release = Rules.NetLaunch * .001f;
            float travel = Rules.NetHit * .001f - release;
            float flight = Mathf.Clamp01((t - release) / travel);
            float draw = Rules.Smooth(t / .4f);
            float cast = Rules.Smooth((t - .36f) / .22f);
            float work = caught ? Rules.Smooth((t - Rules.NetTug * .001f + .18f) / .22f) : 0;
            float tension = work * Mathf.Sin((t - Rules.NetTug * .001f) * 8);
            var direction = Siren.Flat(
                (t >= release && !caught ? netAim : netTarget.transform.position)
                    - transform.position
            );
            var face =
                direction.sqrMagnitude > .001f
                    ? Quaternion.LookRotation(direction)
                    : transform.rotation;
            bones[0].rotation =
                face
                * Quaternion.Euler(-14 * draw + cast * 24 - flight * 19, 25 * draw - 30 * cast, 0);
            bones[3].localRotation = Quaternion.Euler(12 * flight, 0, 0);
            if (caught)
            {
                bones[0].rotation *= Quaternion.Euler(
                    -6 - 18 * work + 6 * Mathf.Abs(tension),
                    10 * tension,
                    0
                );
                for (int j = 4; j <= 9; j++)
                    bones[j].localRotation = Quaternion.Euler(
                        (11 + 17 * work) * Mathf.Sin(t * 13 - .74f * (j - 4)),
                        0,
                        7 * tension
                    );
                if (work > 0 && bubbles && Time.time >= nextFoam)
                {
                    nextFoam = Time.time + .055f;
                    var tip = bones[9].position;
                    for (int k = -1; k <= 1; k++)
                        Emit(
                            tip,
                            face * new Vector3(k * .72f, .42f, 1.3f),
                            .19f,
                            .58f,
                            new Color(.63f, .91f, .86f, .55f)
                        );
                }
            }
            for (int i = 10; i <= 13; i += 3)
            {
                float side = i == 10 ? -1 : 1;
                float reach = .13f + .33f * cast - .16f * flight + .06f * tension * side;
                var point =
                    bones[i].position
                    + face
                        * new Vector3(
                            side * (.18f - .23f * cast),
                            .25f * draw - .31f * cast,
                            reach
                        );
                if (caught)
                {
                    var chest = (bones[10].position + bones[13].position) * .5f - Vector3.up * .14f;
                    point =
                        chest
                        + face
                            * new Vector3(
                                side * .032f,
                                0,
                                .33f + side * (.06f * (1 - work) + .18f * tension)
                            );
                }
                Arm(
                    i,
                    point,
                    face,
                    face * Quaternion.Euler(-84, 0, side * 12),
                    face * new Vector3(side * .8f, -.72f, -work)
                );
            }
            if (!net)
            {
                var shader = EffectShader();
                if (!shader)
                    return;
                net = new GameObject("Siren fishing net");
                net.transform.SetParent(transform, false);
                twine = new Material(shader);
                strands = new LineRenderer[30];
                for (int i = 0; i < strands.Length; i++)
                {
                    var obj = new GameObject("Cord");
                    obj.transform.SetParent(net.transform, false);
                    var line = strands[i] = obj.AddComponent<LineRenderer>();
                    line.sharedMaterial = twine;
                    line.useWorldSpace = true;
                    line.positionCount =
                        i >= 18 ? 2
                        : i == 17 ? 14
                        : i == 16 ? 41
                        : 11;
                    line.widthMultiplier =
                        i >= 26 ? .052f
                        : i >= 18 ? .066f
                        : i >= 16 ? .029f
                        : .017f;
                    var shade =
                        i >= 26 ? new Color(.39f, 1, .69f, .78f)
                        : i >= 18 ? new Color(.36f, .31f, .21f, 1)
                        : new Color(.082f, .23f, .16f, 1);
                    line.startColor = shade;
                    line.endColor = i >= 18 ? shade : new Color(.19f, .32f, .21f, 1);
                }
            }
            net.SetActive(true);
            FitNet();
            var handA = bones[12].TransformPoint(Pad(10));
            var handB = bones[15].TransformPoint(Pad(13));
            bool first = Vector3.Dot(handA - handB, direction) > 0;
            var grip = first ? handA : handB;
            strands[17].SetPosition(0, first ? handB : handA);
            var anchor = netTarget.GetCenterPoint();
            var head = Head(netTarget);
            var shoulders =
                left && right
                    ? (left.position + right.position) * .5f
                    : (head ? head.position : netTarget.GetEyePoint()) - Vector3.up * .23f;
            var waist = hips ? hips.position : anchor;
            var across =
                left && right
                    ? (right.position - left.position).normalized
                    : netTarget.transform.right;
            var back = Vector3.Cross(across, (shoulders - waist).normalized).normalized;
            if (back.sqrMagnitude < .5f)
                back = netTarget.transform.forward;
            var launch = Vector3.Lerp(grip, netOrigin, Rules.Smooth((t - release + .12f) / .12f));
            var center = Vector3.Lerp(launch, caught ? anchor : netAim, flight);
            center.y += Rules.NetLift(flight);
            float close = caught ? Rules.Smooth((t - Rules.NetHit * .001f) / .28f) : 0;
            if (caught && closedAt != actionStart)
            {
                closedAt = actionStart;
                if (bubbles)
                    Splash(anchor, 38);
            }
            // The folded bundle reaches the guard first. Only a confirmed catch opens the skirt.
            float radius = .10f + .19f * flight + (caught ? 1.14f - .74f * close : 0);
            Vector3 Knot(float angle, float level)
            {
                float r = radius * Mathf.Lerp(level, Mathf.Sqrt(level), close);
                var open =
                    center
                    + new Vector3(
                        Mathf.Cos(angle) * r,
                        (.5f - level) * (.14f + flight * .29f),
                        Mathf.Sin(angle) * r
                    );
                if (close <= 0)
                    return open;
                float skew = Mathf.Sin(3 * angle + 4 * level);
                float spread = Rules.Smooth(level / .32f) * (1 + .075f * skew);
                var spine = Vector3.Lerp(
                    shoulders + Vector3.up * .22f,
                    waist - Vector3.up * .22f,
                    level
                );
                var radial =
                    across * (Mathf.Cos(angle) * (.47f - .13f * level))
                    + back * (Mathf.Sin(angle) * .34f);
                var sag = Vector3.down * (.11f + .045f * skew) * level * (1 - .65f * work);
                var stretch =
                    (grip - shoulders).normalized
                    * (.17f + .29f * work)
                    * (1 - level)
                    * (1 - level);
                return Vector3.Lerp(open, spine + radial * spread + sag + stretch, close);
            }
            for (int i = 0; i < 16; i++)
            for (int j = 0; j <= 10; j++)
                strands[i]
                    .SetPosition(
                        j,
                        Knot((i % 8) * Mathf.PI / 4 + (i < 8 ? 1 : -1) * j * Mathf.PI / 16, j * .1f)
                    );
            for (int j = 0; j <= 40; j++)
                strands[16].SetPosition(j, Knot(j * Mathf.PI / 20, 1));
            for (int i = 0; i < 12; i++)
            {
                var item = strands[18 + i];
                item.enabled = caught;
                if (!caught)
                    continue;
                var point = Knot(
                    i < 8 ? i * Mathf.PI / 4 + Mathf.PI / 8 : (i - 8) * Mathf.PI / 2 + Mathf.PI / 8,
                    i < 8 ? 1 : .6f
                );
                item.SetPosition(0, point);
                item.SetPosition(1, point - Vector3.up * (i < 8 ? .084f : .044f));
            }
            for (int j = 0; j <= 12; j++)
            {
                float f = j / 12f;
                var wave = face * Vector3.right * Mathf.Sin(11 * f + 7 * t) * .26f;
                strands[17]
                    .SetPosition(
                        j + 1,
                        Vector3.Lerp(grip, Knot(0, 0), f)
                            + (wave - Vector3.up * (caught ? .66f : 1.2f))
                                * f
                                * (1 - f)
                                * flight
                                * (1 - .91f * work)
                    );
            }
        }
    }
}
