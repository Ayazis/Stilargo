using System;
using System.IO;
using System.Linq;
using Stilargo.Core.Mutants;
using Stilargo.Gameplay.Mutants;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Stilargo.Editor.Units
{
    /// <summary>
    /// Builds the mutant Animator Controller from the Mixamo zombie clips (Humanoid) under
    /// <c>Art/Animations/Mixamo/Zombie/</c>. One state per <see cref="MutantPose"/>, named after it;
    /// <see cref="MutantAnimationView"/> cross-fades between them, so the controller needs no transitions.
    /// </summary>
    public static class MutantAnimatorAsset
    {
        private const string ClipFolder = "Assets/_Project/Art/Animations/Mixamo/Zombie";
        private const string ControllerPath = "Assets/_Project/Units/MutantAnimator.controller";

        // A walk clip slower than this was exported in place, so its speed cannot be matched.
        private const float SlowestMovingClipMetresPerSecond = 0.1f;

        private const string WalkClipField = "_walkClipMetresPerSecond";
        private const string AttackClipField = "_attackClipSeconds";
        private const string HitClipField = "_hitClipSeconds";
        private const string AnimatorField = "_animator";

        /// <summary>Imports the clips and builds the controller anew.</summary>
        public static AnimatorController Create()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            Directory.CreateDirectory(Path.GetDirectoryName(ControllerPath));
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            AnimatorStateMachine states = controller.layers[0].stateMachine;
            foreach (MutantPose pose in Enum.GetValues(typeof(MutantPose)))
            {
                AnimatorState state = AddState(controller, pose);
                if (pose == MutantPose.Idle)
                {
                    states.defaultState = state;
                }
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        /// <summary>
        /// Adds the states the saved controller lacks. Creating it anew would break the prefabs' references to it.
        /// </summary>
        public static void AddMissingStates()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                throw new InvalidOperationException($"No controller at {ControllerPath}.");
            }

            foreach (MutantPose pose in Enum.GetValues(typeof(MutantPose)))
            {
                if (controller.layers[0].stateMachine.states.All(child => child.state.name != pose.ToString()))
                {
                    AddState(controller, pose);
                }
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        private static AnimatorState AddState(AnimatorController controller, MutantPose pose)
        {
            AnimatorState state = controller.layers[0].stateMachine.AddState(pose.ToString());
            state.motion = ImportClip(pose);
            DriveSpeed(controller, state, SpeedParameterFor(pose));
            return state;
        }

        /// <summary>Puts the view that drives the controller on the avatar, with the clips' measured numbers.</summary>
        public static void AddView(GameObject avatar, Animator animator)
        {
            if (avatar == null)
            {
                throw new ArgumentNullException(nameof(avatar));
            }

            var fields = new SerializedObject(avatar.AddComponent<MutantAnimationView>());
            fields.FindProperty(AnimatorField).objectReferenceValue = animator;
            fields.FindProperty(WalkClipField).floatValue = GroundSpeed(MutantPose.Walk);
            fields.FindProperty(AttackClipField).floatValue = LoadClip(MutantPose.Attack).length;
            fields.FindProperty(HitClipField).floatValue = LoadClip(MutantPose.Hit).length;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void DriveSpeed(AnimatorController controller, AnimatorState state, string parameter)
        {
            if (parameter == null)
            {
                return;
            }

            controller.AddParameter(new AnimatorControllerParameter
            {
                name = parameter,
                type = AnimatorControllerParameterType.Float,
                defaultFloat = 1f,
            });
            state.speedParameterActive = true;
            state.speedParameter = parameter;
        }

        private static string SpeedParameterFor(MutantPose pose)
        {
            switch (pose)
            {
                case MutantPose.Walk:
                    return MutantAnimationView.WalkSpeedParameter;
                case MutantPose.Attack:
                    return MutantAnimationView.AttackSpeedParameter;
                default:
                    return null;
            }
        }

        private static float GroundSpeed(MutantPose pose)
        {
            Vector3 velocity = LoadClip(pose).averageSpeed;
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            if (speed < SlowestMovingClipMetresPerSecond)
            {
                throw new InvalidOperationException($"{PathFor(pose)} moves only {speed:0.00} m/s; download it without 'In Place'.");
            }

            Debug.Log($"[Mutant] {pose} clip covers {speed:0.00} m/s.");
            return speed;
        }

        private static AnimationClip ImportClip(MutantPose pose)
        {
            string path = PathFor(pose);
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
            {
                throw new InvalidOperationException($"No animation at {path}.");
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                Configure(clip, pose);
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            return LoadClip(pose);
        }

        // Root motion is discarded (applyRootMotion is off), so whatever must be seen is locked into the pose: the
        // lunge and the fall of the standing clips. Travel stays out of the walk, and rotation out of the
        // turn, because the unit itself moves and turns.
        private static void Configure(ModelImporterClipAnimation clip, MutantPose pose)
        {
            clip.loopTime = pose != MutantPose.Death && pose != MutantPose.Hit && pose != MutantPose.Takedown;
            clip.lockRootRotation = pose != MutantPose.Turn;
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = pose != MutantPose.Walk;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
        }

        private static AnimationClip LoadClip(MutantPose pose)
        {
            string path = PathFor(pose);
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .FirstOrDefault(asset => !asset.name.StartsWith("__preview__", StringComparison.Ordinal));
            if (clip == null)
            {
                throw new InvalidOperationException($"{path} has no animation clip.");
            }

            return clip;
        }

        private static string PathFor(MutantPose pose)
        {
            return $"{ClipFolder}/Zombie{pose}.fbx";
        }
    }
}
