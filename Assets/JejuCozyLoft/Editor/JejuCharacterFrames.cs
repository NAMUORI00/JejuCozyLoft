using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using VRC.SDK3.Components;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitCharacterPrintViewers()
        {
            var names = new[] { "ConsolePictureFrame", "AmberAvatarPortraitFrame", "SageAvatarPortraitFrame",
                                "KitchenPictureFrame", "ComputerDeskPicture", "StylerKeepsake", "AtticReadingDeskPrint" };
            const string viewLabel = "보기";
            bool changed = false;
            foreach (string name in names) {
                var frame = T(name);
                var existing = frame.Find("PhotoGrip");
                if (existing) {
                    var current = existing.GetComponent<VRCPickup>();
                    if (current.InteractionText != viewLabel) {
                        current.InteractionText = viewLabel;
                        Record(current);
                        changed = true;
                    }
                    continue;
                }
                var art = frame.Find("InclinedFrame/OriginalIllustration");
                var source = art.GetComponent<MeshRenderer>().sharedMaterial;
                var grip = New("PhotoGrip", art.position, frame);
                grip.rotation = art.rotation;
                grip.gameObject.layer = LayerMask.NameToLayer("Pickup");
                var collider = grip.gameObject.AddComponent<BoxCollider>();
                collider.isTrigger = true;
                collider.size = V(art.localScale.x + .012f, art.localScale.y + .012f, .024f);
                var body = grip.gameObject.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;

                var pickup = grip.gameObject.AddComponent<VRCPickup>();
                pickup.version = VRCPickup.Version.Version_1_1;
                pickup.AutoHold = VRCPickup.AutoHoldMode.No;
                pickup.allowManipulationWhenEquipped = false;
                pickup.proximity = 1.35f;
                pickup.InteractionText = viewLabel;
                bool secret = name == "StylerKeepsake";
                pickup.pickupable = !secret;

                const string path = F + "HeldCharacterPrint.mat";
                var paper = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!paper) {
                    paper = new Material(Shader.Find("Jeju/Held Character Print"));
                    AssetDatabase.CreateAsset(paper, path);
                }
                // Use one shared material. Each local grip supplies its own original image on demand.
                var card = Shape(name + "Closeup", art.position, Vector3.one, paper, false, PrimitiveType.Quad);
                var renderer = card.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.allowOcclusionWhenDynamic = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                card.SetActive(false);

                var behaviour = grip.gameObject.AddUdonSharpComponent<JejuCharacterPrint>();
                behaviour.grip = pickup;
                behaviour.originalPrint = art;
                behaviour.preview = renderer;
                behaviour.artwork = source.mainTexture;
                behaviour.aspect = art.localScale.x / art.localScale.y;
                behaviour.onHiddenShelf = secret;
                if (secret) behaviour.shelfEyeHeight = source.GetFloat("_ShelfHeight") + .006f;
                Sync(behaviour);
                changed = true;
            }
            return changed;
        }
    }
}
