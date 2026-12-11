using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor utility for the Boss2 hand-off.
//
// 1. Bake Rig To Scene        : freezes the runtime leg rig + proportion refit into the scene.
// 2. Clean Duplicate Legs     : repairs an accidentally saved second pair of legs.
// 3. Export Clips And Animator: samples the existing Boss2Rig poses into a few core
//                               keyframes per clip and builds a controller.
public static class Boss2AnimationExporter
{
    const string BakeMenu = "Tools/Boss2/1. Bake Rig To Scene";
    const string CleanMenu = "Tools/Boss2/2. Clean Duplicate Legs";
    const string ExportMenu = "Tools/Boss2/3. Export Clips And Animator";

    const string ClipFolder = "Assets/Animations/Boss2";
    const string IdlePath = ClipFolder + "/Boss2_Idle.anim";
    const string A1Path = ClipFolder + "/Boss2_A1.anim";
    const string A2Path = ClipFolder + "/Boss2_A2.anim";
    const string HeavyPath = ClipFolder + "/Boss2_Heavy.anim";
    const string ControllerPath = ClipFolder + "/Boss2.controller";

    // ---------------------------------------------------------------------
    // 1. Bake
    // ---------------------------------------------------------------------

    [MenuItem(BakeMenu)]
    static void BakeRigToScene()
    {
        var rig = GetSelectedRig();
        if (!rig) return;
        if (BlockedInPlayMode()) return;

        if (!rig.body)
        {
            EditorUtility.DisplayDialog("Bake Boss2 Rig",
                "Boss2Rig.body is not assigned. Assign the Body transform in the Inspector " +
                "or run the bake once in Play Mode first.", "OK");
            return;
        }

        bool alreadyHasLegs = rig.rigBakedInScene ||
                              CollectDirectChildren(rig.body, "Hip L").Count > 0 ||
                              CollectDirectChildren(rig.body, "Hip R").Count > 0;

        if (alreadyHasLegs)
        {
            bool repair = EditorUtility.DisplayDialog("Bake Boss2 Rig",
                "This rig already has legs (or is already marked as baked).\n\n" +
                "Repair it now? This removes duplicate Hip L/R pairs and sets " +
                "rigBakedInScene = true. It does not rescale the body again.",
                "Repair", "Cancel");
            if (repair) RepairBakedRig(rig);
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(rig.gameObject, "Bake Boss2 Rig");

        // Bake exactly what Awake() would have done at runtime.
        rig.RefitProportions();
        rig.BuildLegs();

        var hipL = rig.body.Find("Hip L");
        var hipR = rig.body.Find("Hip R");
        if (!hipL || !hipR)
        {
            EditorUtility.DisplayDialog("Bake Boss2 Rig",
                "Leg creation failed: Hip L or Hip R was not created.\n" +
                "Check that Boss2Rig.body is assigned to the Body transform.", "OK");
            return;
        }

        // Set the flag before anything else can fail, and record it for Undo.
        Undo.RecordObject(rig, "Bake Boss2 Rig");
        rig.rigBakedInScene = true;

        Undo.RegisterCreatedObjectUndo(hipL.gameObject, "Bake Boss2 Rig");
        Undo.RegisterCreatedObjectUndo(hipR.gameObject, "Bake Boss2 Rig");

        EditorUtility.SetDirty(rig);
        EditorSceneManager.MarkSceneDirty(rig.gameObject.scene);

        Selection.activeGameObject = rig.gameObject;
        Debug.Log("Boss2 rig baked into the scene. rigBakedInScene = true. " +
                  "Legs are now visible in Edit Mode. Save the scene (Ctrl+S).", rig);

        EditorUtility.DisplayDialog("Bake Boss2 Rig",
            "Bake complete: proportions refit, legs created and grounded, " +
            "rigBakedInScene = true.\n\nSave the scene now (Ctrl+S) before entering Play Mode.",
            "OK");
    }

    // ---------------------------------------------------------------------
    // 2. Clean duplicate legs
    // ---------------------------------------------------------------------

    [MenuItem(CleanMenu)]
    static void CleanDuplicateLegs()
    {
        var rig = GetSelectedRig();
        if (!rig) return;
        if (BlockedInPlayMode()) return;
        RepairBakedRig(rig);
    }

    // Keeps the first Hip L / Hip R pair and deletes extra pairs, which is what
    // happens when an old Play session saved a second runtime-built pair into
    // the scene. Also forces rigBakedInScene on.
    static void RepairBakedRig(Boss2Rig rig)
    {
        if (!rig.body)
        {
            EditorUtility.DisplayDialog("Boss2 Rig",
                "Boss2Rig.body is not assigned, so the leg hierarchy cannot be inspected.", "OK");
            return;
        }

        var hipsL = CollectDirectChildren(rig.body, "Hip L");
        var hipsR = CollectDirectChildren(rig.body, "Hip R");

        if (hipsL.Count == 0 || hipsR.Count == 0)
        {
            EditorUtility.DisplayDialog("Boss2 Rig",
                "No complete baked leg pair was found under Body.\n\n" +
                "Delete any leftover Hip L/R nodes, then use Tools > Boss2 > 1. Bake Rig To Scene.",
                "OK");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(rig.gameObject, "Clean Boss2 Legs");

        int removed = 0;
        for (int i = 1; i < hipsL.Count; i++)
        {
            Undo.DestroyObjectImmediate(hipsL[i].gameObject);
            removed++;
        }
        for (int i = 1; i < hipsR.Count; i++)
        {
            Undo.DestroyObjectImmediate(hipsR[i].gameObject);
            removed++;
        }

        Undo.RecordObject(rig, "Clean Boss2 Legs");
        rig.rigBakedInScene = true;
        EditorUtility.SetDirty(rig);
        EditorSceneManager.MarkSceneDirty(rig.gameObject.scene);

        Selection.activeGameObject = rig.gameObject;
        string message = string.Format(
            "Kept the first Hip L / Hip R pair and removed {0} duplicate hip root(s).\n\n" +
            "rigBakedInScene = true. Save the scene (Ctrl+S) before entering Play Mode.",
            removed);
        Debug.Log(message, rig);
        EditorUtility.DisplayDialog("Clean Boss2 Legs", message, "OK");
    }

    // ---------------------------------------------------------------------
    // 3. Export clips + AnimatorController
    // ---------------------------------------------------------------------

    [MenuItem(ExportMenu)]
    static void ExportClipsAndAnimator()
    {
        var rig = GetSelectedRig();
        if (!rig) return;
        if (BlockedInPlayMode()) return;

        if (!rig.body)
        {
            EditorUtility.DisplayDialog("Export Boss2 Clips",
                "Boss2Rig.body is not assigned, so the poses cannot be exported.", "OK");
            return;
        }

        bool overwrite = AssetDatabase.LoadAssetAtPath<AnimationClip>(IdlePath) ||
                         AssetDatabase.LoadAssetAtPath<AnimationClip>(A1Path) ||
                         AssetDatabase.LoadAssetAtPath<AnimationClip>(A2Path) ||
                         AssetDatabase.LoadAssetAtPath<AnimationClip>(HeavyPath) ||
                         AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);

        if (overwrite &&
            !EditorUtility.DisplayDialog("Export Boss2 Clips",
                "Existing Boss2 clips and/or the controller will be overwritten.\n\n" +
                "Continue?", "Overwrite", "Cancel"))
            return;

        try
        {
            EnsureFolder(ClipFolder);

            var refs = new RigRefs(rig);
            if (!refs.hasLegs)
            {
                Debug.LogWarning("Boss2AnimationExporter: no baked leg hierarchy was found. " +
                                 "Leg curves are skipped; bake the rig first for full clips.", rig);
            }

            // Read the existing pose definitions once through reflection. The
            // runtime script is not modified.
            PoseData stance = PoseData.Read(rig, "StancePose");
            PoseData a1Windup = PoseData.Read(rig, "ProbeWindupPose");
            PoseData a1Overshoot = PoseData.Read(rig, "ProbeSlashOvershootPose");
            PoseData a2Windup = PoseData.Read(rig, "ProbeA2WindupPose");
            PoseData a2Overshoot = PoseData.Read(rig, "ProbeA2SlashOvershootPose");
            PoseData heavyWindup = PoseData.Read(rig, "HeavyWindupPose");
            PoseData heavySlam = PoseData.Read(rig, "HeavySlamPose");
            PoseData heavyOvershoot = PoseData.Read(rig, "HeavySlashOvershootPose");

            // Default timings, taken from the Boss2 component when present.
            var boss = rig.GetComponent<Boss2>();
            float a1W = boss ? boss.probeWindup : 0.55f;
            float a1A = boss ? boss.probeActive : 0.14f;
            float a1R = boss ? boss.probeRecover : 0.38f;
            float a2W = boss ? boss.probeA2Windup : 0.30f;
            float a2A = boss ? boss.probeA2Active : 0.14f;
            float a2R = boss ? boss.probeA2Recover : 0.55f;
            float hW = boss ? boss.heavyWindup : 1.15f;
            float hA = boss ? boss.heavyActive : 0.20f;
            float hI = boss ? boss.heavyImpact : 0.35f;
            float hR = boss ? boss.heavyRecover : 0.85f;

            // Idle: one breathing period, sampled at breath zero/extreme/zero/extreme/zero.
            // Both sine terms are exported at the same frequency so Loop Time has no seam.
            float idleLength = 2f * Mathf.PI / 2.6f;
            var idleSamples = new List<ClipSample>();
            for (int i = 0; i < 5; i++)
            {
                float f = i / 4f;
                float t = idleLength * f;
                idleSamples.Add(new ClipSample(t, IdlePose(stance, t)));
            }

            // A1: stance -> full coil -> mid swing -> overshoot -> stance.
            var a1Samples = new List<ClipSample>
            {
                new ClipSample(0f, stance),
                new ClipSample(a1W, a1Windup),
                new ClipSample(a1W + a1A * 0.5f, PoseData.Blend(a1Windup, a1Overshoot, 0.5f)),
                new ClipSample(a1W + a1A, a1Overshoot),
                new ClipSample(a1W + a1A + a1R, stance)
            };

            // A2: same shape, different authored poses.
            var a2Samples = new List<ClipSample>
            {
                new ClipSample(0f, stance),
                new ClipSample(a2W, a2Windup),
                new ClipSample(a2W + a2A * 0.5f, PoseData.Blend(a2Windup, a2Overshoot, 0.5f)),
                new ClipSample(a2W + a2A, a2Overshoot),
                new ClipSample(a2W + a2A + a2R, stance)
            };

            // Heavy: deep windup -> mid chop -> overshoot -> impact sink -> stance.
            PoseData heavyImpact = HeavyImpactPose(heavySlam);
            var heavySamples = new List<ClipSample>
            {
                new ClipSample(0f, stance),
                new ClipSample(hW, heavyWindup),
                new ClipSample(hW + hA * 0.5f, PoseData.Blend(heavyWindup, heavyOvershoot, 0.5f)),
                new ClipSample(hW + hA, heavyOvershoot),
                new ClipSample(hW + hA + hI, heavyImpact),
                new ClipSample(hW + hA + hI + hR, stance)
            };

            AnimationClip idleClip = GetOrCreateClip(IdlePath, "Boss2_Idle", true);
            AnimationClip a1Clip = GetOrCreateClip(A1Path, "Boss2_A1", false);
            AnimationClip a2Clip = GetOrCreateClip(A2Path, "Boss2_A2", false);
            AnimationClip heavyClip = GetOrCreateClip(HeavyPath, "Boss2_Heavy", false);

            BuildClip(idleClip, idleSamples, refs);
            BuildClip(a1Clip, a1Samples, refs);
            BuildClip(a2Clip, a2Samples, refs);
            BuildClip(heavyClip, heavySamples, refs);

            EditorUtility.SetDirty(idleClip);
            EditorUtility.SetDirty(a1Clip);
            EditorUtility.SetDirty(a2Clip);
            EditorUtility.SetDirty(heavyClip);

            AnimatorController controller = GetOrCreateController();
            BuildController(controller, idleClip, a1Clip, a2Clip, heavyClip);

            // Attach the Animator to the selected Boss2 root.
            var animator = rig.GetComponent<Animator>();
            if (!animator)
                animator = Undo.AddComponent<Animator>(rig.gameObject);

            Undo.RecordObject(animator, "Assign Boss2 Controller");
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            EditorUtility.SetDirty(animator);
            EditorSceneManager.MarkSceneDirty(rig.gameObject.scene);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeGameObject = rig.gameObject;

            Debug.Log("Boss2 clips exported to " + ClipFolder + " and controller assigned. " +
                      "States: Idle, A1, A2, Heavy (default Idle).", rig);

            EditorUtility.DisplayDialog("Export Boss2 Clips",
                "Exported 4 clips and Boss2.controller.\n\n" +
                "Animator attached to the selected Boss2 and assigned the controller.\n" +
                "Default state: Idle.\n\n" +
                "Save the scene (Ctrl+S).", "OK");
        }
        catch (Exception e)
        {
            Debug.LogException(e, rig);
            EditorUtility.DisplayDialog("Export Boss2 Clips",
                "Export failed:\n\n" + e.Message + "\n\nSee the Console for the full stack trace.", "OK");
        }
    }

    static AnimationClip GetOrCreateClip(string path, string clipName, bool loop)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (!clip)
        {
            clip = new AnimationClip { name = clipName };
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.ClearCurves();
        clip.name = clipName;
        clip.frameRate = 60f;
        clip.legacy = false;
        clip.wrapMode = loop ? WrapMode.Loop : WrapMode.Clamp;

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        settings.loopBlend = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        return clip;
    }

    static AnimatorController GetOrCreateController()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (!controller)
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        else
        {
            // Rebuild from scratch so re-export never duplicates states. The user
            // has not authored transitions yet at this stage.
            if (controller.layers == null || controller.layers.Length == 0)
                controller.AddLayer("Base Layer");

            var sm0 = controller.layers[0].stateMachine;
            var oldStates = sm0.states;
            for (int i = oldStates.Length - 1; i >= 0; i--)
                if (oldStates[i].state)
                    UnityEngine.Object.DestroyImmediate(oldStates[i].state, true);

            var oldMachines = sm0.stateMachines;
            for (int i = oldMachines.Length - 1; i >= 0; i--)
                if (oldMachines[i].stateMachine)
                    UnityEngine.Object.DestroyImmediate(oldMachines[i].stateMachine, true);

            sm0.defaultState = null;
            sm0.anyStateTransitions = new AnimatorStateTransition[0];
            sm0.entryTransitions = new AnimatorTransition[0];
        }

        if (controller.layers == null || controller.layers.Length == 0)
            controller.AddLayer("Base Layer");

        return controller;
    }

