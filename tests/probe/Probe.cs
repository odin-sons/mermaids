using System.Collections;
using System.IO;
using System.Linq;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

[BepInPlugin("local.contact.preview", "Contact", "1.0.0")]
public class Probe : BaseUnityPlugin
{
    void CheckSettings()
    {
        var config = BepInEx
            .Bootstrap
            .Chainloader
            .PluginInfos["Odin_Sons.Mermaids"]
            .Instance
            .Config;
        if (config.Count == 0)
            throw new System.Exception("No Mermaids settings");
        foreach (var entry in config.Select(pair => pair.Value))
        {
            var tag = entry.Description.Tags.Single(t =>
                t.GetType().DeclaringType?.FullName == "Siren.Settings" &&
                t.GetType().Name == "ConfigurationManagerAttributes"
            );
            foreach (var property in new[] { "Category", "DispName", "Description" })
            {
                var text = (string)tag.GetType().GetProperty(property).GetValue(tag);
                if (string.IsNullOrWhiteSpace(text) || text.StartsWith("[mermaids_"))
                    throw new System.Exception($"Missing {entry.Definition.Key} {property}");
            }
        }
        Logger.LogInfo(
            $"Verified {config.Count} settings for {Localization.instance.Localize("$mermaids_siren")}"
        );
    }

    IEnumerator Start()
    {
        while (!ZNetScene.instance || !ZoneSystem.instance || !ZNet.instance || !ObjectDB.instance)
            yield return null;
        yield return new WaitForSeconds(1);
        try
        {
            var loc = Localization.instance;
            CheckSettings();
            foreach (var key in new[] { "mermaids_siren", "mermaids_config_song_radius_desc" })
            {
                var value = loc.Localize("$" + key);
                if (
                    string.IsNullOrWhiteSpace(value)
                    || value == "$" + key
                    || value == "[" + key + "]"
                )
                    throw new System.Exception("Missing translation for " + key);
            }
            foreach (var method in Harmony.GetAllPatchedMethods())
            {
                if (
                    (
                        method.DeclaringType == typeof(MonsterAI)
                        || method.DeclaringType == typeof(Localization)
                    ) && Harmony.GetPatchInfo(method).Owners.Contains("Odin_Sons.Mermaids")
                )
                    throw new System.Exception("Unexpected global patch " + method);
            }
            VersionProbe.Verify();
            Logger.LogInfo("Mermaids version exchange passed");
            var expected = System.Environment.GetEnvironmentVariable("MERMAIDS_PROBE_PROVIDER");
            if (!string.IsNullOrEmpty(expected))
            {
                SettingsProbe.Verify(expected);
                Logger.LogInfo("Settings probe passed for " + expected);
                yield break;
            }
            Sample();
        }
        catch (System.Exception e)
        {
            Logger.LogError(e);
        }
        finally
        {
            Application.Quit();
        }
    }

    void CheckCombat(GameObject actor, Player rider, ZDO z, Component mob)
    {
        var cut = AccessTools.Method("Siren.Siren:CheckNetCut");
        var attack = AccessTools.Field(typeof(Humanoid), "m_currentAttack");
        var weapon = ZNetScene.instance.GetPrefab("AxeStone").GetComponent<ItemDrop>().m_itemData;
        var playerState = rider.GetComponent<ZNetView>().GetZDO();
        long start = (long)(ZNet.instance.GetTimeSeconds() * 1000) - 200;
        void Swing(Attack.AttackType type)
        {
            var swing = new Attack { m_attackType = type };
            AccessTools.Field(typeof(Attack), "m_weapon").SetValue(swing, weapon);
            attack.SetValue(rider, swing);
            cut.Invoke(mob, new object[] { z, rider });
        }

        z.Set("siren.start", start);
        z.Set("siren.state", 12);
        z.Set("siren.caught", true);
        z.Set("siren.target", rider.GetZDOID());
        Swing(Attack.AttackType.Horizontal);
        Swing(Attack.AttackType.Area);
        Swing(Attack.AttackType.Projectile);
        if (playerState.GetLong("siren.escape", -1) == start)
            throw new System.Exception("An old, area or projectile attack cut the net");
        Swing(Attack.AttackType.Vertical);
        if (playerState.GetLong("siren.escape", -1) != start)
            throw new System.Exception("The axe did not cut the net");
        z.Set("siren.start", ++start);
        z.Set("siren.caught", false);
        Swing(Attack.AttackType.Horizontal);
        z.Set("siren.caught", true);
        cut.Invoke(mob, new object[] { z, rider });
        if (playerState.GetLong("siren.escape", -1) == start)
            throw new System.Exception("Swing started in flight cut the net");
        Swing(Attack.AttackType.Horizontal);
        if (playerState.GetLong("siren.escape", -1) != start)
            throw new System.Exception("First swing on catch frame missed");
        attack.SetValue(rider, null);
        z.Set("siren.caught", false);
        z.Set("siren.state", 0);
        Logger.LogInfo("Net cuts passed");

        var zones = ZoneSystem.instance;
        var brain = actor.GetComponent<MonsterAI>();
        var canHunt = AccessTools.Method("Siren.SirenAI:CanHunt");
        bool Hunt() => (bool)canHunt.Invoke(brain, new object[] { z });
        var stranger = Instantiate(
                ZNetScene.instance.GetPrefab("Player"),
                actor.transform.position,
                Quaternion.identity
            )
            .GetComponent<Player>();
        zones.SetGlobalKey(GlobalKeys.PassiveMobs);
        try
        {
            if (Hunt())
                throw new System.Exception("Passive Siren is hunting");
            AccessTools.Method("Siren.SirenAI:OnDamaged").Invoke(brain, new object[] { 1f, rider });
            var select = AccessTools.Method("Siren.TargetSelection:Select");
            var target = select.Invoke(null, new object[] { z, actor.transform.position, 0f });
            if (!Hunt() || (Player)target != rider)
                throw new System.Exception(
                    "Siren did not select the attacker over the nearer bystander"
                );
            rider.AddNoise(20);
            Advance(31);
            if (!brain.CanHearTarget(rider) || !Hunt())
                throw new System.Exception("Lost audible attacker after 30 seconds");
            rider.transform.position += Vector3.forward * 200;
            Advance(31);
            if (Hunt())
                throw new System.Exception("Unseen attacker retained");
        }
        finally
        {
            zones.RemoveGlobalKey(GlobalKeys.PassiveMobs);
            ZNetScene.instance.Destroy(stranger.gameObject);
        }
        if (!Hunt())
            throw new System.Exception("World modifier change ignored");
        Logger.LogInfo("Passive targets passed");
    }

