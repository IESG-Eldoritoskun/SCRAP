using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Actual shrub footprints, independent of plant rendering and physical movement.</summary>
public sealed class ScrapFoliageCover : MonoBehaviour
{
    [Serializable] public struct Patch { public Vector3 center; public float radius, height; }
    public Bounds bounds;
    public Patch[] patches = Array.Empty<Patch>();
    private static readonly List<ScrapFoliageCover> active = new List<ScrapFoliageCover>();
    private void OnEnable() { if(!active.Contains(this))active.Add(this); }
    private void OnDisable() => active.Remove(this);
    public static bool Contains(Vector3 feet)
    {
        foreach(var volume in active)
        {
            if(!volume || !volume.bounds.Contains(feet+Vector3.up*.5f))continue;
            foreach(var patch in volume.patches)
            {
                if(feet.y<patch.center.y-.35f || feet.y>patch.center.y+.55f || patch.height<1.1f)continue;
                float x=feet.x-patch.center.x,z=feet.z-patch.center.z;
                if(x*x+z*z < patch.radius*patch.radius*.64f)return true;
            }
        }
        return false;
    }
}