    static void BuildController(AnimatorController controller,
                                AnimationClip idle, AnimationClip a1,
                                AnimationClip a2, AnimationClip heavy)
    {
        var sm = controller.layers[0].stateMachine;

        var idleState = sm.AddState("Idle", new Vector3(250f, 120f));
        idleState.motion = idle;

        var a1State = sm.AddState("A1", new Vector3(450f, 40f));
        a1State.motion = a1;

        var a2State = sm.AddState("A2", new Vector3(450f, 150f));
        a2State.motion = a2;

        var heavyState = sm.AddState("Heavy", new Vector3(450f, 260f));
        heavyState.motion = heavy;

        sm.defaultState = idleState;
        EditorUtility.SetDirty(controller);
    }

    // ---------------------------------------------------------------------
    // Clip baking: pose a few keyframes, then let Unity interpolate.
    // ---------------------------------------------------------------------

    static void BuildClip(AnimationClip clip, List<ClipSample> samples, RigRefs refs)
    {
        var baked = new List<BakedSample>(samples.Count);

        try
        {
            foreach (var sample in samples)
            {
                refs.ApplyPose(sample.pose);

                var entry = new BakedSample
                {
                    time = sample.time,
                    bodyPosition = refs.body.localPosition
                };

                foreach (var bone in refs.bones)
                    entry.eulers[bone] = bone.localEulerAngles;

                baked.Add(entry);
            }
        }
        finally
        {
            refs.RestoreRest();
        }

        var times = new float[baked.Count];
        for (int i = 0; i < baked.Count; i++) times[i] = baked[i].time;

        string bodyPath = AnimationUtility.CalculateTransformPath(refs.body, refs.root);
        var bodyPositions = new Vector3[baked.Count];
        for (int i = 0; i < baked.Count; i++) bodyPositions[i] = baked[i].bodyPosition;
        SetVectorCurves(clip, bodyPath, times, bodyPositions, "m_LocalPosition");

        foreach (var bone in refs.bones)
        {
            var raw = new List<Vector3>(baked.Count);
            foreach (var b in baked) raw.Add(b.eulers[bone]);

            Vector3[] eulers = UnwrapEulers(raw);
            string path = AnimationUtility.CalculateTransformPath(bone, refs.root);
            SetVectorCurves(clip, path, times, eulers, "localEulerAnglesRaw");
        }

        EditorUtility.SetDirty(clip);
    }

