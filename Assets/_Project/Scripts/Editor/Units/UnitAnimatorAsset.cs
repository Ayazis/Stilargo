using System;
using System.IO;
using System.Linq;
using Stilargo.Core.Animation;
using Stilargo.Gameplay.Animation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Stilargo.Editor.Units
{
    /// <summary>
    /// Builds the soldier's Humanoid controller. The base layer owns locomotion and stance.
    /// The upper body carries weapons and gestures. UnitAnimationView blends the states at runtime.
    /// </summary>
    public static class UnitAnimatorAsset
    {
        private const string ClipFolder = "Assets/_Project/Art/Animations/Mixamo";
        private const string LocomotionPath = "Assets/_Project/Art/Animations/Quaternius/UAL1_Standard_RM.fbx";
        private const string ControllerPath = "Assets/_Project/Units/UnitAnimator.controller";
        private const string SoldierPrefabPath = "Assets/_Project/Units/" + UnitAvatars.PlayerAvatarA + ".prefab";
        private const string UpperBodyMaskPath = "Assets/_Project/Units/UpperBody.mask";
        private const string WalkClipName = "Walk_Loop";
        private const string JogClipName = "Jog_Fwd_Loop";
        private const string UnarmedIdleClipName = "Idle_Loop";
        private const string UnarmedCrouchClipName = "Crouch_Idle_Loop";
        private const string SittingClipName = "Sitting_Idle_Loop";
        // Measured from the feet these clips still hover this much; a positive offset lowers them.
        private const float WalkHeightOffsetMetres = 0.02f;
        private const float UnarmedStandingHeightOffsetMetres = 0.03f;
        private const string TakedownFileName = "TakedownStab";
        private const string LocomotionTreeName = "Locomotion";
        private const string LimpTreeName = "Limp";
        public const string LimpWalkFile = "InjuredWalk";
        public const string LimpRunFile = "InjuredRun";
        private const string LimpIdleFile = "InjuredIdle";
        private const string UpperBodyName = "UpperBody";
        public const string CrawlFile = "Prone/ProneCrawl";
        public const string UnarmedCrawlFile = "Prone/LowCrawl";
        private const string ProneIdleFile = "Prone/ProneIdle";
        private const string GetDownFile = "Prone/KneelToProne";
        private const string GetUpFile = "Prone/ProneToKneel";
        private static readonly string[] UpperClips =
        {
            SoldierActions.PistolIdle, SoldierActions.PistolAim, SoldierActions.PistolFire,
            SoldierActions.PistolReload, SoldierActions.Reach, SoldierActions.PickUp,
            SoldierActions.Punch, SoldierActions.Slash, SoldierActions.Force, SoldierActions.Treat, SoldierActions.Hit
        };

        // The file names each clip "<armature>|<clip>".
        private const char TakeNameSeparator = '|';

        [MenuItem("Stilargo/Rebuild Soldier Animations")]
        public static void RebuildActions()
        {
            LoadOrCreate();
        }

        public static AnimatorController LoadOrCreate()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = CreateController();
            }

            ImportLocomotionClips();
            RefreshClips(controller);
            MoveOnLocomotionClips(controller);
            PlayOn(controller, UnitPoseState.UnarmedIdle, UnarmedIdleClipName);
            PlayOn(controller, UnitPoseState.UnarmedCrouch, UnarmedCrouchClipName);
            PlayOn(controller, SoldierActions.CrouchWalk, SoldierActions.CrouchWalk);
            PlayOn(controller, UnitPoseState.Sit, SittingClipName);
            AddTakedown(controller);
            AddLimp(controller);
            AddClimb(controller);
            AddProne(controller);
            LayRifleOverUpperBody(controller);
            AddActions(controller);
            DriveRunSpeed(controller);
            return controller;
        }

        /// <summary>The walk clip as imported, for measuring how fast it moves.</summary>
        public static AnimationClip LoadWalkClip()
        {
            return LoadClip(LocomotionPath, WalkClipName);
        }

        /// <summary>The jog clip as imported, for measuring how fast it moves.</summary>
        public static AnimationClip LoadRunClip()
        {
            return LoadClip(LocomotionPath, JogClipName);
        }

        private static AnimatorController CreateController()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ControllerPath));
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            AnimatorStateMachine states = controller.layers[0].stateMachine;
            foreach (UnitPose pose in Enum.GetValues(typeof(UnitPose)))
            {
                states.AddState(pose.ToString());
            }

            states.defaultState = StateFor(controller, UnitPose.Idle);
            return controller;
        }

        // Reapplies the import settings to every clip, so a controller made before they changed picks them up.
        private static void RefreshClips(AnimatorController controller)
        {
            foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
            {
                if (Enum.TryParse(child.state.name, out UnitPose pose) && pose != UnitPose.Run)
                {
                    child.state.motion = ImportRifleClip(ClipFileFor(pose));
                }
            }
        }

        private static void MoveOnLocomotionClips(AnimatorController controller)
        {
            AddFloat(controller, UnitAnimationView.JogWeightParameter, 0f);
            BlendWalkIntoRun(controller, StateFor(controller, UnitPose.Run), (LocomotionTreeName, LoadWalkClip(), LoadRunClip()));
        }

        // A leg wound has its own walk, run and way of standing.
        private static void AddLimp(AnimatorController controller)
        {
            AnimatorStateMachine states = controller.layers[0].stateMachine;
            var gaits = (LimpTreeName, ImportSkinlessLoop(LimpWalkFile), ImportSkinlessLoop(LimpRunFile));
            BlendWalkIntoRun(controller, GetOrAdd(states, UnitPoseState.Limp), gaits);
            AnimatorState idle = GetOrAdd(states, UnitPoseState.LimpIdle);
            idle.motion = ImportSkinlessLoop(LimpIdleFile);
            idle.iKOnFeet = true;
        }

        // Follows how far the climb is, like the takedown follows its gesture.
        private static void AddClimb(AnimatorController controller)
        {
            AddFloat(controller, UnitPoseState.ClimbProgressParameter, 0f);
            AnimatorState state = GetOrAdd(controller.layers[0].stateMachine, UnitPoseState.Climb);
            GameObject soldier = AssetDatabase.LoadAssetAtPath<GameObject>(SoldierPrefabPath);
            if (soldier == null)
            {
                throw new InvalidOperationException($"The climb needs a soldier to pose; {SoldierPrefabPath} is missing.");
            }

            state.motion = ClimbClipAsset.Build(soldier, LoadClip(LocomotionPath, UnarmedIdleClipName));
            state.timeParameter = UnitPoseState.ClimbProgressParameter;
            state.timeParameterActive = true;
        }

        private static void AddProne(AnimatorController controller)
        {
            AddFloat(controller, ProneSequence.ProgressParameter, 0f);
            AnimatorStateMachine states = controller.layers[0].stateMachine;
            PlayLying(states, ProneSequence.Idle, ImportSkinlessLoop(ProneIdleFile));
            PlayLying(states, ProneSequence.Crawl, ImportSkinlessLoop(CrawlFile));
            AnimationClip unarmedCrawl = ImportSkinlessLoop(UnarmedCrawlFile);
            PlayLying(states, ProneSequence.UnarmedCrawl, unarmedCrawl);
            // Mixamo has no clip of lying still with empty hands, so the crawl is held on its first frame.
            PlayLying(states, ProneSequence.UnarmedIdle, unarmedCrawl).speed = 0f;
            FollowProne(PlayLying(states, ProneSequence.GetDown, ImportOneShot(GetDownFile)));
            FollowProne(PlayLying(states, ProneSequence.GetUp, ImportOneShot(GetUpFile)));
        }

        private static AnimatorState PlayLying(AnimatorStateMachine states, string name, AnimationClip clip)
        {
            AnimatorState state = GetOrAdd(states, name);
            state.motion = clip;
            state.iKOnFeet = false;
            return state;
        }

        private static void FollowProne(AnimatorState state)
        {
            state.timeParameter = ProneSequence.ProgressParameter;
            state.timeParameterActive = true;
        }

        private static AnimationClip ImportSkinlessLoop(string fileName)
        {
            ImporterAt($"{ClipFolder}/{fileName}.fbx").materialImportMode = ModelImporterMaterialImportMode.None;
            return ImportRifleClip(fileName);
        }

        private static void BlendWalkIntoRun(AnimatorController controller, AnimatorState state, (string Name, AnimationClip Walk, AnimationClip Run) gaits)
        {
            if (!(state.motion is BlendTree tree))
            {
                tree = new BlendTree { name = gaits.Name, hideFlags = HideFlags.HideInHierarchy };
                AssetDatabase.AddObjectToAsset(tree, controller);
                state.motion = tree;
            }

            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = UnitAnimationView.JogWeightParameter;
            tree.useAutomaticThresholds = false;
            tree.children = new[]
            {
                new ChildMotion { motion = gaits.Walk, threshold = 0f, timeScale = 1f },
                new ChildMotion { motion = gaits.Run, threshold = 1f, timeScale = 1f },
            };
            // Keeps the retargeted feet where the clip put them on its own skeleton.
            state.iKOnFeet = true;
        }

        private static void PlayOn(AnimatorController controller, string stateName, string clipName)
        {
            AnimatorState state = GetOrAdd(controller.layers[0].stateMachine, stateName);
            state.motion = LoadClip(LocomotionPath, clipName);
            state.iKOnFeet = true;
        }

        // The whole body stabs, so it sits on the base layer and follows the gesture's progress.
        private static void AddTakedown(AnimatorController controller)
        {
            AddFloat(controller, SoldierActions.ProgressParameter, 0f);
            AnimatorState state = GetOrAdd(controller.layers[0].stateMachine, SoldierActions.Takedown);
            state.motion = ImportOneShot(TakedownFileName);
            state.iKOnFeet = true;
            DriveProgress(state);
        }

        private static AnimationClip ImportOneShot(string fileName)
        {
            string path = $"{ClipFolder}/{fileName}.fbx";
            ModelImporter importer = ImporterAt(path);
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                LoopInPlace(clip);
                clip.loopTime = false;
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            return FirstClip(path);
        }

        private static AnimationClip FirstClip(string path)
        {
            AnimationClip result = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .FirstOrDefault(asset => !asset.name.StartsWith("__preview__", StringComparison.Ordinal));
            if (result == null)
            {
                throw new InvalidOperationException($"{path} has no animation clip.");
            }

            return result;
        }

        private static AnimatorState GetOrAdd(AnimatorStateMachine states, string name)
        {
            AnimatorState state = states.states.Select(child => child.state).FirstOrDefault(found => found.name == name);
            return state == null ? states.AddState(name) : state;
        }

        private static void AddActions(AnimatorController controller)
        {
            AddFloat(controller, SoldierActions.ProgressParameter, 0f);
            AnimatorStateMachine states = controller.layers.First(layer => layer.name == UpperBodyName).stateMachine;
            foreach (string clip in UpperClips)
            {
                AnimatorState state = GetOrAdd(states, clip);
                state.motion = LoadClip(LocomotionPath, clip);
                if (clip != SoldierActions.PistolIdle && clip != SoldierActions.PistolAim && clip != SoldierActions.PistolFire)
                {
                    DriveProgress(state);
                }
            }

            AnimatorState reload = GetOrAdd(states, SoldierActions.RifleReload);
            reload.motion = ImportRifleClip(SoldierActions.RifleReload);
            DriveProgress(reload);
        }

        private static void DriveProgress(AnimatorState state)
        {
            state.timeParameter = SoldierActions.ProgressParameter;
            state.timeParameterActive = true;
        }

        private static void LayRifleOverUpperBody(AnimatorController controller)
        {
            if (controller.layers.All(layer => layer.name != UpperBodyName))
            {
                var states = new AnimatorStateMachine { name = UpperBodyName, hideFlags = HideFlags.HideInHierarchy };
                AssetDatabase.AddObjectToAsset(states, controller);
                states.defaultState = states.AddState(SoldierActions.Rifle);
                controller.AddLayer(new AnimatorControllerLayer
                {
                    name = UpperBodyName,
                    stateMachine = states,
                    avatarMask = LoadOrCreateUpperBodyMask(),
                    defaultWeight = 0f,
                });
            }

            AnimatorControllerLayer upperBody = controller.layers.First(layer => layer.name == UpperBodyName);
            upperBody.stateMachine.defaultState.motion = ImportRifleClip(ClipFileFor(UnitPose.Aim));
        }

        private static AvatarMask LoadOrCreateUpperBodyMask()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AvatarMask>(UpperBodyMaskPath);
            if (existing != null)
            {
                return existing;
            }

            var mask = new AvatarMask();
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
            {
                mask.SetHumanoidBodyPartActive(part, IsUpperBody(part));
            }

            AssetDatabase.CreateAsset(mask, UpperBodyMaskPath);
            return mask;
        }

        private static bool IsUpperBody(AvatarMaskBodyPart part)
        {
            return part != AvatarMaskBodyPart.Root
                && part != AvatarMaskBodyPart.LeftLeg
                && part != AvatarMaskBodyPart.RightLeg
                && part != AvatarMaskBodyPart.LeftFootIK
                && part != AvatarMaskBodyPart.RightFootIK;
        }

        // The run state plays at the speed the view sets, so the feet keep pace with the NavMeshAgent. Safe to rerun.
        private static void DriveRunSpeed(AnimatorController controller)
        {
            AddFloat(controller, UnitAnimationView.RunSpeedParameter, 1f);
            string[] gaits =
            {
                UnitPose.Run.ToString(), UnitPoseState.Limp, SoldierActions.CrouchWalk,
                ProneSequence.Crawl, ProneSequence.UnarmedCrawl
            };
            foreach (string gait in gaits)
            {
                AnimatorState state = GetOrAdd(controller.layers[0].stateMachine, gait);
                state.speedParameterActive = true;
                state.speedParameter = UnitAnimationView.RunSpeedParameter;
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        private static void AddFloat(AnimatorController controller, string name, float value)
        {
            if (controller.parameters.Any(parameter => parameter.name == name))
            {
                return;
            }

            controller.AddParameter(new AnimatorControllerParameter
            {
                name = name,
                type = AnimatorControllerParameterType.Float,
                defaultFloat = value,
            });
        }

        private static AnimatorState StateFor(AnimatorController controller, UnitPose pose)
        {
            return controller.layers[0].stateMachine.states
                .Select(child => child.state)
                .First(state => state.name == pose.ToString());
        }

        private static string ClipFileFor(UnitPose pose)
        {
            switch (pose)
            {
                case UnitPose.Idle:
                    return "RifleIdle";
                case UnitPose.Aim:
                    return "RifleAim";
                case UnitPose.Crouch:
                    return "RifleCrouch";
                default:
                    throw new ArgumentOutOfRangeException(nameof(pose), pose, "No clip for this pose.");
            }
        }

        private static AnimationClip ImportRifleClip(string fileName)
        {
            string path = $"{ClipFolder}/{fileName}.fbx";
            ModelImporter importer = ImporterAt(path);
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            Array.ForEach(clips, LoopInPlace);
            if (fileName == SoldierActions.RifleReload)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                Array.ForEach(clips, clip => clip.loopTime = false);
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();

            return FirstClip(path);
        }

        // Only the clips the soldiers play are taken from the file's many.
        private static void ImportLocomotionClips()
        {
            ModelImporter importer = ImporterAt(LocomotionPath);
            importer.bakeAxisConversion = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            string[] wanted = { WalkClipName, JogClipName, UnarmedIdleClipName, UnarmedCrouchClipName, SittingClipName };
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations
                .Where(clip => wanted.Contains(ShortName(clip.takeName))
                    || ShortName(clip.takeName) == SoldierActions.CrouchWalk
                    || UpperClips.Contains(ShortName(clip.takeName)))
                .ToArray();
            foreach (ModelImporterClipAnimation clip in clips)
            {
                clip.name = ShortName(clip.takeName);
                LoopInPlace(clip);
                clip.loopTime = clip.name.EndsWith("_Loop", StringComparison.Ordinal);
                // Its own heights leave the retargeted soldier hovering; measured from the feet, they touch the ground.
                clip.keepOriginalPositionY = false;
                clip.heightFromFeet = true;
                clip.heightOffset = HeightOffsetFor(clip.name);
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        private static float HeightOffsetFor(string clipName)
        {
            switch (clipName)
            {
                case WalkClipName:
                    return WalkHeightOffsetMetres;
                case JogClipName:
                    return 0f;
                default:
                    return UnarmedStandingHeightOffsetMetres;
            }
        }

        private static string ShortName(string takeName)
        {
            return takeName.Substring(takeName.LastIndexOf(TakeNameSeparator) + 1);
        }

        private static ModelImporter ImporterAt(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
            {
                throw new InvalidOperationException($"No animation at {path}.");
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            return importer;
        }

        // Units move by NavMeshAgent; the clip must not turn or lift the body. Forward motion stays root motion,
        // which the Animator discards (applyRootMotion is off): baked into the pose, the run would carry the body a
        // couple of metres ahead of the unit each cycle and snap it back.
        private static void LoopInPlace(ModelImporterClipAnimation clip)
        {
            clip.loopTime = true;
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = false;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
        }

        private static AnimationClip LoadClip(string path, string clipName)
        {
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .FirstOrDefault(asset => asset.name == clipName);
            if (clip == null)
            {
                throw new InvalidOperationException($"{path} has no '{clipName}' clip.");
            }

            return clip;
        }
    }
}