    void DeckTest(GameObject singer, Vector3 sea)
    {
        var scene = SceneManager.CreateScene(
            "Tide deck check",
            new CreateSceneParameters(LocalPhysicsMode.Physics3D)
        );
        var world = scene.GetPhysicsScene();
        var net = ZNetScene.instance;
        var ship = Instantiate(net.GetPrefab("Karve"), sea, Quaternion.identity)
            .GetComponent<Ship>();
        var p = Instantiate(net.GetPrefab("Player"), sea + Vector3.up * 3, Quaternion.identity)
            .GetComponent<Player>();
        p.enabled = false;
        var rb = p.GetComponent<Rigidbody>();
        var hull = ship.GetComponent<Rigidbody>();
        var cap = p.GetComponent<CapsuleCollider>();
        var z = singer.GetComponent<ZNetView>().GetZDO();
        var t = Traverse.Create(p);
        var move = AccessTools.Method(typeof(Character), "UpdateMotion");
        var prev = Player.m_localPlayer;
        var old = singer.transform.position;
        long original = z.GetLong("siren.start");
        SceneManager.MoveGameObjectToScene(ship.gameObject, scene);
        SceneManager.MoveGameObjectToScene(p.gameObject, scene);
        hull.useGravity = false;
        hull.constraints = RigidbodyConstraints.FreezeAll;
        var solids = ship.GetComponentsInChildren<Collider>();
        var platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
        SceneManager.MoveGameObjectToScene(platform, scene);
        platform.transform.SetParent(ship.transform, false);
        platform.transform.localPosition = new Vector3(0, 4, 0);
        platform.transform.localScale = new Vector3(30, 1, 30);
        platform.layer = ship.gameObject.layer;
        Player.m_localPlayer = p;
        try
        {
            foreach (bool flat in new[] { true, false })
            {
                platform.SetActive(flat);
                Physics.SyncTransforms();
                Vector3 axis =
                    sea - Vector3.forward * 1.6f + (flat ? Vector3.right * 5 : Vector3.zero);
                var ray = new Ray(axis + Vector3.up * 6, Vector3.down);
                var contact = flat ? platform.GetComponent<Collider>() : null;
                float top = flat ? 4.5f : -10f;
                if (!flat)
                {
                    foreach (var col in solids)
                    {
                        if (col.isTrigger || col.attachedRigidbody != hull)
                            continue;
                        if (
                            col.Raycast(ray, out var hit, 9)
                            && hit.normal.y > .65f
                            && hit.point.y - sea.y > top
                        )
                        {
                            top = hit.point.y - sea.y;
                            contact = col;
                        }
                    }
                }
                if (!contact)
                {
                    Logger.LogError("No solid deck");
                    continue;
                }
                Logger.LogInfo(
                    "Deck "
                        + flat
                        + " surface "
                        + contact.name
                        + " height "
                        + top
                        + " cap "
                        + cap.radius
                );
                foreach (
                    var mode in new[]
                    {
                        "idle",
                        "song",
                        "cross",
                        "away",
                        "walk",
                        "repeat",
                        "edge",
                        "rail",
                        "combined",
                    }
                )
                {
                    if (flat && (mode == "combined" || mode == "edge" || mode == "rail"))
                        continue;
                    if (mode == "combined")
                        hull.constraints =
                            RigidbodyConstraints.FreezeAll & ~RigidbodyConstraints.FreezePositionX;
                    var input =
                        mode == "cross" || mode == "walk" ? Vector3.forward
                        : mode == "away" ? Vector3.left
                        : Vector3.zero;
                    z.Set(
                        "siren.start",
                        (long)(ZNet.instance.GetTimeSeconds() * 1000)
                            - (mode == "idle" || mode == "walk" ? 5000 : 0)
                    );
                    var start = axis + Vector3.up * (top + cap.height * .5f - cap.center.y + .005f);
                    if (mode == "edge")
                        start += Vector3.right * .86f + Vector3.up * .11f;
                    rb.position = start;
                    p.transform.position = start;
                    rb.linearVelocity = Vector3.zero;
                    singer.transform.position =
                        axis + Vector3.right * (flat ? 11 : 10f) - Vector3.up * 1.36f;
                    t.Field("m_currentVel").SetValue(Vector3.zero);
                    t.Field("m_lastAttachBody").SetValue(null);
                    Physics.SyncTransforms();
                    z.Set("siren.state", 3);
                    z.Set("siren.ambush", true);
                    if (mode == "edge")
                    {
                        singer.transform.position =
                            axis + Vector3.right * 1.83f - Vector3.up * 1.36f;
                        var crew = Traverse
                            .Create(ship)
                            .Field("m_players")
                            .GetValue<System.Collections.Generic.List<Player>>();
                        if (!crew.Contains(p))
                            crew.Add(p);
                        z.Set("siren.state", 0);
                        z.Set("siren.yankNext", 0L);
                        Physics.SyncTransforms();
                        Logger.LogInfo(
                            "Edge started "
                                + AccessTools
                                    .Method("Siren.Siren:TrySnatch")
                                    .Invoke(
                                        singer.GetComponent("Siren"),
                                        new object[]
                                        {
                                            z,
                                            ship,
                                            (long)(ZNet.instance.GetTimeSeconds() * 1000),
                                        }
                                    )
                        );
                    }
                    if (mode == "rail")
                    {
                        singer.transform.position =
                            axis + Vector3.right * 1.83f - Vector3.up * 1.36f;
                        var crew = Traverse
                            .Create(ship)
                            .Field("m_players")
                            .GetValue<System.Collections.Generic.List<Player>>();
                        if (!crew.Contains(p))
                            crew.Add(p);
                        z.Set("siren.state", 0);
                        z.Set("siren.rockNext", long.MaxValue);
                        z.Set("siren.song", 0L);
                        Physics.SyncTransforms();
                        p.InNumShipVolumes = 1;
                        t.Field("m_lastGroundTouch").SetValue(0f);
                        t.Field("m_lastGroundBody").SetValue(hull);
                        t.Field("m_lastGroundCollider").SetValue(contact);
                        for (int j = 0; j < 20 && z.GetInt("siren.state") == 0; j++)
                        {
                            Physics.SyncTransforms();
                            var ok = AccessTools
                                .Method("Siren.Siren:Special")
                                .Invoke(
                                    singer.GetComponent("Siren"),
                                    new object[]
                                    {
                                        z,
                                        p,
                                        (long)(ZNet.instance.GetTimeSeconds() * 1000),
                                    }
                                );
                            Logger.LogInfo(
                                "Rail deck state "
                                    + z.GetInt("siren.state")
                                    + " position "
                                    + singer.transform.position
                                    + " aim "
                                    + ok
                            );
                            singer.transform.position +=
                                singer.GetComponent<Character>().GetMoveDir() * .12f;
                        }
                    }
                    var mid = Vector3.zero;
                    for (int i = 0; i < 200; i++)
                    {
                        t.Field("m_lastGroundTouch").SetValue(0f);
                        t.Field("m_lastGroundNormal").SetValue(Vector3.up);
                        t.Field("m_lastGroundBody").SetValue(hull);
                        t.Field("m_lastGroundCollider").SetValue(contact);
                        p.SetMoveDir(input);
                        Advance(.02);
                        if (mode == "edge" && z.GetInt("siren.state") == 8)
                            AccessTools
                                .Method("Siren.Siren:SnatchTick")
                                .Invoke(
                                    singer.GetComponent("Siren"),
                                    new object[] { z, (long)(20 * i) }
                                );
                        move.Invoke(p, new object[] { .02f });
                        if (mode == "combined")
                            AccessTools
                                .Method("Siren.Siren:FixedUpdate")
                                .Invoke(singer.GetComponent("Siren"), null);
                        world.Simulate(.02f);
                        if (i <= 49)
                            mid = rb.position - start;
                        if (!flat && rb.position.y < start.y - .55f)
                            break;
                    }
                    if (mode == "combined")
                        Logger.LogInfo("Ship movement " + (hull.position - sea).ToString("F3"));
                    Logger.LogInfo(
                        "Travel "
                            + (flat ? "flat " : "Karve ")
                            + mode
                            + " up to 1s "
                            + mid.ToString("F3")
                            + " up to 4s "
                            + (rb.position - start).ToString("F3")
                    );
                }
            }
        }
        finally
        {
            Player.m_localPlayer = prev;
            singer.transform.position = old;
            z.Set("siren.start", (long)(ZNet.instance.GetTimeSeconds() * 1000));
            net.Destroy(p.gameObject);
            net.Destroy(ship.gameObject);
            SceneManager.UnloadSceneAsync(scene);
        }
    }

    void Quit()
    {
        Application.Quit();
    }

    void Advance(double t) => ZNet.instance.SetNetTime(ZNet.instance.GetTimeSeconds() + t);

