#if UNITY_EDITOR
using System;
using UnityEngine;

namespace uk.novavoidhowl.dev.cvrfury.runtime
{
  [AddComponentMenu("")]
  public sealed class CVRFuryMagicaCloth2RestoreState : MonoBehaviour
  {
    [NonSerialized]
    public Type clothType;

    [NonSerialized]
    public string settings;

    [NonSerialized]
    public bool wasEnabled;
  }
}
#endif
