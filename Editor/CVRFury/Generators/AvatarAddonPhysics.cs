#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using uk.novavoidhowl.dev.cvrfury.runtime;
using Object = UnityEngine.Object;
using static uk.novavoidhowl.dev.cvrfury.packagecore.CoreUtils;

namespace uk.novavoidhowl.dev.cvrfury.generator
{
  public sealed class AvatarAddonPhysics : IDisposable
  {
    private const string MagicaCloth2TypeName = "MagicaCloth2.MagicaCloth";
    private readonly GameObject avatar;
    private readonly List<Behaviour> dynamicBones = new List<Behaviour>();
    private readonly List<CVRFuryMagicaCloth2RestoreState> clothStates = new List<CVRFuryMagicaCloth2RestoreState>();

    public AvatarAddonPhysics(GameObject avatar)
    {
      this.avatar = avatar;
    }

    public void Suspend()
    {
      var dynamicBoneType = FindLoadedBehaviourType("DynamicBone");
      var magicaClothType = FindLoadedBehaviourType(MagicaCloth2TypeName);
      foreach (var addon in avatar.GetComponentsInChildren<CVRFuryDataStorageUnit>())
      {
        if (dynamicBoneType != null)
        {
          foreach (Behaviour bone in addon.GetComponentsInChildren(dynamicBoneType))
          {
            if (bone.enabled)
            {
              dynamicBones.Add(bone);
              bone.enabled = false;
            }
          }
        }

        if (magicaClothType != null)
        {
          foreach (Behaviour cloth in addon.GetComponentsInChildren(magicaClothType))
          {
            string settings = JsonUtility.ToJson(cloth);

            // Keep the owner visible to Armature Link's surplus GameObject check while the cloth is removed.
            var state = cloth.gameObject.AddComponent<CVRFuryMagicaCloth2RestoreState>();
            state.hideFlags = HideFlags.HideInInspector | HideFlags.DontSave;
            state.clothType = cloth.GetType();
            state.settings = settings;
            state.wasEnabled = cloth.enabled;
            clothStates.Add(state);

            try
            {
              cloth.enabled = false;
              Object.DestroyImmediate(cloth);
            }
            finally
            {
              if (cloth != null)
              {
                cloth.enabled = state.wasEnabled;
                Object.DestroyImmediate(state);
              }
            }
          }
        }
      }
    }

    public void Restore()
    {
      try
      {
        foreach (var state in clothStates)
        {
          if (state == null)
            continue;

          var cloth = (Behaviour)state.gameObject.AddComponent(state.clothType);
          try
          {
            cloth.enabled = false;
            JsonUtility.FromJsonOverwrite(state.settings, cloth);
            cloth.enabled = state.wasEnabled;
          }
          catch
          {
            Object.DestroyImmediate(cloth);
            throw;
          }

          Object.DestroyImmediate(state);
        }
        clothStates.Clear();
      }
      finally
      {
        foreach (var bone in dynamicBones)
        {
          if (bone != null)
            bone.enabled = true;
        }
        dynamicBones.Clear();
      }
    }

    public void Dispose() => Restore();

    public static void RestoreLegacyMagicaCloth2(GameObject avatar)
    {
      var configType = FindLoadedBehaviourType("uk.novavoidhowl.dev.cvrfury.deployable.CVRFuryMagicaCloth2Config");
      var clothType = FindLoadedBehaviourType(MagicaCloth2TypeName);
      if (configType == null || clothType == null)
        return;

      var configs = avatar.GetComponentsInChildren(configType, true);
      if (configs.Length == 0)
        return;

      var settingsField = clothType.GetField("serializeData", BindingFlags.Instance | BindingFlags.NonPublic);
      var gizmoField = clothType.GetField("gizmoSerializeData", BindingFlags.Instance | BindingFlags.NonPublic);
      var savedSettingsField = configType.GetField("magicaCloth2SerializeData");
      var savedGizmoField = configType.GetField("magicaCloth2GizmoSerializeData");
      var savedEnabledField = configType.GetField("magicaCloth2WasEnabled");
      if (settingsField == null || savedSettingsField == null || savedEnabledField == null)
        throw new InvalidOperationException("Could not restore the legacy Magica Cloth 2 configuration.");

      foreach (var config in configs)
      {
        var cloth = (Behaviour)config.gameObject.AddComponent(clothType);
        try
        {
          cloth.enabled = false;
          settingsField.SetValue(cloth, savedSettingsField.GetValue(config));
          if (gizmoField != null && savedGizmoField != null)
            gizmoField.SetValue(cloth, savedGizmoField.GetValue(config));
          cloth.enabled = (bool)savedEnabledField.GetValue(config);
        }
        catch
        {
          Object.DestroyImmediate(cloth);
          throw;
        }

        Object.DestroyImmediate(config);
      }
    }
  }
}
#endif