    void CheckVisibleRail(Ship ship, Vector3 contact, float side)
    {
        var type = AccessTools.TypeByName("Siren.VisibleRail");
        var locate = AccessTools.Method(type, "Locate");
        var clear = AccessTools.Method(type, "Clear");
        var shield = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shield.GetComponent<Collider>().enabled = false;
        shield.transform.SetParent(ship.transform, false);
        shield.transform.localScale = new Vector3(.06f, .6f, .6f);
        shield.transform.localPosition = contact + Vector3.right * (side * .14f);
        var profile = AccessTools.Constructor(type, new[] { typeof(Ship) })
            .Invoke(new object[] { ship });
        bool Free() => (bool)clear.Invoke(profile, new object[] { ship.transform, contact, side });
        var objects = ship.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray();
        try
        {
            if (Free())
                throw new System.Exception("A decorative shield must obstruct the palm");
            shield.SetActive(false);
            if (!Free())
                throw new System.Exception("A hidden shield must not obstruct the palm");
            foreach (var renderer in objects)
                renderer.enabled = false;
            if ((bool)locate.Invoke(profile, new object[] { contact, side, null }))
                throw new System.Exception("An invisible hull cannot support the palm");
            Logger.LogInfo("Visible rail and shield checks passed");
        }
        finally
        {
            foreach (var renderer in objects)
                renderer.enabled = true;
            Destroy(shield);
        }
    }