    static void SetVectorCurves(AnimationClip clip, string path, float[] times,
                                Vector3[] values, string propertyPrefix)
    {
        for (int axis = 0; axis < 3; axis++)
        {
            var keys = new Keyframe[times.Length];
            for (int i = 0; i < times.Length; i++)
                keys[i] = new Keyframe(times[i], Axis(values[i], axis));

            var curve = new AnimationCurve(keys);
            SetAutoTangents(curve);
            clip.SetCurve(path, typeof(Transform), propertyPrefix + "." + AxisName(axis), curve);
        }
    }

    static void SetAutoTangents(AnimationCurve curve)
    {
        for (int i = 0; i < curve.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Auto);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Auto);
        }
    }

    // Quaternion.eulerAngles always comes back in [0, 360). Unwrap every key
    // against the previous one so a -10 degree pose does not become a 340 degree
    // spin on the curve.
    static Vector3[] UnwrapEulers(List<Vector3> raw)
    {
        var result = new Vector3[raw.Count];
        if (raw.Count == 0) return result;

        result[0] = Normalize180(raw[0]);
        for (int i = 1; i < raw.Count; i++)
        {
            result[i] = new Vector3(
                Unwrap(raw[i].x, result[i - 1].x),
                Unwrap(raw[i].y, result[i - 1].y),
                Unwrap(raw[i].z, result[i - 1].z));
        }
        return result;
    }

    static Vector3 Normalize180(Vector3 e)
    {
        return new Vector3(Normalize180(e.x), Normalize180(e.y), Normalize180(e.z));
    }

    static float Normalize180(float a)
    {
        a %= 360f;
        if (a > 180f) a -= 360f;
        if (a < -180f) a += 360f;
        return a;
    }

    static float Unwrap(float angle, float reference)
    {
        return angle + 360f * Mathf.Round((reference - angle) / 360f);
    }

    static float Axis(Vector3 v, int axis) => axis == 0 ? v.x : axis == 1 ? v.y : v.z;

    static string AxisName(int axis) => axis == 0 ? "x" : axis == 1 ? "y" : "z";

    // ---------------------------------------------------------------------
    // Pose data (mirrors Boss2Rig.Pose, read via reflection)
    // ---------------------------------------------------------------------

    sealed class ClipSample
    {
        public readonly float time;
        public readonly PoseData pose;

        public ClipSample(float time, PoseData pose)
        {
            this.time = time;
            this.pose = pose;
        }
    }

    sealed class BakedSample
    {
        public float time;
        public Vector3 bodyPosition;
        public readonly Dictionary<Transform, Vector3> eulers = new Dictionary<Transform, Vector3>();
    }

    sealed class PoseData
    {
        public Vector3 bodyOffset;
        public Vector3 body, torso, head, skirt;
        public Vector3 shoulderL, shoulderR;
        public Vector3 armL, armR, elbowL, elbowR, handL;
        public Vector3 thighL, thighR, shinL, shinR, footL, footR;
        public Vector3 blade;

        public static PoseData Read(Boss2Rig rig, string methodName)
        {
            var method = typeof(Boss2Rig).GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (method == null)
                throw new MissingMethodException("Boss2Rig", methodName);

            object boxed = method.Invoke(rig, null);
            var type = boxed.GetType();

            return new PoseData
            {
                bodyOffset = GetVector(boxed, type, "bodyOffset"),
                body = GetVector(boxed, type, "body"),
                torso = GetVector(boxed, type, "torso"),
                head = GetVector(boxed, type, "head"),
                skirt = GetVector(boxed, type, "skirt"),
                shoulderL = GetVector(boxed, type, "shoulderL"),
                shoulderR = GetVector(boxed, type, "shoulderR"),
                armL = GetVector(boxed, type, "armL"),
                armR = GetVector(boxed, type, "armR"),
                elbowL = GetVector(boxed, type, "elbowL"),
                elbowR = GetVector(boxed, type, "elbowR"),
                handL = GetVector(boxed, type, "handL"),
                thighL = GetVector(boxed, type, "thighL"),
                thighR = GetVector(boxed, type, "thighR"),
                shinL = GetVector(boxed, type, "shinL"),
                shinR = GetVector(boxed, type, "shinR"),
                footL = GetVector(boxed, type, "footL"),
                footR = GetVector(boxed, type, "footR"),
                blade = GetVector(boxed, type, "blade")
            };
        }

        static Vector3 GetVector(object boxed, Type type, string fieldName)
        {
            var field = type.GetField(fieldName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null)
                throw new MissingFieldException(type.Name, fieldName);
            return (Vector3)field.GetValue(boxed);
        }

        public static PoseData Blend(PoseData a, PoseData b, float t)
        {
            return new PoseData
            {
                bodyOffset = Vector3.Lerp(a.bodyOffset, b.bodyOffset, t),
                body = Vector3.Lerp(a.body, b.body, t),
                torso = Vector3.Lerp(a.torso, b.torso, t),
                head = Vector3.Lerp(a.head, b.head, t),
                skirt = Vector3.Lerp(a.skirt, b.skirt, t),
                shoulderL = Vector3.Lerp(a.shoulderL, b.shoulderL, t),
                shoulderR = Vector3.Lerp(a.shoulderR, b.shoulderR, t),
                armL = Vector3.Lerp(a.armL, b.armL, t),
                armR = Vector3.Lerp(a.armR, b.armR, t),
                elbowL = Vector3.Lerp(a.elbowL, b.elbowL, t),
                elbowR = Vector3.Lerp(a.elbowR, b.elbowR, t),
                handL = Vector3.Lerp(a.handL, b.handL, t),
                thighL = Vector3.Lerp(a.thighL, b.thighL, t),
                thighR = Vector3.Lerp(a.thighR, b.thighR, t),
                shinL = Vector3.Lerp(a.shinL, b.shinL, t),
                shinR = Vector3.Lerp(a.shinR, b.shinR, t),
                footL = Vector3.Lerp(a.footL, b.footL, t),
                footR = Vector3.Lerp(a.footR, b.footR, t),
                blade = SlerpDir(a.blade, b.blade, t)
            };
        }

        public PoseData Clone() => (PoseData)MemberwiseClone();

        static Vector3 SlerpDir(Vector3 a, Vector3 b, float t)
        {
            if (a.sqrMagnitude < 1e-6f) return b;
            if (b.sqrMagnitude < 1e-6f) return a;
            a.Normalize();
            b.Normalize();
            if (Vector3.Dot(a, b) > 0.9995f) return Vector3.Lerp(a, b, t).normalized;
            if (Vector3.Dot(a, b) < -0.9995f) return a;
            return Vector3.Slerp(a, b, t).normalized;
        }
    }

    static PoseData IdlePose(PoseData stance, float time)
    {
        var p = stance.Clone();

        // Same amplitudes as Boss2Rig.Idle. The sway uses the breath frequency
        // so the exported Loop Time clip has no seam.
        float breath = Mathf.Sin(time * 2.6f);
        float sway = Mathf.Sin(time * 2.6f + 1.1f);

        p.bodyOffset.y += breath * 0.05f;
        p.body.x += breath * 2.7f;
        p.body.z += sway * 2.4f;
        p.torso.x += breath * 3.3f;
        p.torso.y += sway * 3.0f;
        p.head.x -= breath * 2.4f;
        p.head.y -= sway * 3.0f;
        p.skirt.x += breath * 1.8f;

        p.shoulderL.z += breath * 2.4f;
        p.shoulderR.z -= breath * 2.4f;
        p.armL.x += breath * 3.5f;
        p.armR.x += breath * 2.5f;
        p.blade += new Vector3(0f, breath * 0.035f, sway * 0.030f);

        p.shinL.x += breath * 4f;
        p.shinR.x -= breath * 4f;
        return p;
    }

    static PoseData HeavyImpactPose(PoseData slam)
    {
        var p = slam.Clone();
        p.bodyOffset.y -= 0.09f;
        p.body.x += 4f;
        p.torso.x += 3f;
        p.skirt.x += 4f;
        return p;
    }

    // ---------------------------------------------------------------------
    // Scene bone access, rest capture and pose application
    // ---------------------------------------------------------------------

    sealed class RigRefs
    {
        public readonly Boss2Rig rig;
        public readonly Transform root, body, torso, head, skirt;
        public readonly Transform shoulderL, shoulderR, armL, armR;
        public readonly Transform elbowL, elbowR, handL, handR;
        public readonly Transform thighL, thighR, shinL, shinR, footL, footR;
        public readonly Transform grip, tip;
        public readonly bool hasLegs;

        public readonly List<Transform> bones = new List<Transform>();

        Quaternion bodyRest = Quaternion.identity, torsoRest = Quaternion.identity;
        Quaternion headRest = Quaternion.identity, skirtRest = Quaternion.identity;
        Quaternion shoulderLRest = Quaternion.identity, shoulderRRest = Quaternion.identity;
        Quaternion armLRest = Quaternion.identity, armRRest = Quaternion.identity;
        Quaternion elbowLRest = Quaternion.identity, elbowRRest = Quaternion.identity;
        Quaternion handLRest = Quaternion.identity, handRRest = Quaternion.identity;
        Quaternion thighLRest = Quaternion.identity, thighRRest = Quaternion.identity;
        Quaternion shinLRest = Quaternion.identity, shinRRest = Quaternion.identity;
        Quaternion footLRest = Quaternion.identity, footRRest = Quaternion.identity;
        Vector3 bodyRestPos;
        Vector3 bladeInHand;

        public RigRefs(Boss2Rig rig)
        {
            this.rig = rig;
            root = rig.transform;
            body = rig.body ? rig.body : root.Find("Body");
            torso = rig.torso ? rig.torso : body ? body.Find("Torso") : null;
            head = rig.head ? rig.head : torso ? torso.Find("Head") : null;
            skirt = rig.skirt ? rig.skirt : body ? body.Find("Skirt") : null;
            shoulderL = rig.shoulderL ? rig.shoulderL : torso ? torso.Find("Shoulder L") : null;
            shoulderR = rig.shoulderR ? rig.shoulderR : torso ? torso.Find("Shoulder R") : null;
            armL = rig.armL ? rig.armL : shoulderL ? shoulderL.Find("Arm L") : null;
            armR = rig.armR ? rig.armR : shoulderR ? shoulderR.Find("Arm R") : null;
            elbowL = rig.elbowL ? rig.elbowL : armL ? armL.Find("Pivot Elbow L") : null;
            elbowR = rig.elbowR ? rig.elbowR : armR ? armR.Find("Pivot Elbow R") : null;
            handL = rig.handL ? rig.handL : armL ? armL.Find("Pivot Hand L") : null;
            handR = rig.handR ? rig.handR : armR ? armR.Find("Pivot Hand R") : null;

            thighL = body ? body.Find("Hip L/Thigh L") : null;
            thighR = body ? body.Find("Hip R/Thigh R") : null;
            shinL = body ? body.Find("Hip L/Thigh L/Knee L/Shin L") : null;
            shinR = body ? body.Find("Hip R/Thigh R/Knee R/Shin R") : null;
            footL = body ? body.Find("Hip L/Thigh L/Knee L/Shin L/Foot L") : null;
            footR = body ? body.Find("Hip R/Thigh R/Knee R/Shin R/Foot R") : null;
            hasLegs = thighL && thighR && shinL && shinR && footL && footR;

            Transform sword = rig.sword;
            if (!sword && body)
                sword = body.Find("Torso/Shoulder R/Arm R/Pivot Elbow R/Pivot Hand R/Sword");
            if (sword)
            {
                grip = sword.Find("Grip");
                tip = sword.Find("Blade tip");
            }

            AddBone(body);
            AddBone(torso);
            AddBone(head);
            AddBone(skirt);
            AddBone(shoulderL);
            AddBone(shoulderR);
            AddBone(armL);
            AddBone(armR);
            AddBone(elbowL);
            AddBone(elbowR);
            AddBone(handL);
            AddBone(handR);
            AddBone(thighL);
            AddBone(thighR);
            AddBone(shinL);
            AddBone(shinR);
            AddBone(footL);
            AddBone(footR);

            if (body)
            {
                bodyRestPos = body.localPosition;
                bodyRest = body.localRotation;
            }
            if (torso) torsoRest = torso.localRotation;
            if (head) headRest = head.localRotation;
            if (skirt) skirtRest = skirt.localRotation;
            if (shoulderL) shoulderLRest = shoulderL.localRotation;
            if (shoulderR) shoulderRRest = shoulderR.localRotation;
            if (armL) armLRest = armL.localRotation;
            if (armR) armRRest = armR.localRotation;
            if (elbowL) elbowLRest = elbowL.localRotation;
            if (elbowR) elbowRRest = elbowR.localRotation;
            if (handL) handLRest = handL.localRotation;
            if (handR) handRRest = handR.localRotation;
            if (thighL) thighLRest = thighL.localRotation;
            if (thighR) thighRRest = thighR.localRotation;
            if (shinL) shinLRest = shinL.localRotation;
            if (shinR) shinRRest = shinR.localRotation;
            if (footL) footLRest = footL.localRotation;
            if (footR) footRRest = footR.localRotation;

            if (handR && grip && tip)
            {
                Vector3 dir = handR.InverseTransformDirection(tip.position - grip.position);
                if (dir.sqrMagnitude > 1e-8f) bladeInHand = dir.normalized;
            }
        }

        void AddBone(Transform bone)
        {
            if (bone && !bones.Contains(bone)) bones.Add(bone);
        }

        public void ApplyPose(PoseData p)
        {
            if (body)
            {
                body.localPosition = bodyRestPos + p.bodyOffset;
                body.localRotation = bodyRest * Quaternion.Euler(p.body);
            }

            SetRot(torso, torsoRest, p.torso);
            SetRot(head, headRest, p.head);
            SetRot(skirt, skirtRest, p.skirt);
            SetRot(shoulderL, shoulderLRest, p.shoulderL);
            SetRot(shoulderR, shoulderRRest, p.shoulderR);
            SetRot(armL, armLRest, p.armL);
            SetRot(armR, armRRest, p.armR);
            SetRot(elbowL, elbowLRest, p.elbowL);
            SetRot(elbowR, elbowRRest, p.elbowR);
            SetRot(handL, handLRest, p.handL);

            SetRot(thighL, thighLRest, p.thighL);
            SetRot(thighR, thighRRest, p.thighR);
            SetRot(shinL, shinLRest, p.shinL);
            SetRot(shinR, shinRRest, p.shinR);

            // Match Boss2Rig.Apply: the ankle counter-rotates against thigh + shin.
            SetRot(footL, footLRest, new Vector3(-(p.thighL.x + p.shinL.x), p.footL.y, p.footL.z));
            SetRot(footR, footRRest, new Vector3(-(p.thighR.x + p.shinR.x), p.footR.y, p.footR.z));

            AimHandR(p.blade);
        }

        void AimHandR(Vector3 bladeDir)
        {
            if (!handR || !elbowR || !body) return;
            if (bladeInHand.sqrMagnitude < 1e-6f) return;

            Vector3 want = elbowR.InverseTransformDirection(body.TransformDirection(bladeDir.normalized));
            handR.localRotation = Quaternion.FromToRotation(bladeInHand, want);
        }

        public void RestoreRest()
        {
            if (body)
            {
                body.localPosition = bodyRestPos;
                body.localRotation = bodyRest;
            }
            if (torso) torso.localRotation = torsoRest;
            if (head) head.localRotation = headRest;
            if (skirt) skirt.localRotation = skirtRest;
            if (shoulderL) shoulderL.localRotation = shoulderLRest;
            if (shoulderR) shoulderR.localRotation = shoulderRRest;
            if (armL) armL.localRotation = armLRest;
            if (armR) armR.localRotation = armRRest;
            if (elbowL) elbowL.localRotation = elbowLRest;
            if (elbowR) elbowR.localRotation = elbowRRest;
            if (handL) handL.localRotation = handLRest;
            if (handR) handR.localRotation = handRRest;
            if (thighL) thighL.localRotation = thighLRest;
            if (thighR) thighR.localRotation = thighRRest;
            if (shinL) shinL.localRotation = shinLRest;
            if (shinR) shinR.localRotation = shinRRest;
            if (footL) footL.localRotation = footLRest;
            if (footR) footR.localRotation = footRRest;
        }

        static void SetRot(Transform t, Quaternion rest, Vector3 euler)
        {
            if (t) t.localRotation = rest * Quaternion.Euler(euler);
        }
    }

    // ---------------------------------------------------------------------
    // Shared editor helpers
    // ---------------------------------------------------------------------

    static Boss2Rig GetSelectedRig()
    {
        var boss = Selection.activeGameObject;
        if (!boss)
        {
            EditorUtility.DisplayDialog("Boss2 Rig",
                "Select the Boss2 root object in the Hierarchy first.", "OK");
            return null;
        }

        var rig = boss.GetComponent<Boss2Rig>();
        if (!rig) rig = boss.GetComponentInParent<Boss2Rig>();

        if (!rig)
        {
            EditorUtility.DisplayDialog("Boss2 Rig",
                "The selected object (or one of its parents) has no Boss2Rig component.", "OK");
            return null;
        }

        return rig;
    }

    static bool BlockedInPlayMode()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode) return false;
        EditorUtility.DisplayDialog("Boss2 Rig",
            "Exit Play Mode before baking or exporting the rig.", "OK");
        return true;
    }

    static List<Transform> CollectDirectChildren(Transform parent, string childName)
    {
        var found = new List<Transform>();
        if (!parent) return found;
        for (int i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (child.name == childName) found.Add(child);
        }
        return found;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}
