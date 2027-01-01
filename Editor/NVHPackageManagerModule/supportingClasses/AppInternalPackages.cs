// editor only script to manage the dependencies
#if UNITY_EDITOR

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Only need to change the following line, in the following files:
//
// DepManager.cs
// render1stPartyDeps.cs
// render3rdPartyDeps.cs
// renderAppComponents.cs
// renderCoreError.cs
// Validation.cs
// AppInternalPackages.cs
// DepManagerConfig.cs
// PrimaryDependenciesPackages.cs
// ThirdPartyDependenciesPackages.cs
//
// and the asmdef, to bind to project specific constants

using Constants = uk.novavoidhowl.dev.cvrfury.packagecore.Constants;
using static uk.novavoidhowl.dev.cvrfury.packagecore.CoreUtils;

namespace uk.novavoidhowl.dev.cvrfury.nvhpmm
{
  [InitializeOnLoad]
  public class AppInternalPackages
  {
    private const string LegacyClothConfigPath =
      Constants.ASSETS_MANAGED_FOLDER + "/Runtime/CVRFuryMagicaCloth2Config.cs";
    private const string LegacyClothEditorPath =
      Constants.ASSETS_MANAGED_FOLDER + "/Editor/CVRFuryMagicaCloth2ConfigEditor.cs";
    private static readonly Version InstallerWithBuiltInClothRestore = new Version(0, 60, 0);

    static AppInternalPackages()
    {
      EditorApplication.delayCall += refreshAppComponentsList;
      EditorApplication.delayCall += RemoveLegacyMagicaCloth2Scripts;
    }

    private static void RemoveLegacyMagicaCloth2Scripts()
    {
      if (!File.Exists(LegacyClothConfigPath) && !File.Exists(LegacyClothEditorPath))
        return;

      if (EditorApplication.isCompiling || EditorApplication.isUpdating)
      {
        EditorApplication.delayCall += RemoveLegacyMagicaCloth2Scripts;
        return;
      }

      if (EditorApplication.isPlayingOrWillChangePlaymode)
        return;

      const string installerPath = Constants.ASSETS_MANAGED_FOLDER + "/Editor/CVRFuryModuleInstaller_Core.cs";
      if (!File.Exists(installerPath))
        return;

      var installerInfo = ToolSetup.getInternalPackageInfoFromFile(installerPath);
      if (
        installerInfo == null
        || !installerInfo.TryGetValue("version", out object version)
        || !Version.TryParse(version as string, out var installerVersion)
        || installerVersion < InstallerWithBuiltInClothRestore
      )
        return;

      if (File.Exists(LegacyClothConfigPath) && HasLegacyClothConfigReferences())
      {
        CoreLogWarning(
          "Kept the legacy Magica Cloth 2 scripts because a scene or asset still uses the backup component."
        );
        return;
      }

      // Remove the custom editor first because it references the old component class.
      if (!RemoveLegacyScript(LegacyClothEditorPath))
        return;

      bool configRemoved = RemoveLegacyScript(LegacyClothConfigPath);
      var buildTarget = EditorUserBuildSettings.selectedBuildTargetGroup;
      string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(buildTarget);
      string editorDefine = Constants.SCRIPTING_DEFINE_SYMBOL + "_COMP_MC2C_EDITOR";
      string configDefine = Constants.SCRIPTING_DEFINE_SYMBOL + "_COMP_MC2C";
      string updatedDefines = string.Join(
        ";",
        defines
          .Split(';')
          .Where(symbol => symbol.Trim() != editorDefine && (!configRemoved || symbol.Trim() != configDefine))
      );
      if (updatedDefines != defines)
        PlayerSettings.SetScriptingDefineSymbolsForGroup(buildTarget, updatedDefines);
    }

    private static bool HasLegacyClothConfigReferences()
    {
      var configType = FindLoadedBehaviourType("uk.novavoidhowl.dev.cvrfury.deployable.CVRFuryMagicaCloth2Config");
      if (configType != null && Resources.FindObjectsOfTypeAll(configType).Length > 0)
        return true;

      var assetPaths = AssetDatabase
        .GetAllAssetPaths()
        .Where(
          path =>
            path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)
        )
        .ToArray();
      return AssetDatabase.GetDependencies(assetPaths, false).Contains(LegacyClothConfigPath);
    }

    private static bool RemoveLegacyScript(string assetPath)
    {
      if (!File.Exists(assetPath))
        return true;

      if (!AssetDatabase.MoveAssetToTrash(assetPath))
      {
        CoreLogWarning($"Could not move the legacy Magica Cloth 2 script to the trash at {assetPath}.");
        return false;
      }

      CoreLog($"Removed the legacy Magica Cloth 2 script at {assetPath}.");
      return true;
    }

    public static void refreshAppComponentsList()
    {
      EditorApplication.delayCall -= refreshAppComponentsList;

      // empty the list
      SharedData.appComponentsList.Clear();
      // look at all all the files in the appComponents folder under Resources and add them to the list if they are .source files
      string[] files = Directory.GetFiles(
        "Packages/"
          + Constants.PACKAGE_NAME
          + "/Assets/Resources/"
          + Constants.PROGRAM_DISPLAY_NAME
          + Constants.COMPONENTS_SOURCE_FOLDER,
        "*.source"
      );

      foreach (string file in files)
      {
        // get the filename without the extension
        string fileName = Path.GetFileNameWithoutExtension(file);
        // add the filename to the list
        SharedData.appComponentsList.Add(fileName);
      }
    }
  }
}
#endif
