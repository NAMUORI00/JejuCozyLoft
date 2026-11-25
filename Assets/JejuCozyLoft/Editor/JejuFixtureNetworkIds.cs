using System.Collections.Generic;
using System.Linq;
using VRC.SDKBase;
using VRC.SDKBase.Network;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitFixtureNetworkIds()
        {
            var descriptor=root.gameObject.scene.GetRootGameObjects()
                .SelectMany(o=>o.GetComponentsInChildren<VRC_SceneDescriptor>(true)).Single();
            var (_, added)=NetworkIDAssignment.ConfigureNetworkIDs(descriptor,out List<NetworkIDAssignment.SetErrorLocation> issues,NetworkIDAssignment.SetError.InvalidObject);
            bool changed=added.Any();
            foreach(var issue in issues){
                if(issue.error!=NetworkIDAssignment.SetError.IncompatibleTypes || !issue.location.gameObject)
                    throw new System.InvalidOperationException("Network ID "+issue.location.ID+": "+issue.error);
                var pair=descriptor.NetworkIDCollection.Single(p=>p.ID==issue.location.ID && p.gameObject==issue.location.gameObject);
                // Keep the existing ID when adding an Udon behaviour to an existing fixture.
                pair.SerializedTypeNames=NetworkIDAssignment.GetSerializedTypes(pair.gameObject);
                UnityEngine.Debug.Log("Updated network types on "+pair.gameObject.name+" (ID "+pair.ID+")");
                changed=true;
            }
            if(changed)Record(descriptor);
            return changed;
        }
    }
}
