using UnityEngine;
using UnityEngine.UI;

namespace FtkUi
{
    // Use the game's inventory framing, but never borrow its live PaperDoll or Item camera.
    internal sealed class PartyPreview : MonoBehaviour
    {
        private RawImage image;
        private OffscreenCamera stream;
        private CharacterEventListener avatar;
        private string cameraId;
        private Texture2D snapshot;

        internal static PartyPreview Create(RawImage image, int index)
        {
            var view = image.gameObject.AddComponent<PartyPreview>();
            view.cameraId = "BetterUI.Party" + index;
            view.image = image;
            image.texture = null;
            return view;
        }

        private bool StartCamera()
        {
            if (!OffscreenCamManager.Instance || !FTKHub.Instance)
                return false;
            var size = image.rectTransform.rect;
            int aa = FTKHub.Instance.m_OffscreenAA;
            stream = OffscreenCamManager.Instance.GetOSC(cameraId, (int)size.width * aa, (int)size.height * aa);
            return stream;
        }

        internal void Character(CharacterOverworld player, bool changed)
        {
            if (!isActiveAndEnabled || (!changed && stream && avatar && avatar == player.m_Avatar))
                return;
            StopPreview();
            if (player.m_Avatar && StartCamera())
            {
                avatar = player.m_Avatar;
                stream.SetTargetObject(avatar, "InventoryCam", CharacterEventListener.DisplayLayer.Inventory, 0, false);
                Display();
                return;
            }
            var hud = player.m_UIPlayMainHud;
            image.texture = hud && hud.m_Portrait ? hud.m_Portrait.texture : null;
            image.enabled = image.texture;
        }

        private void Display()
        {
            image.texture = stream.StartRenderStream(image);
            image.enabled = image.texture;
            // In snapshot mode StartRenderStream allocates this texture on the RawImage.
            // Regular RenderTextures are owned and reused by OffscreenCamManager.
            snapshot = image.texture as Texture2D;
        }

        private void OnDisable() => StopPreview();

        private void StopPreview()
        {
            avatar = null;
            if (stream)
                stream.StopStream();
            stream = null;
            if (image)
            {
                image.enabled = false;
                image.texture = null;
            }
            if (snapshot)
                Destroy(snapshot);
            snapshot = null;
        }
    }
}
