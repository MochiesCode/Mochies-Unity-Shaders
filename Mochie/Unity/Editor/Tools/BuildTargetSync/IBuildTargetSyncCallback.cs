using UnityEngine;

namespace Mochie {

    public interface IBuildTargetSyncCallback {

        void SyncToBuildTarget(Material mat, bool mobile);
    }
}
