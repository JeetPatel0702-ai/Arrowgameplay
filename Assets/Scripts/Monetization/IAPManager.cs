using UnityEngine;
using System;
using ArrowEscape.Core;
using ArrowEscape.Data;

namespace ArrowEscape.Monetization
{
    /// <summary>
    /// In-App Purchase manager using Unity IAP stubs.
    /// Replace stubs with actual Unity IAP integration.
    /// 
    /// Products:
    /// - Remove Ads (₹199 / $2.99)
    /// - Hint Packs (S/M/L)
    /// - Premium Pass (₹499 / $6.99)
    /// - Level Skip (consumable)
    /// - Coin Packs (S/M/L)
    /// </summary>
    public class IAPManager : MonoBehaviour
    {
        public static IAPManager Instance { get; private set; }

        // ── Product IDs ──
        public const string PRODUCT_REMOVE_ADS    = "com.arrowescape.removeads";
        public const string PRODUCT_HINT_PACK_S   = "com.arrowescape.hints_20";
        public const string PRODUCT_HINT_PACK_M   = "com.arrowescape.hints_100";
        public const string PRODUCT_HINT_PACK_L   = "com.arrowescape.hints_unlimited";
        public const string PRODUCT_PREMIUM_PASS  = "com.arrowescape.premium";
        public const string PRODUCT_LEVEL_SKIP    = "com.arrowescape.levelskip";
        public const string PRODUCT_COIN_PACK_S   = "com.arrowescape.coins_500";
        public const string PRODUCT_COIN_PACK_M   = "com.arrowescape.coins_2000";
        public const string PRODUCT_COIN_PACK_L   = "com.arrowescape.coins_5000";

        // ── Events ──
        public event Action<string> OnPurchaseComplete;  // productId
        public event Action<string> OnPurchaseFailed;    // productId
        public event Action OnRestoreComplete;

        [Header("Debug")]
        [SerializeField] private bool debugMode = true;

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
            InitializeIAP();
        }

        // ═══════════════════════════════════════════════════════════
        //  INITIALIZATION
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Initialize Unity IAP.
        /// STUB: Replace with actual Unity IAP initialization.
        /// </summary>
        private void InitializeIAP()
        {
            Debug.Log("[IAPManager] Initializing IAP...");

            // ── Unity IAP Setup ──
            // var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
            // builder.AddProduct(PRODUCT_REMOVE_ADS, ProductType.NonConsumable);
            // builder.AddProduct(PRODUCT_HINT_PACK_S, ProductType.Consumable);
            // builder.AddProduct(PRODUCT_HINT_PACK_M, ProductType.Consumable);
            // builder.AddProduct(PRODUCT_HINT_PACK_L, ProductType.NonConsumable);
            // builder.AddProduct(PRODUCT_PREMIUM_PASS, ProductType.NonConsumable);
            // builder.AddProduct(PRODUCT_LEVEL_SKIP, ProductType.Consumable);
            // builder.AddProduct(PRODUCT_COIN_PACK_S, ProductType.Consumable);
            // builder.AddProduct(PRODUCT_COIN_PACK_M, ProductType.Consumable);
            // builder.AddProduct(PRODUCT_COIN_PACK_L, ProductType.Consumable);
            // UnityPurchasing.Initialize(this, builder);
        }

        // ═══════════════════════════════════════════════════════════
        //  PURCHASE
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Initiate purchase of a product.
        /// </summary>
        public void Purchase(string productId)
        {
            Debug.Log($"[IAPManager] Purchasing: {productId}");

            if (debugMode)
            {
                // Simulate success in debug mode
                ProcessPurchase(productId);
                return;
            }

            // ── Unity IAP ──
            // storeController.InitiatePurchase(productId);
        }

        /// <summary>
        /// Process a successful purchase. Grant the item.
        /// </summary>
        private void ProcessPurchase(string productId)
        {
            Debug.Log($"[IAPManager] Purchase successful: {productId}");
            var save = FindObjectOfType<SaveManager>();

            switch (productId)
            {
                case PRODUCT_REMOVE_ADS:
                    save?.SetAdsRemoved(true);
                    AdManager.Instance?.DisableAds();
                    break;

                case PRODUCT_HINT_PACK_S:
                    save?.AddHints(20);
                    break;

                case PRODUCT_HINT_PACK_M:
                    save?.AddHints(100);
                    break;

                case PRODUCT_HINT_PACK_L:
                    save?.SetUnlimitedHints(true);
                    break;

                case PRODUCT_PREMIUM_PASS:
                    save?.SetPremiumPass(true);
                    AdManager.Instance?.DisableAds();
                    break;

                case PRODUCT_LEVEL_SKIP:
                    GameManager.Instance?.SkipLevel();
                    break;

                case PRODUCT_COIN_PACK_S:
                    GameManager.Instance?.PlayerData?.AddCoins(500);
                    save?.Save();
                    break;

                case PRODUCT_COIN_PACK_M:
                    GameManager.Instance?.PlayerData?.AddCoins(2000);
                    save?.Save();
                    break;

                case PRODUCT_COIN_PACK_L:
                    GameManager.Instance?.PlayerData?.AddCoins(5000);
                    save?.Save();
                    break;
            }

            OnPurchaseComplete?.Invoke(productId);
        }

        /// <summary>
        /// Restore previous non-consumable purchases (iOS requirement).
        /// </summary>
        public void RestorePurchases()
        {
            Debug.Log("[IAPManager] Restoring purchases...");

            // ── Unity IAP ──
            // extensionProvider.GetExtension<IAppleExtensions>().RestoreTransactions(
            //     (result) => { OnRestoreComplete?.Invoke(); }
            // );

            // Stub: just invoke complete
            OnRestoreComplete?.Invoke();
        }

        /// <summary>
        /// Get the localized price string for a product.
        /// </summary>
        public string GetPriceString(string productId)
        {
            // ── Unity IAP ──
            // return storeController.products.WithID(productId).metadata.localizedPriceString;

            // Stub prices
            return productId switch
            {
                PRODUCT_REMOVE_ADS   => "₹199",
                PRODUCT_HINT_PACK_S  => "₹49",
                PRODUCT_HINT_PACK_M  => "₹149",
                PRODUCT_HINT_PACK_L  => "₹299",
                PRODUCT_PREMIUM_PASS => "₹499",
                PRODUCT_LEVEL_SKIP   => "₹19",
                PRODUCT_COIN_PACK_S  => "₹29",
                PRODUCT_COIN_PACK_M  => "₹99",
                PRODUCT_COIN_PACK_L  => "₹199",
                _ => "???"
            };
        }
    }
}
