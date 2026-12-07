// Royal Candy — AdMob PLACEHOLDER.
// ---------------------------------------------------------------------------
// TODO (before publishing on Google Play):
//   1. In Unity: Window > Package Manager > install "Google Mobile Ads"
//      (com.google.ads.mobile) from the Unity Asset Store / UPM.
//   2. Create a REAL AdMob account, create ad units, and paste the real
//      Ad Unit IDs into the constants below (never commit test IDs to a
//      release build, and never share your account keys).
//   3. Call AdMobManager.Initialise() once at startup, then
//      ShowBanner() / ShowInterstitial() / ShowRewarded(...).
// Until then every method below is a safe no-op that only logs a message,
// so the game runs perfectly with NO ads and NO real ad IDs in the repo.
// ---------------------------------------------------------------------------
using UnityEngine;

namespace RoyalCandy
{
    public class AdMobManager : MonoBehaviour
    {
        // Placeholder values on purpose — replace with real AdMob unit IDs.
        public const string BannerAdUnitId = "ADMOB_BANNER_UNIT_ID_HERE";
        public const string InterstitialAdUnitId = "ADMOB_INTERSTITIAL_UNIT_ID_HERE";
        public const string RewardedAdUnitId = "ADMOB_REWARDED_UNIT_ID_HERE";

        public bool IsInitialised { get; private set; }

        public void Initialise()
        {
            // Real integration point: MobileAds.Initialize(initStatus => {...});
            Debug.Log("[AdMob] Placeholder: SDK not integrated yet. " +
                "See README.md (AdMob section) for setup steps.");
            IsInitialised = false;
        }

        public void ShowBanner()
        {
            Debug.Log("[AdMob] Placeholder: banner would show here after SDK setup.");
        }

        public void HideBanner()
        {
            Debug.Log("[AdMob] Placeholder: banner would hide here after SDK setup.");
        }

        public void ShowInterstitial()
        {
            Debug.Log("[AdMob] Placeholder: interstitial would show here after SDK setup.");
        }

        // Reward callback fires only after a REAL rewarded ad completes.
        // With the placeholder it never grants a reward by itself.
        public void ShowRewarded(System.Action onRewardEarned)
        {
            Debug.Log("[AdMob] Placeholder: rewarded ad not available until SDK setup. " +
                "No reward granted.");
        }
    }
}