    void Sample()
    {
        var scene = SceneManager.CreateScene(
            "Contact",
            new CreateSceneParameters(LocalPhysicsMode.Physics3D)
        );
        var world = scene.GetPhysicsScene();
        var ship = Instantiate(
                ZNetScene.instance.GetPrefab("Karve"),
                Vector3.zero,
                Quaternion.identity
            )
            .GetComponent<Ship>();
        SceneManager.MoveGameObjectToScene(ship.gameObject, scene);
        var rb = ship.GetComponent<Rigidbody>();
        var box = ship.m_floatCollider;
        var solids = ship.GetComponentsInChildren<Collider>()
            .Where(c =>
                c.enabled
                && !c.isTrigger
                && c.attachedRigidbody == rb
                && (!(c is MeshCollider m) || m.convex)
            )
            .ToArray();
        Logger.LogInfo(
            $"box {box.size} {box.transform.position} center {box.center} mass {rb.centerOfMass} offset {ship.m_waterLevelOffset} force {ship.m_force} distance {ship.m_forceDistance} solids {solids.Length}"
        );
        Physics.SyncTransforms();
        using (var profile = new StreamWriter("profile.csv"))
        {
            for (int i = -100; i <= 220; i++)
            {
                var ray = new Ray(new Vector3(5, i * .01f, 0), Vector3.left);
                float x = 0;
                foreach (var c in solids)
                    if (c.Raycast(ray, out var hit, 5))
                        x = Mathf.Max(x, hit.point.x);
                if (x > .6f)
                    profile.WriteLine($"{i * .01f},{x}");
            }
        }
        var rigType = AccessTools.TypeByName("Siren.Rig");
        var root = new GameObject("sample");
        root.SetActive(false);
        root.AddComponent<Humanoid>();
        var rig = root.AddComponent(rigType);
        var tr = Traverse.Create(rig);

        using var packed = rigType.Assembly.GetManifestResourceStream("Siren");
        using var unpack = new System.IO.Compression.GZipStream(
            packed,
            System.IO.Compression.CompressionMode.Decompress
        );
        using var model = new MemoryStream();
        unpack.CopyTo(model);
        model.Position = 0;
        using var reader = new BinaryReader(model);
        int n = reader.ReadInt32(),
            count = reader.ReadInt32(),
            joints = reader.ReadInt32();
        reader.BaseStream.Position = 20 + 32 * n + 512 * 512 * 3 + 16 * n + 4 * count;
        Vector3 Vec() => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        var bones = new Transform[joints];
        var bind = new Matrix4x4[joints];
        for (int i = 0; i < joints; i++)
        {
            int parent = reader.ReadInt32();
            bones[i] = new GameObject().transform;
            bones[i].SetParent(parent < 0 ? root.transform : bones[parent], false);
            bones[i].localPosition = Vec();
            bind[i] = bones[i].worldToLocalMatrix;
        }
        tr.Field("bones").SetValue(bones);
        var pos = tr.Field("positions").GetValue<Vector3[][]>();
        var rot = tr.Field("poses").GetValue<Quaternion[][,]>();
        for (int k = 0; k < 4; k++)
        {
            int len = reader.ReadInt32();
            pos[k] = new Vector3[len];
            rot[k] = new Quaternion[len, joints];
            for (int i = 0; i < len; i++)
                pos[k][i] = Vec();
            for (int i = 0; i < len; i++)
            for (int j = 0; j < joints; j++)
                rot[k][i, j] = new Quaternion(
                    reader.ReadSingle(),
                    reader.ReadSingle(),
                    reader.ReadSingle(),
                    reader.ReadSingle()
                );
        }
        var steer = AccessTools.Method("Siren.Siren:BankVelocity");
        var pace = AccessTools.Method("Siren.Rules:BankPace");
        float minimumTow = 10;
        for (int angle = 0; angle < 360; angle += 15)
        {
            var axis = Vector3.forward;
            var gap = Quaternion.Euler(0, angle, 0) * axis * 1.45f;
            float travel = 0;
            Vector3 current = Vector3.zero;
            for (long ms = 0; ms < 6000; ms += 20)
            {
                var wanted = (Vector3)
                    steer.Invoke(null, new object[] { gap, axis, ms, 8f - travel, false });
                current = Vector3.MoveTowards(current, wanted, 22 * .02f);
                var towSpeed = (float)pace.Invoke(null, new object[] { ms, gap.z, 8f - travel });
                if (
                    towSpeed > 2.851f
                    || (gap.z < 0 && towSpeed > 0)
                    || gap.magnitude > 2.3f
                    || gap.magnitude < .49f
                )
                    throw new System.Exception(
                        $"Bank path {angle} degrees at {ms} ms gap={gap} tow={towSpeed}"
                    );
                travel += towSpeed * .02f;
                gap += (current - axis * towSpeed) * .02f;
            }
            if (travel < 5 || gap.z < .65f || Mathf.Abs(gap.x) > .15f)
                throw new System.Exception(
                    $"Bank path stalled angle={angle} travel={travel} gap={gap}"
                );
            minimumTow = Mathf.Min(minimumTow, travel);
        }
        Logger.LogInfo($"Bank steering simulation minimum distance {minimumTow} m");
        var shore = AccessTools.Method(rigType, "PoseShoreGrip");
        var dry = Vector3.zero;
        root.transform.position = dry;
        AccessTools.Method(rigType, "Beached").Invoke(rig, new object[] { .25f });
        var initial = bones.Select(bone => bone.position).ToArray();
        AccessTools.Method(rigType, "RememberBankPose").Invoke(rig, null);
        shore.Invoke(rig, new object[] { 0f, Quaternion.identity, Vector3.forward, 0f, 0f });
        for (int i = 0; i < joints; i++)
            if (Vector3.Distance(bones[i].position, initial[i]) > .001f)
                throw new System.Exception("Bank grab entry discontinuity");
        tr.Field("bankStart").SetValue(-1L);
        float shoreMiss = 0;
        foreach (float slope in new[] { 0f, 15f, -15f })
        foreach (var direction in new[] { Vector3.right, Vector3.back, Vector3.forward })
        {
            var face = Quaternion.LookRotation(direction);
            var feet =
                dry + direction * .92f - Vector3.up * (.85f * Mathf.Tan(slope * Mathf.Deg2Rad));
            for (int ms = 0; ms <= 6000; ms += 10)
            {
                shore.Invoke(rig, new object[] { ms * .001f, face, feet, 0f, slope });
                if (
                    bones[0].position.y - dry.y > .40f
                    || Vector3.Dot(bones[0].position - bones[9].position, direction) < .85f
                )
                    throw new System.Exception($"Upright bank pose at {ms} ms");
                if (Vector3.Dot(feet - bones[3].position, direction) < .319f)
                    throw new System.Exception($"Bank face overlapped legs at {ms} ms");
                foreach (int hand in new[] { 12, 15 })
                {
                    var grip =
                        feet
                        + face * Vector3.right * (hand == 12 ? -.16f : .16f)
                        - direction * .065f
                        + Vector3.up * .6375f;
                    var miss = Vector3.Distance(bones[hand].TransformPoint(0, -.078f, 0), grip);
                    if (!(miss < .065f))
                        throw new System.Exception(
                            $"Bank hand {hand} slope {slope} at {ms} ms missed by {miss}"
                        );
                    shoreMiss = Mathf.Max(shoreMiss, miss);
                }
            }
        }
        foreach (float range in new[] { .5f, 1.45f, 2.3f })
            for (int ms = 0; ms < 750; ms += 10)
            {
                shore.Invoke(
                    rig,
                    new object[]
                    {
                        ms * .001f,
                        Quaternion.identity,
                        Vector3.forward * range,
                        0f,
                        0f,
                    }
                );
                if (Mathf.Abs(bones[0].position.z) > .451f)
                    throw new System.Exception($"Bank hitbox drift at {range} m");
            }
        Logger.LogInfo($"Bank grip maximum deviation from leg center {shoreMiss} m");
        root.transform.position = Vector3.zero;
        var sample = AccessTools.Method(rigType, "Sample");
        var snatch = System.Enum.ToObject(sample.GetParameters()[0].ParameterType, 8);

        tr.Field("hasGrip").SetValue(true);
        float maxMiss = 0;
        foreach (var forward in new[] { Vector3.right, Vector3.left, Vector3.forward })
        foreach (float height in new[] { 1.1f, 2.4f, 3.2f })
            for (int ms = 600; ms <= 1460; ms += 20)
            {
                var center = Vector3.up * height + forward * (1.9f - (ms - 300) * .0015f);
                tr.Field("approach").SetValue(forward);
                tr.Field("gripCenter").SetValue(center);
                sample.Invoke(rig, new object[] { snatch, ms * .001f, 0L, 0L });
                foreach (int hand in new[] { 12, 15 })
                {
                    var target =
                        center
                        - forward * .10f
                        + Vector3.Cross(Vector3.up, forward) * (hand == 12 ? -.19f : .19f);
                    float miss = Vector3.Distance(bones[hand].TransformPoint(0, -.078f, 0), target);
                    if (!(miss < .005f))
                        throw new System.Exception(
                            $"Snatch hand {hand} missed at {ms} ms by {miss} m"
                        );
                    maxMiss = Mathf.Max(maxMiss, miss);
                }
            }
        Logger.LogInfo($"Snatch maximum palm error {maxMiss} m");
        tr.Field("hasGrip").SetValue(false);
        var roll = AccessTools.Method("Siren.Rules:RollTorque");
        var inverseInertia = AccessTools.Method("Siren.Siren:InverseInertia");
        rb.constraints =
            RigidbodyConstraints.FreezeRotationX
            | RigidbodyConstraints.FreezeRotationY
            | RigidbodyConstraints.FreezePositionX
            | RigidbodyConstraints.FreezePositionZ;

        Physics.SyncTransforms();
        var atlas = new byte[512 * 512 * 3];
        reader.BaseStream.Position = 20 + 32 * n;
        reader.Read(atlas, 0, atlas.Length);
        var mask = (byte[])
            AccessTools.Method(rigType, "Illuminate").Invoke(null, new object[] { atlas });
        File.WriteAllBytes("atlas.raw", atlas);
        File.WriteAllBytes("glow.raw", mask);
        object[] args = { ship, Vector3.right * 2.7f, null, null, null };
        var found = AccessTools.Method("Siren.Rail:Find").Invoke(null, args);
        Logger.LogInfo($"Rail {found} {args[2]} {args[3]}");
        if (!(bool)found)
            throw new System.Exception("No visible Karve handholds");
        CheckVisibleRail(ship, (Vector3)args[2], (float)args[4]);
        tr.Field("rail").SetValue(ship.transform);
        tr.Field("leftGrip").SetValue(args[2]);
        tr.Field("rightGrip").SetValue(args[3]);
        tr.Field("bank").SetValue(args[4]);
        object[] other = { ship, Vector3.left * 2.7f, null, null, null };
        Logger.LogInfo(
            "Opposite rail " + AccessTools.Method("Siren.Rail:Find").Invoke(null, other)
        );
        object[] aft = { ship, Vector3.back * 5.6f, null, null, null };
        var aftOK = AccessTools.Method("Siren.Rail:Find").Invoke(null, aft);
        Logger.LogInfo($"Stern {aftOK} {aft[2]} {aft[3]}");
        var draw = AccessTools.Method("Siren.Siren:Draw");
        foreach (
            var mode in new[]
            {
                Ship.Speed.Stop,
                Ship.Speed.Slow,
                Ship.Speed.Back,
                Ship.Speed.Half,
                Ship.Speed.Full,
            }
        )
        foreach (var axis in new[] { Vector3.right, Vector3.forward, Vector3.back })
        {
            var velocity =
                Vector3.forward
                * (
                    mode == Ship.Speed.Stop ? 0
                    : mode == Ship.Speed.Back ? -2
                    : 2
                );
            var push = (Vector3)
                draw.Invoke(null, new object[] { mode, Vector3.forward, axis, velocity, 1f });
            Logger.LogInfo($"Song {mode} {axis} {push}");
        }
        rb.position =
            Vector3.up
            * (
                ship.m_waterLevelOffset
                - rb.centerOfMass.y
                - .1962f * ship.m_forceDistance / ship.m_force
            );
        Physics.SyncTransforms();
        using var output = new BinaryWriter(File.Create("frames.bin"));
        for (int action = 4; action <= 7; action++)
        {
            var id = System.Enum.ToObject(sample.GetParameters()[0].ParameterType, action);

            int frames = new[] { 300, 75, 105, 100 }[action - 4];
            for (int frame = action == 4 ? -150 : 0; frame < frames; frame++)
            {
                float angle = Vector3.SignedAngle(Vector3.up, box.transform.up, Vector3.forward);
                if (frame >= 0)
                {
                    float x =
                        box.transform.TransformPoint(
                            box.center + Vector3.right * box.size.x * .5f
                        ).x + .72f;
                    if (action == 4)
                    {
                        x =
                            ship.transform.TransformPoint(
                                ((Vector3)args[2] + (Vector3)args[3]) * .5f
                            ).x + .48f;
                        root.transform.SetPositionAndRotation(
                            new Vector3(x, -1.36f, 0),
                            Quaternion.Euler(0, -90, 0)
                        );
                    }
                    else
                        root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    sample.Invoke(rig, new object[] { id, frame * .02f, 0L, 0L });
                    output.Write(angle);
                    output.Write(rb.position.x);
                    output.Write(rb.position.y);
                    output.Write(x);
                    for (int i = 0; i < joints; i++)
                    {
                        var mat =
                            root.transform.worldToLocalMatrix
                            * bones[i].localToWorldMatrix
                            * bind[i];
                        for (int a = 0; a < 3; a++)
                        for (int b = 0; b < 4; b++)
                            output.Write(mat[a, b]);
                    }
                    foreach (int i in new[] { 12, 15 })
                    {
                        Vector3 palm = bones[i].TransformPoint(0, -.078f, 0);
                        var p = palm;
                        var q = p + Vector3.up;
                        var ray = new Ray(p + ship.transform.up * .06f, -ship.transform.up);
                        foreach (var part in solids)
                            if (
                                part.Raycast(ray, out var contact, .12f)
                                && (contact.point - p).sqrMagnitude < (q - p).sqrMagnitude
                            )
                                q = contact.point;
                        foreach (var v in new[] { p, q })
                        {
                            output.Write(v.x);
                            output.Write(v.y);
                            output.Write(v.z);
                        }
                    }
                }
                if (action != 4)
                    continue;
                var center = rb.worldCenterOfMass;
                float d = center.y - ship.m_waterLevelOffset;
                if (d <= ship.m_disableLevel)
                {
                    float f = Mathf.Clamp01(Mathf.Abs(d) / ship.m_forceDistance);
                    rb.AddForceAtPosition(
                        Vector3.up * ship.m_force * f * rb.mass,
                        center,
                        ForceMode.Impulse
                    );
                    var v = rb.linearVelocity;
                    v.y -= Mathf.Clamp(v.y * Mathf.Abs(v.y) * ship.m_damping * f, -1, 1);
                    rb.linearVelocity = v;
                    rb.angularVelocity *= 1 - ship.m_angularDamping * f;
                    foreach (
                        var axis in new[]
                        {
                            box.transform.right * box.size.x * .5f,
                            box.transform.forward * box.size.z * .5f,
                        }
                    )
                    foreach (int sign in new[] { -1, 1 })
                    {
                        var point = box.transform.position + axis * sign;
                        float a = Mathf.Clamp(-point.y * .15f, -.5f, .5f);
                        rb.AddForceAtPosition(
                            Vector3.up * (a * Mathf.Abs(a) * rb.mass),
                            point,
                            ForceMode.Impulse
                        );
                    }
                }
                var handhold = ((Vector3)args[2] + (Vector3)args[3]) * .5f;
                float lever = Mathf.Abs(handhold.x - rb.centerOfMass.x);
                float inverse = (float)inverseInertia.Invoke(null, new object[] { rb, Vector3.forward });
                float torque = (float)
                    roll.Invoke(
                        null,
                        new object[] { (long)frame * 20, angle, rb.angularVelocity.z, 20f, 1f, inverse, lever }
                    );
                rb.AddTorque(Vector3.forward * torque, ForceMode.Force);
                world.Simulate(0.02f);
            }
        }
        var song = System.Enum.ToObject(sample.GetParameters()[0].ParameterType, 9);

        float error = 0;
        for (int frame = 21; frame < 182; frame++)
        {
            sample.Invoke(rig, new object[] { song, frame * .02f, 0L, 0L });
            error = Mathf.Max(
                error,
                Vector3.Distance(
                    bones[15].TransformPoint(0, -.078f, 0),
                    ship.transform.TransformPoint((Vector3)args[3])
                )
            );
        }
        Logger.LogInfo($"Rail song max gap {error:F5}");
        if (!(error <= .001f))
            throw new System.Exception("Rail anchor drift exceeded 1 mm");
        Logger.LogInfo("Contact complete");
        var sea = Vector3.up * ZoneSystem.instance.m_waterLevel;
        var testShip = Instantiate(ZNetScene.instance.GetPrefab("Karve"), sea, Quaternion.identity)
            .GetComponent<Ship>();
        var rockCheck = AccessTools.Method("Siren.Siren:CanRock");
        bool Eligible() => (bool)rockCheck.Invoke(null, new object[] { testShip });
        var body = testShip.GetComponent<Rigidbody>();
        var originalMass = body.mass;
        var originalSize = testShip.m_floatCollider.size;
        try
        {
            if (!Eligible())
                throw new System.Exception("Stock Karve rejected");
            body.mass = 2500;
            if (Eligible())
                throw new System.Exception("Heavy narrow Karve accepted");
            body.mass = 500;
            testShip.m_floatCollider.size = new Vector3(9, originalSize.y, originalSize.z);
            if (Eligible())
                throw new System.Exception("Light wide Karve accepted");
            var reach = AccessTools.Method("Siren.Rail:WithinReach");
            bool Grip(float left, float right) =>
                (bool)reach.Invoke(null, new object[] { testShip, Vector3.up * left, Vector3.up * right });
            if (!Grip(.8f, .8f) || Grip(2, .8f) || Grip(.8f, 2))
                throw new System.Exception("Both handholds must be reachable");
            Logger.LogInfo("Rock mass, beam and grip checks passed");
        }
        finally
        {
            body.mass = originalMass;
            testShip.m_floatCollider.size = originalSize;
        }
        var rider = Instantiate(
                ZNetScene.instance.GetPrefab("Player"),
                sea + Vector3.up,
                Quaternion.identity
            )
            .GetComponent<Player>();
        rider.InNumShipVolumes = 1;
        rider.transform.position = sea + Vector3.up * .25f;
        Traverse
            .Create(testShip)
            .Field("m_players")
            .GetValue<System.Collections.Generic.List<Player>>()
            .Add(rider);
        var actor = Instantiate(
            ZNetScene.instance.GetPrefab("Siren"),
            sea + Vector3.right * 2.72f - Vector3.up * 1.36f,
            Quaternion.identity
        );
        var sirenBody = actor.GetComponent<Character>();
        var brain = sirenBody.GetBaseAI();
        if (
            brain is not MonsterAI
            || brain.GetType().FullName != "Siren.SirenAI"
            || actor.GetComponents<BaseAI>().Length != 1
            || !BaseAI.Instances.Contains(brain)
            || !brain.UpdateAI(.05f)
        )
            throw new System.Exception("Siren AI is missing, duplicated or inactive");
        Logger.LogInfo("Siren native AI active");
        var drops = actor.GetComponent<CharacterDrop>().m_drops;
        if (drops.Count != 6)
            throw new System.Exception($"Expected six Siren drops, found {drops.Count}");
        foreach (
            var (name, chance) in new[]
            {
                ("AmberPearl", 1f),
                ("Bloodbag", 1f),
                ("Ruby", .25f),
                ("SilverNecklace", .40f),
                ("TrophySirenTail", .20f),
                ("SirenNecklace", .08f),
            }
        )
        {
            var item = ObjectDB.instance.GetItemPrefab(name);
            var drop = drops.Single(d => d.m_prefab.name == name);
            if (
                !item
                || item != drop.m_prefab
                || item != ZNetScene.instance.GetPrefab(name)
                || drop.m_chance != chance
            )
                throw new System.Exception("Siren drop registration " + name);
            if (!name.Contains("Siren"))
                continue;
            var data = item.GetComponent<ItemDrop>().m_itemData;
            var rewardSample = Instantiate(item, sea + Vector3.up * 10, Quaternion.identity);
            Physics.SyncTransforms();
            var rewardBox = rewardSample.GetComponentInChildren<BoxCollider>();
            var rewardMesh = rewardSample.GetComponentInChildren<MeshFilter>();
            var rewardBody = rewardSample.GetComponent<Rigidbody>();
            var rewardDrop = rewardSample.GetComponent<ItemDrop>();
            if (
                !rewardBox
                || !rewardBox.enabled
                || rewardBox.isTrigger
                || !rewardMesh
                || !rewardMesh.sharedMesh
                || !rewardMesh.GetComponent<MeshRenderer>()
                || !rewardBody
                || rewardBox.attachedRigidbody != rewardBody
                || !rewardDrop.m_autoPickup
                || !rewardDrop.CanPickup(false)
                || !rewardSample.GetComponent<ZNetView>().IsValid()
                || rewardBox.center != rewardMesh.sharedMesh.bounds.center
                || rewardBox.size
                    != Vector3.Max(rewardMesh.sharedMesh.bounds.size, Vector3.one * .06f)
                || !Physics
                    .OverlapSphere(
                        rewardBox.bounds.center,
                        .1f,
                        LayerMask.GetMask("item"),
                        QueryTriggerInteraction.Ignore
                    )
                    .Any(hit => hit.attachedRigidbody == rewardBody)
            )
                throw new System.Exception("Reward physics or pickup " + name);
            float expectedLength = name == "TrophySirenTail" ? 1.46398f : .26f;
            if (
                Mathf.Abs(
                    Mathf.Max(rewardBox.size.x, rewardBox.size.y, rewardBox.size.z) - expectedLength
                ) > .001f
            )
                throw new System.Exception("Reward size " + name);
            Logger.LogInfo($"Reward {name} pickup collider {rewardBox.bounds.size}");
            var rewardInventory = rider.GetInventory();
            if (
                !rider.Pickup(rewardSample, false, false)
                || rewardInventory.GetItem(data.m_shared.m_name)?.m_dropPrefab != item
            )
                throw new System.Exception("Reward inventory pickup " + name);
            rewardInventory.RemoveItem(data.m_shared.m_name, 1);
            if (
                data.m_dropPrefab != item
                || ObjectDB.instance.GetItemPrefab(data.m_shared) != item
                || !ItemStand.GetAttachPrefab(item)
                || drop.m_levelMultiplier
                || drop.m_amountMin != 1
                || drop.m_amountMax != 2
            )
                throw new System.Exception("Item data " + name);
            if (
                name.StartsWith("Trophy")
                && data.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Trophy
            )
                throw new System.Exception("Invalid trophy " + name);
        }
        Logger.LogInfo("Swamp loot verified");
        bool HostileToSiren(string prefabName)
        {
            var scene = ZNetScene.instance;
            var creature = Instantiate(
                scene.GetPrefab(prefabName),
                sea + Vector3.forward * 20,
                Quaternion.identity
            );
            try
            {
                return BaseAI.IsEnemy(creature.GetComponent<Character>(), sirenBody);
            }
            finally
            {
                scene.Destroy(creature);
            }
        }
        if (sirenBody.m_damageModifiers.m_lightning != HitData.DamageModifier.Weak)
            throw new System.InvalidOperationException("Unexpected Siren lightning modifier");
        if (
            sirenBody.GetFaction() != Character.Faction.Undead
            || HostileToSiren("Leech")
            || !HostileToSiren("Serpent")
        )
            throw new System.InvalidOperationException("Unexpected Siren faction relations");

        var mob = actor.GetComponent("Siren");
        var z = actor.GetComponent<ZNetView>().GetZDO();
        // A newly loaded replica has the attack ZDO but no local targeting history.
        foreach (var action in new[] { 1, 12, 13 })
        {
            z.Set("siren.state", action);
            z.Set("siren.target", rider.GetZDOID());
            if (brain.GetTargetCreature() != rider)
                throw new System.Exception($"Replica lost the victim of action {action}");
            z.Set("siren.target", ZDOID.None);
            if (brain.GetTargetCreature())
                throw new System.Exception("Replica retained a released victim");
        }
        z.Set("siren.state", 0);
        Logger.LogInfo("Replica targets passed");
        var tick = AccessTools.Method("Siren.Siren:Tick");
        Physics.SyncTransforms();
        tick.Invoke(mob, new object[] { z });
        Logger.LogInfo(
            "Approach "
                + z.GetInt("siren.state")
                + " direction "
                + actor.GetComponent<Character>().GetMoveDir()
        );
        actor.transform.position = sea + Vector3.right * 1.78f - Vector3.up * 1.36f;
        Physics.SyncTransforms();
        tick.Invoke(mob, new object[] { z });
        Logger.LogInfo("Hold " + z.GetInt("siren.state"));
        testShip.transform.position += Vector3.forward * 3;
        Physics.SyncTransforms();
        tick.Invoke(mob, new object[] { z });
        Logger.LogInfo("Released " + z.GetInt("siren.state"));
        testShip.transform.position = sea;
        actor.transform.position = sea + Vector3.back * 5.6f - Vector3.up * 1.36f;
        z.Set("siren.rockNext", 0L);
        for (int step = 0; step < 60; step++)
        {
            Physics.SyncTransforms();
            tick.Invoke(mob, new object[] { z });
            Logger.LogInfo(
                "Stern step " + actor.transform.position + " state " + z.GetInt("siren.state")
            );
            if (z.GetInt("siren.state") != 0)
                break;
            actor.transform.position += actor.GetComponent<Character>().GetMoveDir() * .18f;
        }
        if (z.GetInt("siren.state") != 4 && z.GetInt("siren.state") != 9)
            throw new System.Exception("Stern approach failed to reach the side rail");
        if (Mathf.Abs(z.GetVec3("siren.left", Vector3.zero).z) > box.size.z * .25f + .22f)
            throw new System.Exception("Stern approach targeted the raised post");
        foreach (var chair in testShip.GetComponentsInChildren<Chair>())
        foreach (var f in AccessTools.GetDeclaredFields(typeof(Chair)))
            if (f.FieldType == typeof(string))
                Logger.LogInfo($"Chair {chair.name} {f.Name} {f.GetValue(chair)}");
        var local = Player.m_localPlayer;
        Player.m_localPlayer = rider;
        try
        {
            var seat = new GameObject("Seat").transform;
            seat.SetParent(testShip.transform, false);
            seat.localPosition = Vector3.up * .25f;
            rider.AttachStart(
                seat,
                null,
                false,
                false,
                true,
                testShip
                    .GetComponentsInChildren<Chair>()
                    .First(c => c.name.StartsWith("sit_box"))
                    .m_attachAnimation,
                Vector3.zero
            );
            z.Set("siren.state", 0);
            z.Set("siren.song", 0L);
            tick.Invoke(mob, new object[] { z });
            Logger.LogInfo($"Seated song {z.GetInt("siren.state")}");
            var startMotion = AccessTools.Method("Siren.Motion:Start");
            Advance(1);
            void Pull() =>
                startMotion.Invoke(
                    null,
                    new object[] { rider, .02f, testShip.GetComponent<Rigidbody>() }
                );
            Pull();
            Logger.LogInfo("Song seat attached " + rider.IsAttached());
            rider.AttachStop();
            rider.AttachStart(
                seat,
                null,
                false,
                false,
                true,
                testShip
                    .GetComponentsInChildren<Chair>()
                    .First(c => c.name == "mast")
                    .m_attachAnimation,
                Vector3.zero
            );
            Pull();
            Logger.LogInfo("Song grip attached " + rider.IsAttached());
            var unseat = AccessTools.Method("Siren.Siren:Unseat");
            void Shake(long ms, float roll) =>
                unseat.Invoke(mob, new object[] { testShip, ms, roll });
            Shake(500, 18);
            Logger.LogInfo("Early grip attached " + rider.IsAttached());
            Shake(1500, -18);
            Logger.LogInfo("Late grip attached " + rider.IsAttached());
            rider.AttachStop();
            var controls = testShip
                .GetComponentsInChildren<MonoBehaviour>()
                .OfType<IDoodadController>()
                .First();
            rider.StartDoodadControl(controls);
            Pull();
            Logger.LogInfo("Song helm " + (rider.GetControlledShip() == testShip));
            if (rider.GetControlledShip() != testShip)
                throw new System.Exception("Song detached the helmsman");
            Shake(550, 15);
            Logger.LogInfo("Rock helm " + (rider.GetControlledShip() == testShip));
            if (rider.GetControlledShip() == testShip)
                throw new System.Exception("Rock did not detach the helmsman");
        }
        finally
        {
            Player.m_localPlayer = local;
        }
        z.Set("siren.state", 3);
        z.Set("siren.ambush", true);
        DeckTest(actor, sea);
        var crew = Traverse
            .Create(testShip)
            .Field("m_players")
            .GetValue<System.Collections.Generic.List<Player>>();
        crew.Clear();
        rider.InNumShipVolumes = 0;
        Vector3 deep = sea;
        var depth = AccessTools.Method("Siren.WaterHabitat:Depth");
        for (int k = 1; k < 500; k++)
        {
            deep = sea + Vector3.forward * (k * 23);
            if (
                (float)depth.Invoke(null, new object[] { deep }) > 9
                && (float)depth.Invoke(null, new object[] { deep + Vector3.right }) > 9
            )
                break;
        }
        z.Set("siren.ambush", false);
        z.Set("siren.state", 0);
        rider.transform.position = deep + Vector3.right - Vector3.up * 5;
        actor.transform.position = deep - Vector3.up * 5.55f;
        void Think(double seconds)
        {
            Advance(seconds);
            Physics.SyncTransforms();
            tick.Invoke(mob, new object[] { z });
            Logger.LogInfo(
                $"Duel {z.GetInt("siren.state")} depth {actor.GetComponent<Character>().m_swimDepth} spent {z.GetBool("siren.spent")}"
            );
        }
        Think(.1);
        Think(4.05);
        Think(1);
        Think(.5);
        Think(.6);
        Think(.75);
        Think(3.1);
        rider.transform.position = deep + Vector3.forward * 90;
        z.Set("siren.state", 0);
        tick.Invoke(mob, new object[] { z });
        Advance(45);
        tick.Invoke(mob, new object[] { z });
        Logger.LogInfo("Loaded after 45s " + actor.GetComponent<ZNetView>().IsValid());
        if (!actor.GetComponent<ZNetView>().IsValid())
            throw new System.Exception("Siren lost its network view");
        rider.transform.position = actor.transform.position + Vector3.right * 4;
        CheckCombat(actor, rider, z, mob);
        var find = AccessTools.Method("Siren.CoastSearch:Find");
        var coastArgs = new object[] { sea, Vector3.zero };
        var timer = System.Diagnostics.Stopwatch.StartNew();
        find.Invoke(null, coastArgs);
        timer.Stop();
        Logger.LogInfo($"Coast search cold sample {timer.Elapsed.TotalMilliseconds:F3} ms");
        var vis = rider.GetComponent<VisEquipment>();
        var updateVisuals = AccessTools.Method(typeof(VisEquipment), "UpdateEquipmentVisuals");
        var wornItems = Traverse.Create(vis).Field("m_trinketItemInstances");
        var necklace = ObjectDB
            .instance.GetItemPrefab("SirenNecklace")
            .GetComponent<ItemDrop>()
            .m_itemData;
        var effects = rider.GetSEMan();
        var effect = necklace.m_shared.m_equipStatusEffect;
        if (
            !effect
            || necklace.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Trinket
            || ObjectDB.instance.GetStatusEffect(effect.NameHash()) != effect
            || ObjectDB
                .instance.GetItemPrefab("SilverNecklace")
                .GetComponent<ItemDrop>()
                .m_itemData.m_shared.m_equipStatusEffect
        )
            throw new System.Exception("Invalid necklace");
        var swim = AccessTools.Field(typeof(Character), "m_swimTimer");
        swim.SetValue(rider, 999f);
        var equipped = necklace.Clone();
        if (!rider.GetInventory().AddItem(equipped) || !rider.EquipItem(equipped, false))
            throw new System.Exception("Cannot equip necklace");
        updateVisuals.Invoke(vis, null);
        var worn = wornItems.GetValue<System.Collections.Generic.List<GameObject>>()?.Single();
        if (
            !worn
            || !worn.activeInHierarchy
            || worn.transform.parent.name != "Spine2"
            || worn.GetComponentInChildren<Collider>()
            || !worn.GetComponent<MeshRenderer>()
            || !worn.GetComponent<MeshFilter>().sharedMesh
        )
            throw new System.Exception("Missing equipped necklace visual");
        var fitSize = worn.GetComponent<MeshRenderer>().bounds.size;
        Logger.LogInfo(
            $"Necklace fit size={fitSize} scale={worn.transform.lossyScale} position={rider.transform.InverseTransformPoint(worn.GetComponent<MeshRenderer>().bounds.center)}"
        );
        if (fitSize.x < .20f || fitSize.x > .31f)
            throw new System.Exception("Necklace model scale");
        var wet =
            effects.GetStatusEffect(SEMan.s_statusEffectWet)
            ?? effects.AddStatusEffect(SEMan.s_statusEffectWet);
        wet.ResetTime();
        var boon = effects.GetStatusEffect(effect.NameHash());
        if (!boon)
            throw new System.Exception("Missing equipped effect");
        boon.UpdateStatusEffect(1);
        float speed = 5;
        boon.ModifySpeed(5, ref speed, rider, Vector3.forward);
        if (speed != 5)
            throw new System.Exception("Necklace changed walking speed");
        swim.SetValue(rider, 0f);
        boon.ModifySpeed(5, ref speed, rider, Vector3.forward);
        if (Mathf.Abs(wet.GetDuration() - 1) > .001f || Mathf.Abs(speed - 5) > .001f)
            throw new System.Exception("Necklace effect failed");
        var wind = necklace.m_shared.m_fullAdrenalineSE;
        if (!wind || ObjectDB.instance.GetStatusEffect(wind.NameHash()) != wind)
            throw new System.Exception("Second Wind registration");
        var staminaField = AccessTools.Field(typeof(Player), "m_stamina");
        AccessTools.Method(typeof(Player), "UpdateModifiers").Invoke(rider, null);
        if (rider.GetMaxAdrenaline() <= 0 || !equipped.m_equipped)
            throw new System.Exception("Trinket did not unlock adrenaline");
        var oldStamina = rider.GetStamina();
        staminaField.SetValue(rider, 0f);
        rider.AddAdrenaline(10000f);
        if (rider.GetAdrenaline() != 0 || rider.GetStamina() != 35f)
            throw new System.Exception(
                $"Wet Second Wind effect={effects.HaveStatusEffect(wind.NameHash())} stamina={rider.GetStamina()} adrenaline={rider.GetAdrenaline()}"
            );
        effects.RemoveStatusEffect(wind.NameHash());
        effects.RemoveStatusEffect(SEMan.s_statusEffectWet);
        staminaField.SetValue(rider, 0f);
        rider.AddAdrenaline(10000f);
        if (rider.GetAdrenaline() != 0 || rider.GetStamina() != 0f)
            throw new System.Exception("Dry Second Wind");
        staminaField.SetValue(rider, oldStamina);
        rider.UnequipItem(equipped, false);
        updateVisuals.Invoke(vis, null);
        if (wornItems.GetValue<System.Collections.Generic.List<GameObject>>()?.Count > 0)
            throw new System.Exception("Unequip left necklace visual");
        if (effects.HaveStatusEffect(effect.NameHash()))
            throw new System.Exception("Unequip left active effect");
        Logger.LogInfo("Necklace effect verified");

        // Compare native push over fixed steps with no steering or waves.
        var decay = AccessTools.Method(typeof(Character), "UpdatePushback");
        var apply = AccessTools.Method(typeof(Character), "AddPushbackForce");
        var pushField = AccessTools.Field(typeof(Character), "m_pushForce");
        float Measure(float force)
        {
            pushField.SetValue(rider, Vector3.zero);
            rider.ApplyPushback(Vector3.right, force);
            Vector3 vel = Vector3.zero;
            float distance = 0;
            for (int step = 0; step < 50; step++)
            {
                decay.Invoke(rider, new object[] { .02f });
                var args = new object[]
                {
                    Vector3.Lerp(vel, Vector3.zero, rider.m_swimAcceleration),
                };
                apply.Invoke(rider, args);
                vel = (Vector3)args[0];
                distance += vel.x * .02f;
            }
            return distance;
        }
        float low = Measure(12),
            high = Measure(36);
        Logger.LogInfo($"Native swim push 1s 12={low:F3} 24={Measure(24):F3} 36={high:F3}");
        if (!(high > low))
            throw new System.Exception("Stronger tail impulse had no effect");
        swim.SetValue(rider, 999f);
        var buckler = ObjectDB.instance.GetItemPrefab("ShieldBronzeBuckler");
        var shield = buckler.GetComponent<ItemDrop>().m_itemData.Clone();
        shield.m_dropPrefab = buckler;
        if (!rider.GetInventory().AddItem(shield) || !rider.EquipItem(shield, false))
            throw new System.Exception("Cannot equip buckler");
        var sailor = Traverse.Create(rider);
        sailor.Field("m_stamina").SetValue(100f);
        sailor.Field("m_blocking").SetValue(true);
        var guard = AccessTools.Method("Siren.Siren:GuardSnatch");
        long attempt = (long)(ZNet.instance.GetTimeSeconds() * 1000) - 610;
        bool Defend(float age, Vector3 facing)
        {
            rider.transform.forward = facing;
            sailor.Field("m_blockTimer").SetValue(age);
            z.Set("siren.state", 8);
            z.Set("siren.start", ++attempt);
            z.Set("siren.snatchOut", testShip.transform.InverseTransformDirection(Vector3.right));
            return (bool)guard.Invoke(mob, new object[] { rider, z, attempt, testShip });
        }
        if (Defend(.1f, Vector3.left))
            throw new System.Exception("Blocked a grip from behind");
        sailor.Field("m_stamina").SetValue(0f);
        if (Defend(.5f, Vector3.right))
            throw new System.Exception("Exhausted guard stopped a grip");
        sailor.Field("m_stamina").SetValue(100f);
        if (!Defend(.5f, Vector3.right) || z.GetInt("siren.state") != 8)
            throw new System.Exception("Ordinary block must stop the grip without stunning");
        float remaining = rider.GetStamina();
        float durability = shield.m_durability;
        if (
            !(bool)guard.Invoke(mob, new object[] { rider, z, attempt, testShip })
            || remaining != rider.GetStamina()
            || durability != shield.m_durability
        )
            throw new System.Exception("Repeated grip contact charged the defender twice");
        Logger.LogInfo("Ordinary grip block, exhaustion and direction verified");
        if (!Defend(.1f, Vector3.right) || z.GetInt("siren.state") != 10)
            throw new System.Exception(
                $"Snatch parry failed blocking={rider.IsBlocking()} state={z.GetInt("siren.state")}"
            );
        Logger.LogInfo("Snatch parry verified");
        rider.InNumShipVolumes = 0;
        actor.transform.position = deep + Vector3.up * 3f;
        rider.transform.position = actor.transform.position + Vector3.left * 3f;
        sailor.Field("m_lastGroundBody").SetValue(null);
        rider.transform.forward = Vector3.right;
        sailor.Field("m_blockTimer").SetValue(.1f);
        long netStart = (long)(ZNet.instance.GetTimeSeconds() * 1000) - 1120;
        z.Set("siren.start", netStart);
        z.Set("siren.state", 12);
        z.Set("siren.target", rider.GetZDOID());
        z.Set("siren.caught", false);
        Physics.SyncTransforms();
        z.Set("siren.aim", rider.GetCenterPoint());
        z.Set("siren.origin", actor.transform.position + Vector3.up * 1.5f);
        Physics.SyncTransforms();
        var checkNet = AccessTools.Method("Siren.Siren:CheckNetGuard");
        var result = rider.GetComponent<ZNetView>().GetZDO();
        sailor.Field("m_blockTimer").SetValue(.5f);
        checkNet.Invoke(mob, new object[] { rider, z });
        if (result.GetBool("siren.netGuard") || result.GetLong("siren.escape") != netStart)
            throw new System.Exception("Ordinary net block must escape without stunning");
        Logger.LogInfo("Ordinary net block verified");
        sailor.Field("m_blockTimer").SetValue(.1f);
        z.Set("siren.start", ++netStart);
        checkNet.Invoke(mob, new object[] { rider, z });
        if (!result.GetBool("siren.netGuard") || result.GetLong("siren.escape") != netStart)
            throw new System.Exception(
                $"Net parry failed blocking={rider.IsBlocking()} standing={rider.GetStandingOnShip()} attached={rider.IsAttached()} blocked={AccessTools.Method("Siren.Siren:NetBlocked").Invoke(mob, new object[] { z, rider })} age={AccessTools.Method("Siren.Siren:Age").Invoke(null, new object[] { z })}"
            );
        Logger.LogInfo("Net parry verified");
        var duration = AccessTools.Method("Siren.Siren:TowDuration");
        long Duration() => (long)duration.Invoke(null, new object[] { z });
        if (Duration() != 4500)
            throw new System.Exception("Net duration changed");
        z.Set("siren.state", 13);
        z.Set("siren.bankHaul", false);
        if (Duration() != 3000)
            throw new System.Exception("Water haul duration changed");
        z.Set("siren.bankHaul", true);
        z.Set("siren.bankDuration", 5600L);
        if (Duration() != 5600)
            throw new System.Exception("Bank duration ignored");
        z.Set("siren.swimTow", 5160L);
        if (Duration() != 9160)
            throw new System.Exception("Swimming tow lost its extension");
        var swimDrive = (Vector3)
            AccessTools
                .Method("Siren.Siren:TowVelocity")
                .Invoke(
                    null,
                    new object[] { z, Vector3.forward * .9f, Vector3.forward, 7100L, 4f }
                );
        if (Mathf.Abs(swimDrive.z - 2.5f) > .001f)
            throw new System.Exception("Late swimming tow lost thrust");
        z.Set("siren.swimTow", -1L);
        z.Set("siren.bankDuration", 6000L);
        Traverse.Create(mob).Field("progressAge").SetValue(5100L);
        AccessTools
            .Method("Siren.Siren:ExtendShoreTow")
            .Invoke(mob, new object[] { z, 5340L, 2.09f });
        if (Duration() <= 7500 || Duration() > 10000)
            throw new System.Exception("Lost shore extension");
        z.Set("siren.swimTow", 7200L);
        if (Duration() != 10000)
            throw new System.Exception("Late swimming exceeded shared budget");
        z.Set("siren.swimTow", -1L);
        z.Set("siren.bankDuration", 60000L);
        if (Duration() != 10000)
            throw new System.Exception("Unbounded bank duration");
        z.Set("siren.bankHaul", false);
        actor.transform.position = Vector3.up * 1000;
        Physics.SyncTransforms();
        var strandedBody = actor.GetComponent<Rigidbody>();
        strandedBody.isKinematic = false;
        z.Set("siren.state", 11);
        z.Set("siren.start", (long)(ZNet.instance.GetTimeSeconds() * 1000) - 250);
        var drive = AccessTools.Method("Siren.Siren:DriveToWater");
        AccessTools.Method("Siren.Siren:Flounder").Invoke(mob, new object[] { z, false });
        float dtKick = Time.fixedDeltaTime;
        var impulse = strandedBody.GetAccumulatedForce(dtKick);
        strandedBody.linearVelocity = -impulse * (dtKick / strandedBody.mass);
        drive.Invoke(mob, new object[] { z });
        var during = strandedBody.GetAccumulatedForce(dtKick);
        var delta = during - impulse;
        if (delta.magnitude < .01f || Mathf.Abs(delta.y) > .001f)
            throw new System.Exception($"Missing or vertical shore thrust {delta}");
        z.Set("siren.start", (long)(ZNet.instance.GetTimeSeconds() * 1000) - 900);
        Traverse.Create(mob).Field("shoreKickCast").SetValue(z.GetLong("siren.start"));
        drive.Invoke(mob, new object[] { z });
        if (strandedBody.GetAccumulatedForce(dtKick) != during)
            throw new System.Exception("Shore thrust outside kick");
        var shoreState = Traverse.Create(mob);
        var originalGoal = shoreState.Field("waterGoal").GetValue<Vector3>();
        var initialDir = shoreState.Field("flopDir").GetValue<Vector3>();
        for (int kickIndex = 1; kickIndex <= 2; kickIndex++)
        {
            long cast = (long)(ZNet.instance.GetTimeSeconds() * 1000) - 2900 * kickIndex - 250;
            z.Set("siren.start", cast);
            shoreState.Field("shoreKickCast").SetValue(cast);
            AccessTools.Method("Siren.Siren:Flounder").Invoke(mob, new object[] { z, false });
            if (shoreState.Field("waterGoal").GetValue<Vector3>() != originalGoal)
                throw new System.Exception("Shore waypoint lost before detour");
        }
        var detour = shoreState.Field("flopDir").GetValue<Vector3>();
        if (detour.sqrMagnitude < .9f || Vector3.Dot(detour, initialDir) > .8f)
            throw new System.Exception($"Failed to detour {initialDir} -> {detour}");
        var testRig =
            actor.GetComponent(AccessTools.TypeByName("Siren.Rig"))
            ?? actor.AddComponent(AccessTools.TypeByName("Siren.Rig"));
        var pose = Traverse.Create(testRig);
        var spine = new GameObject("TestSpine").transform;
        spine.SetParent(actor.transform, false);
        pose.Field("captive").SetValue(rider);
        pose.Field("heldSpine").SetValue(spine);
        AccessTools
            .Method("Siren.Rig:BracePlayer")
            .Invoke(testRig, new object[] { .43f, Vector3.forward, 1f });
        if (Quaternion.Angle(spine.localRotation, Quaternion.identity) < 5f)
            throw new System.Exception("Player did not brace");
        AccessTools.Method("Siren.Rig:RestoreBrace").Invoke(testRig, null);
        if (spine.localRotation != Quaternion.identity)
            throw new System.Exception("Brace persisted");
        Logger.LogInfo(
            "Tow durations, swim thrust, shore detour and player pose recovery verified"
        );
        Logger.LogInfo("Dive tests complete");
    }
}
