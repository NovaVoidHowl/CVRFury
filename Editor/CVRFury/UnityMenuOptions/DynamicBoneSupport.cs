#if UNITY_EDITOR
using UnityEditor;

using Constants = uk.novavoidhowl.dev.cvrfury.packagecore.Constants;
using static uk.novavoidhowl.dev.cvrfury.packagecore.CoreUtils;

namespace uk.novavoidhowl.dev.cvrfury.editor.menuoptions
{
  public class DynamicBoneSupport
  {
    [MenuItem("NVH/" + Constants.PROGRAM_DISPLAY_NAME + "/Integrations/Check Dynamic Bone Support", false, 0)]
    private static void CheckDynamicBoneSupport()
    {
      bool available = FindLoadedBehaviourType("DynamicBone") != null;
      CoreLog(available ? "Dynamic Bone is installed" : "Dynamic Bone is not installed");
    }
  }
}
#endif
