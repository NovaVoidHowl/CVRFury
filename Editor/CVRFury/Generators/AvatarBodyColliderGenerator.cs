#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using uk.novavoidhowl.dev.cvrfury.compiled.vrccolliders;
using uk.novavoidhowl.dev.cvrfury.runtime;
using VRC.Dynamics;
using VRC.SDK3.Dynamics.PhysBone.Components;
using VRC.SDK3.Dynamics.PhysBone.Editors;
using ColliderConfig = uk.novavoidhowl.dev.cvrfury.runtime.CVRFuryAvatarColliderInfoUnit.ColliderConfig;
using ColliderTargets = uk.novavoidhowl.dev.cvrfury.runtime.CVRFuryAvatarColliderInfoUnit.ColliderTargets;
using Object = UnityEngine.Object;
using static uk.novavoidhowl.dev.cvrfury.packagecore.CoreUtils;

namespace uk.novavoidhowl.dev.cvrfury.generator
{
  public static class AvatarBodyColliderGenerator
  {
    public static void Generate(GameObject avatar)
    {
      if (
        !avatar.TryGetComponent(out CVRFuryAvatarColliderInfoUnit colliderInfo)
        || !avatar.TryGetComponent(out CVRFuryAvatarConfiguration configuration)
      )
        return;

      foreach (var field in typeof(CVRFuryAvatarColliderInfoUnit).GetFields())
      {
        if (field.FieldType != typeof(ColliderConfig))
          continue;

        var collider = (ColliderConfig)field.GetValue(colliderInfo);
        var targets = GetTargets(configuration, collider.excludedTargets);
        if (collider.state == ColliderConfig.State.Disabled || targets == PhysBoneColliderTarget.None)
          continue;

        string name = "CVRF_AutoCollider_" + ObjectNames.NicifyVariableName(field.Name);
        Transform parent = collider.transform;
        if (parent == null || (parent != avatar.transform && !parent.IsChildOf(avatar.transform)))
        {
          CoreLogWarning($"Skipping {name} on {avatar.name}. Assign a transform on the avatar.");
          continue;
        }

        if (
          !(collider.radius > 0f)
          || float.IsInfinity(collider.radius)
          || float.IsNaN(collider.height)
          || float.IsInfinity(collider.height)
        )
        {
          CoreLogWarning($"Skipping {name} on {avatar.name}. Set a positive radius and a valid height.");
          continue;
        }

        Vector3 scale = parent.lossyScale;
        if (scale.x == 0f || scale.y == 0f || scale.z == 0f)
        {
          CoreLogWarning($"Skipping {name} on {avatar.name}. The assigned transform has a zero scale axis.");
          continue;
        }

        GenerateCollider(name, collider, targets);
      }
    }

    private static PhysBoneColliderTarget GetTargets(CVRFuryAvatarConfiguration configuration, ColliderTargets excluded)
    {
      var targets = PhysBoneColliderTarget.None;
      if (configuration.enableDynamicBoneColliders && (excluded & ColliderTargets.DynamicBone) == 0)
        targets |= PhysBoneColliderTarget.DynamicBone;
      if (configuration.enableMagica1Colliders && (excluded & ColliderTargets.MagicaCloth1) == 0)
        targets |= PhysBoneColliderTarget.MagicaCloth1;
      if (configuration.enableMagica2Colliders && (excluded & ColliderTargets.MagicaCloth2) == 0)
        targets |= PhysBoneColliderTarget.MagicaCloth2;
      return targets;
    }

    private static void GenerateCollider(string name, ColliderConfig collider, PhysBoneColliderTarget targets)
    {
      // The converter works on a PhysBone descriptor. Keep it and any unfinished output off the build avatar.
      var staging = new GameObject(name);
      try
      {
        Transform parent = collider.transform;
        if (staging.scene != parent.gameObject.scene)
          SceneManager.MoveGameObjectToScene(staging, parent.gameObject.scene);
        staging.SetActive(false);

        // Match the Scene view, where sizes and offsets are measured without the bone's scale.
        staging.transform.SetPositionAndRotation(
          parent.position + parent.rotation * collider.position,
          parent.rotation * collider.rotation.normalized
        );

        var source = staging.AddComponent<VRCPhysBoneCollider>();
        source.radius = collider.radius;
        source.height = Mathf.Max(0f, collider.height);
        source.rotation = Quaternion.identity;
        source.position = Vector3.zero;
        source.shapeType =
          source.height > 2f * source.radius
            ? VRCPhysBoneColliderBase.ShapeType.Capsule
            : VRCPhysBoneColliderBase.ShapeType.Sphere;

        var result = VRCPhysBoneColliderConversionActions.Convert(
          source,
          targets,
          new VRCPhysBoneColliderConversionOptions { RegisterUndo = false }
        );
        foreach (var message in result.Messages)
        {
          if (message.Severity != ConversionMessageSeverity.Info)
            CoreLogWarning($"{name}: {message.Text}");
        }

        foreach (GameObject child in result.CreatedOrUpdatedObjects)
        {
          if (child.TryGetComponent(out CVRFuryConvertedColliderMarker marker))
            Object.DestroyImmediate(marker);

          // Preserve the configured world pose and scale as the collider becomes a child of the bone.
          child.transform.SetParent(parent, true);
        }
      }
      catch (Exception ex)
      {
        CoreLogWarning($"Could not generate {name}: {ex.GetBaseException().Message}");
      }
      finally
      {
        Object.DestroyImmediate(staging);
      }
    }
  }
}
#endif
