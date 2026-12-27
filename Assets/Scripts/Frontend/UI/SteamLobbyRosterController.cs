using System.Collections.Generic;
using Incremental.Backend.Host;
using Incremental.Backend.Session;
using TMPro;
using UnityEngine;

namespace Incremental.Frontend.UI
{
    public sealed class SteamLobbyRosterController : MonoBehaviour
    {
        [SerializeField] private Transform memberContainer;
        [SerializeField] private LobbyPlayerCardView memberCardPrefab;
        [SerializeField] private TMP_Text emptyStateText;

        private readonly List<LobbyPlayerCardView> memberCards = new List<LobbyPlayerCardView>();
        private ILobbyService lobbyService;

        private void Start()
        {
            if (memberContainer == null || memberCardPrefab == null || emptyStateText == null)
            {
                Debug.LogError(
                    "SteamLobbyRosterController requiere Content, prefab de miembro y texto de estado asignados.",
                    this);
                enabled = false;
                return;
            }

            if (GameBackendHost.Instance == null || GameBackendHost.Instance.Lobby == null)
            {
                Debug.LogError("GameBackendHost o el servicio de lobby no está disponible.", this);
                enabled = false;
                return;
            }

            lobbyService = GameBackendHost.Instance.Lobby;
            lobbyService.MembersChanged += RefreshMembers;
            RefreshMembers();
        }

        private void OnDestroy()
        {
            if (lobbyService != null)
                lobbyService.MembersChanged -= RefreshMembers;

            ClearMemberCards();
        }

        private void RefreshMembers()
        {
            if (lobbyService == null || memberContainer == null || emptyStateText == null)
                return;

            ClearMemberCards();
            var members = lobbyService.Members;
            if (!lobbyService.IsInLobby)
            {
                emptyStateText.gameObject.SetActive(true);
                emptyStateText.text = "Crea o acepta una invitación a una sala Steam.";
                return;
            }

            emptyStateText.gameObject.SetActive(false);
            for (var index = 0; index < SessionConfig.MaxPlayers; index++)
            {
                var memberCard = Instantiate(memberCardPrefab, memberContainer);
                if (index < members.Count)
                    memberCard.SetMember(members[index]);
                else
                    memberCard.SetEmptySlot();

                memberCards.Add(memberCard);
            }
        }

        private void ClearMemberCards()
        {
            for (var index = 0; index < memberCards.Count; index++)
            {
                if (memberCards[index] != null)
                    Destroy(memberCards[index].gameObject);
            }

            memberCards.Clear();
        }
    }
}
