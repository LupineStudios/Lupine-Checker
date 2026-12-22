using System;
using System.Text;
using System.Threading.Tasks;
using BepInEx.Logging;
using GorillaNetworking;
using GorillaTagScripts;
using Photon.Pun;
using ReportReason = GorillaPlayerLineButton.ButtonType;

namespace Lupinechecker
{
    internal sealed class RoomActions
    {
        private const int HopAttempts = 3;

        private readonly ManualLogSource _log;

        public RoomActions(ManualLogSource log) => _log = log;

        public bool IsBusy { get; private set; }

        public static bool InRoom => NetworkSystem.Instance != null && NetworkSystem.Instance.InRoom && PhotonNetwork.CurrentRoom != null;

        public static string? DescribeRoom()
        {
            if (!InRoom)
                return null;

            NetworkSystem network = NetworkSystem.Instance;
            GorillaGameManager game = GorillaGameManager.instance;
            NetPlayer host = network.MasterClient;
            return new StringBuilder()
                .Append("Code: ").AppendLine(network.RoomName)
                .Append("Type: ").AppendLine(network.SessionIsPrivate ? "Private" : "Public")
                .Append("Players: ").Append(PhotonNetwork.CurrentRoom.PlayerCount).Append(" / ")
                .AppendLine(PhotonNetwork.CurrentRoom.MaxPlayers.ToString())
                .Append("Mode: ").AppendLine(game != null ? game.GameModeName() : "Unknown")
                .Append("Host: ").AppendLine(host == null ? "Unknown" : host.IsLocal ? "You" : host.NickName)
                .Append("Region: ").AppendLine(network.CurrentRegion)
                .Append("Ping: ").Append(PhotonNetwork.GetPing()).AppendLine(" ms")
                .ToString();
        }

        public async void Leave() => await Run("leave the room", LeaveRoom);

        public async void Hop() => await Run("hop lobbies", async () =>
        {
            PhotonNetworkController controller = PhotonNetworkController.Instance;
            string oldRoom = InRoom ? NetworkSystem.Instance.RoomName : "";
            GorillaNetworkJoinTrigger trigger = controller.currentJoinTrigger;
            if (trigger == null || trigger == controller.privateTrigger)
                trigger = GorillaComputer.instance.GetJoinTriggerForZone(GorillaTagger.Instance.offlineVRRig.zoneEntity.currentZone.ToString());
            if (trigger == null)
                trigger = GorillaComputer.instance.GetJoinTriggerForZone("forest");
            if (trigger == null)
                throw new InvalidOperationException("the game has no public lobby to join from here");

            for (int attempt = 0; attempt < HopAttempts; attempt++)
            {
                await LeaveRoom();
                await WaitUntil(() => NetworkSystem.Instance.netState == NetSystemState.Idle);
                controller.AttemptToJoinPublicRoom(trigger, JoinType.Solo);
                await WaitUntil(() => InRoom);
                if (InRoom && NetworkSystem.Instance.RoomName != oldRoom)
                    return;
            }

            if (!InRoom)
                _log.LogWarning("Lobby hop did not find a room to join.");
        });

        public static bool IsMuted(TrackedPlayer player) => player.Container.IsMutedFor(RigContainer.MuteReason.Manual);

        public void ToggleMute(TrackedPlayer player) => Try("mute", () =>
        {
            bool mute = !IsMuted(player);
            GorillaPlayerScoreboardLine? line = FindLine(player);
            if (line != null)
            {
                line.PressButton(mute, ReportReason.Mute);
                line.muteButton.isOn = mute;
                line.muteButton.UpdateColor();
            }
            else
            {
                UnityEngine.PlayerPrefs.SetInt(player.NetPlayer.UserId, mute ? 1 : 0);
                UnityEngine.PlayerPrefs.Save();
                GorillaScoreboardTotalUpdater.ReportMute(player.NetPlayer, mute ? 1 : 0);
            }

            player.Container.hasManualMute = true;
            player.Container.SetMuted(RigContainer.MuteReason.Manual, mute);
        });

        public void Report(TrackedPlayer player, ReportReason reason) => Try("report", () =>
        {
            if (!player.Reported.Add(reason))
                return;

            GorillaPlayerScoreboardLine? line = FindLine(player);
            if (line != null)
                line.SetReportState(false, reason);
            else
                GorillaPlayerScoreboardLine.ReportPlayer(player.NetPlayer.UserId, reason, player.NetPlayer.NickName);
            _log.LogInfo($"Reported {player.Name} for {reason}");
        });

        public static bool IsFriend(TrackedPlayer player) =>
            FriendSystem.Instance != null && FriendSystem.Instance.CheckFriendshipWithPlayer(player.PhotonPlayer.ActorNumber);

        public void AddFriend(TrackedPlayer player) => Try("add a friend", () =>
        {
            if (player.FriendRequested || FriendSystem.Instance == null)
                return;

            player.FriendRequested = true;
            GTZone zone = GorillaTagger.Instance.offlineVRRig.zoneEntity.currentZone;
            FriendSystem.Instance.SendFriendRequest(player.NetPlayer, zone, (_, __, ___, success) =>
            {
                player.FriendRequested = success;
                _log.LogInfo($"Friend request to {player.Name}: {(success ? "sent" : "failed")}");
            });
        });

        private static GorillaPlayerScoreboardLine? FindLine(TrackedPlayer player)
        {
            foreach (GorillaPlayerScoreboardLine line in GorillaScoreboardTotalUpdater.allScoreboardLines)
            {
                if (line != null && line.linePlayer == player.NetPlayer && line.playerVRRig != null && line.muteButton != null)
                    return line;
            }

            return null;
        }

        private static async Task LeaveRoom()
        {
            FriendshipGroupDetection party = FriendshipGroupDetection.Instance;
            if (party != null && party.IsInParty)
            {
                party.LeaveParty();
                await Task.Delay(1000);
            }

            if (NetworkSystem.Instance.InRoom)
                await NetworkSystem.Instance.ReturnToSinglePlayer();
        }

        private static async Task WaitUntil(Func<bool> condition)
        {
            for (int i = 0; i < 60 && !condition(); i++)
                await Task.Delay(250);
        }

        private async Task Run(string what, Func<Task> action)
        {
            if (IsBusy)
                return;

            IsBusy = true;
            try
            {
                await action();
            }
            catch (Exception e)
            {
                _log.LogError($"Could not {what}: {e}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void Try(string what, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                _log.LogError($"Could not {what}: {e}");
            }
        }
    }
}
