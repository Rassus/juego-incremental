using Incremental.Backend.Session;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Incremental.Frontend.UI
{
    public sealed class LobbyPlayerCardView : MonoBehaviour
    {
        [SerializeField] private Image avatarImage;
        [SerializeField] private TMP_Text playerNameText;
        [SerializeField] private TMP_Text roleText;
        [SerializeField] private Sprite placeholderAvatar;

        public void SetMember(LobbyMemberInfo member)
        {
            if (member == null || avatarImage == null ||
                playerNameText == null || roleText == null)
            {
                Debug.LogError(
                    "LobbyPlayerCardView requiere miembro, imagen, nombre y etiqueta de rol asignados.",
                    this);
                return;
            }

            avatarImage.sprite = member.Avatar != null ? member.Avatar : placeholderAvatar;
            playerNameText.text = member.DisplayName;
            roleText.text =
                $"{(member.IsHost ? "Host" : "Invitado")} · {(member.IsReady ? "Listo" : "No listo")}";
        }

        public void SetEmptySlot()
        {
            if (avatarImage == null || playerNameText == null || roleText == null)
            {
                Debug.LogError(
                    "LobbyPlayerCardView requiere imagen, nombre y etiqueta de rol asignados.",
                    this);
                return;
            }

            avatarImage.sprite = placeholderAvatar;
            playerNameText.text = "Espacio disponible";
            roleText.text = "Plaza libre";
        }
    }
}
