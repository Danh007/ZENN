using System;
using System.Threading.Tasks;

/*
    ICloudSyncService: the cloud half of saving. Sends local changes up and brings the cloud copy down.
    The game saves to the phone as usual. At checkpoints (app paused, scene changed, startup) PushAsync sends the
    save to the cloud; at startup PullAsync brings the cloud copy down before any service loads its data.

    Neither call throws. They return false on any failure (offline, not signed in, timeout) and put the reason in
    LastError. The game keeps playing on the local save, and nothing is lost: the changes stay pending.

    Terms
    - Pull / Push: pull = cloud to phone, push = phone to cloud.
    - Pending changes: changes on the phone that the cloud has not received yet. They survive the app being killed.
    - Checkpoint: a moment worth a network call (app paused, scene changed, startup). Never every coin.
    - BeforePush: an event raised first thing in every push, so anything holding unsaved changes in memory
      (like a level) can write them before the push reads the save.
*/
namespace ZENN.Core
{
    public interface ICloudSyncService
    {
        //=============================================================================================
        // Interface Members
        //=============================================================================================

        //---------------------------Status-------------------------------
        event Action BeforePush;

        bool HasPendingChanges { get; }

        // Why the last pull or push failed; empty after a success
        string LastError { get; }

        //---------------------------Sync Calls-------------------------------
        // Brings the cloud save down into local storage, before services call Load().
        // Runs at startup, and again after the player switches account (then reload the services).
        Task<bool> PullAsync();

        // Sends pending changes to the cloud. Returns true if nothing failed.
        Task<bool> PushAsync();
    }
}