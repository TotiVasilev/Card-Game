using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using UnityEngine;

// Where two players find each other. The code a player gives to a friend belongs to this place, and the place knows the
// door of the host's room. Phones close that room when the player looks at another app, for example to send the code.
// When they are back they open a new room, and only the door changes. The code stays the same.
public class MeetingPlace {
    const string Door = "door";
    // The service forgets places without a sign of life.
    const float BeatEvery = 15;

    public string Code { get; private set; }
    // Whether somebody is on the way to a new door already.
    public bool Busy { get; set; }

    string id, freshDoor;
    bool mine, closed;
    float nextBeat;

    // Nobody needs an account. The service only gives every copy of the game a number. Hosts and guests have different
    // ones, so that two games on the same computer can play with each other.
    public static async Task SignIn(bool host) {
        if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
        var account = AuthenticationService.Instance;
        string profile = host ? "default" : "guest";
        if (account.Profile != profile) {
            if (account.IsSignedIn) account.SignOut();
            account.SwitchProfile(profile);
        }
        if (!account.IsSignedIn) await account.SignInAnonymouslyAsync();
    }

    static Dictionary<string, DataObject> Sign(string door) => new Dictionary<string, DataObject> { [Door] = new DataObject(DataObject.VisibilityOptions.Member, door) };

    // ---------- For the host ----------

    public async Task Open(string door) {
        mine = true;
        var place = await LobbyService.Instance.CreateLobbyAsync("Card Game", 2, new CreateLobbyOptions { IsPrivate = true, Data = Sign(door) });
        Code = place.LobbyCode;
        Keep(place);
    }

    public async Task ChangeDoor(string door) => await LobbyService.Instance.UpdateLobbyAsync(id, new UpdateLobbyOptions { Data = Sign(door) });

    // Call this every frame.
    public async void Beat() {
        if (!mine || id == null || closed || Time.realtimeSinceStartup < nextBeat) return;
        nextBeat = Time.realtimeSinceStartup + BeatEvery;
        try { await LobbyService.Instance.SendHeartbeatPingAsync(id); }
        catch (Exception) { /* The next one may get through. */ }
    }

    // ---------- For the guest ----------

    public async Task Find(string code) {
        await SignIn(false);
        try { Keep(await LobbyService.Instance.JoinLobbyByCodeAsync(code)); }
        catch (LobbyServiceException error) when (error.Reason == LobbyExceptionReason.LobbyConflict) {
            // This player has been there before.
            foreach (string known in await LobbyService.Instance.GetJoinedLobbiesAsync()) {
                var place = await LobbyService.Instance.GetLobbyAsync(known);
                if (place.LobbyCode == code) { Keep(place); return; }
            }
            throw;
        }
    }

    public async Task<string> FindDoor() {
        string door = freshDoor;
        freshDoor = null;
        return door ?? (await LobbyService.Instance.GetLobbyAsync(id)).Data[Door].Value;
    }

    // ---------- Leaving ----------

    void Keep(Lobby place) {
        id = place.Id;
        if (!mine) freshDoor = place.Data[Door].Value;
        nextBeat = Time.realtimeSinceStartup + BeatEvery;
        // It was closed while it was still being opened.
        if (closed) Leave();
    }

    public void Close() {
        if (closed) return;
        closed = true;
        if (id != null) Leave();
    }

    async void Leave() {
        try {
            if (mine) await LobbyService.Instance.DeleteLobbyAsync(id);
            else await LobbyService.Instance.RemovePlayerAsync(id, AuthenticationService.Instance.PlayerId);
        } catch (Exception) { /* It disappears by itself later. */ }
    }

    // Whether the place itself is gone, and not just hard to reach.
    public static bool IsGone(Exception error) => error is LobbyServiceException lobby
        && (lobby.Reason == LobbyExceptionReason.LobbyNotFound || lobby.Reason == LobbyExceptionReason.EntityNotFound || lobby.Reason == LobbyExceptionReason.Forbidden);
}
