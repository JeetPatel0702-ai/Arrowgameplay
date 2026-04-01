using UnityEngine;
using System;
using ArrowEscape.Data;
using ArrowEscape.Core;

namespace ArrowEscape.Monetization
{
    /// <summary>
    /// Manages advertisement loading and display.
    /// Uses Google AdMob integration stubs.
    /// 
    /// Replace the stub implementations with actual AdMob SDK calls
    /// after importing the Google Mobile Ads Unity plugin.
    /// 
    /// SETUP: Attach to a persistent GameObject.
    /// Configure Ad Unit IDs in Constants.cs.
    /// </summary>
    public class AdManager : MonoBehaviour
    {
        public static AdManager Instance { get; private set; }

        [Header("Settings")]
        [SerializeField] private bool adsEnabled = true;
        [SerializeField] private bool testMode = true;

        [Header("State")]
        [SerializeField] private int levelsSinceInterstitial;
        [SerializeField] private bool bannerVisible;

        // ── Callbacks ──
        public event Action OnRewardedAdCompleted;
        public event Action OnRewardedAdFailed;
        public event Action OnInterstitialClosed;

        // ── Ad Loaded States ──
        private bool interstitialReady;
        private bool rewardedReady;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            // Check if ads should be disabled
            if (GameManager.Instance?.PlayerData?.adsRemoved == true)
            {
                adsEnabled = false;
                return;
            }

            InitializeAds();
        }

        // ═══════════════════════════════════════════════════════════
        //  INITIALIZATION
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Initialize the ad SDK.
        /// STUB: Replace with actual AdMob initialization.
        /// </summary>
        private void InitializeAds()
        {
            if (!adsEnabled) return;

            Debug.Log("[AdManager] Initializing ads...");

            // ── AdMob Initialization ──
            // MobileAds.Initialize(initStatus =>
            // {
            //     Debug.Log("[AdManager] AdMob initialized.");
            //     LoadInterstitial();
            //     LoadRewarded();
            //     ShowBanner();
            // });

            // Stub: mark as ready
            interstitialReady = true;
            rewardedReady = true;
        }

        // ═══════════════════════════════════════════════════════════
        //  BANNER AD
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Show banner ad at bottom of screen.
        /// </summary>
        public void ShowBanner()
        {
            if (!adsEnabled) return;

            Debug.Log("[AdManager] Showing banner ad");
            bannerVisible = true;

            // ── AdMob Banner ──
            // BannerView bannerView = new BannerView(
            //     Constants.AdMobBannerIdAndroid,
            //     AdSize.Banner,
            //     AdPosition.Bottom
            // );
            // bannerView.LoadAd(new AdRequest.Builder().Build());
        }

        /// <summary>
        /// Hide banner ad.
        /// </summary>
        public void HideBanner()
        {
            bannerVisible = false;
            Debug.Log("[AdManager] Hiding banner ad");
        }

        // ═══════════════════════════════════════════════════════════
        //  INTERSTITIAL AD
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Load an interstitial ad for later display.
        /// </summary>
        private void LoadInterstitial()
        {
            Debug.Log("[AdManager] Loading interstitial...");
            interstitialReady = true;

            // ── AdMob Interstitial ──
            // InterstitialAd.Load(
            //     Constants.AdMobInterstitialIdAndroid,
            //     new AdRequest.Builder().Build(),
            //     (ad, error) =>
            //     {
            //         interstitialReady = error == null;
            //     }
            // );
        }

        /// <summary>
        /// Show interstitial if it's been enough levels.
        /// Called automatically on level complete.
        /// </summary>
        public void TryShowInterstitial()
        {
            if (!adsEnabled) return;

            levelsSinceInterstitial++;
            if (levelsSinceInterstitial < Constants.InterstitialFrequency) return;

            if (interstitialReady)
            {
                levelsSinceInterstitial = 0;
                ShowInterstitial();
            }
        }

        private void ShowInterstitial()
        {
            Debug.Log("[AdManager] Showing interstitial ad");
            interstitialReady = false;

            // After showing, load next one
            // interstitialAd.Show();
            // LoadInterstitial();

            OnInterstitialClosed?.Invoke();
        }

        // ═══════════════════════════════════════════════════════════
        //  REWARDED VIDEO AD
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Load a rewarded video ad.
        /// </summary>
        private void LoadRewarded()
        {
            Debug.Log("[AdManager] Loading rewarded video...");
            rewardedReady = true;

            // ── AdMob Rewarded ──
            // RewardedAd.Load(
            //     Constants.AdMobRewardedIdAndroid,
            //     new AdRequest.Builder().Build(),
            //     (ad, error) =>
            //     {
            //         rewardedReady = error == null;
            //     }
            // );
        }

        /// <summary>
        /// Show a rewarded video ad. Calls OnRewardedAdCompleted on success.
        /// </summary>
        public void ShowRewardedAd(Action onComplete = null, Action onFailed = null)
        {
            if (!rewardedReady)
            {
                Debug.Log("[AdManager] Rewarded ad not ready");
                onFailed?.Invoke();
                OnRewardedAdFailed?.Invoke();
                return;
            }

            Debug.Log("[AdManager] Showing rewarded video");

            // STUB: Simulate successful watch
            // In production, use:
            // rewardedAd.Show(reward =>
            // {
            //     onComplete?.Invoke();
            //     OnRewardedAdCompleted?.Invoke();
            //     LoadRewarded();
            // });

            // Stub: immediately reward
            rewardedReady = false;
            onComplete?.Invoke();
            OnRewardedAdCompleted?.Invoke();

            // Reload next ad
            LoadRewarded();
        }

        /// <summary>
        /// Check if a rewarded ad is ready to show.
        /// </summary>
        public bool IsRewardedAdReady()
        {
            return adsEnabled && rewardedReady;
        }

        // ═══════════════════════════════════════════════════════════
        //  STATE
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Disable all ads (after purchase).
        /// </summary>
        public void DisableAds()
        {
            adsEnabled = false;
            HideBanner();
            Debug.Log("[AdManager] All ads disabled.");
        }

        /// <summary>
        /// Re-enable ads (for testing).
        /// </summary>
        public void EnableAds()
        {
            adsEnabled = true;
            InitializeAds();
        }
    }
}
