using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;

namespace GaloIrlanda.Api.Common.Localization;

/// <summary>
/// Textos que a API devolve ou envia, em <c>Texts.resx</c> (português) e <c>Texts.en.resx</c> (ADR 0031),
/// no idioma de <see cref="CultureInfo.CurrentUICulture"/>. Texto novo entra nos dois arquivos e aqui.
/// </summary>
public static class Texts
{
    public static readonly ResourceManager Resources = new(typeof(Texts));

    public static string RequestBodyMissing => Get();
    public static string EircodeInvalid => Get();
    public static string ApplePurchaseInvalid => Get();
    public static string ApplePurchaseNotYours => Get();
    public static string ApplePurchaseExpired => Get();
    public static string ShopNoPost => Get();
    public static string ShopTooHeavy => Get();
    public static string ShopRateRepeated => Get();
    public static string ShopItemUnavailable => Get();
    public static string ShopOutOfStock => Get();
    public static string ShopTooManyCheckouts => Get();
    public static string ShopShipping => Get();
    public static string ShopNotBatchProduct => Get();
    public static string ShopBatchDateInPast => Get();
    public static string ShopBatchAlreadyOpen => Get();
    public static string ShopBatchNotOpen => Get();
    public static string ShopBatchAlreadyExtended => Get();
    public static string ShopOrderState => Get();
    public static string DeletionPendingOrder => Get();
    public static string RequestInvalid => Get();
    public static string ConflictChanged => Get();
    public static string ConflictDuplicate => Get();
    public static string ConflictInUse => Get();
    public static string PhoneInvalid => Get();
    public static string CityNotFound => Get();
    public static string HumanCheckFailed => Get();
    public static string SignupUnavailable => Get();
    public static string EmailUnavailable => Get();
    public static string SignupSent => Get();
    public static string SignupLinkInvalid => Get();
    public static string MagicLinkSent => Get();
    public static string MagicLinkInvalid => Get();
    public static string LinkInvalid => Get();
    public static string ConfirmEmailMismatch => Get();
    public static string DeletionCancelSubscription => Get();
    public static string DeletionOnlyAdmin => Get();
    public static string RsvpClosed => Get();
    public static string RsvpFull => Get();
    public static string PollClosed => Get();
    public static string PollInvalidOption => Get();
    public static string PollMembersOnly => Get();
    public static string PollAlreadyVoted => Get();
    public static string WalletNotReady => Get();
    public static string AppleWalletNotReady => Get();
    public static string AppleWalletDescription => Get();
    public static string PricesUnavailable => Get();
    public static string PaymentNotReady => Get();
    public static string JoinUnavailable => Get();
    public static string EmailHasAccount => Get();
    public static string AlreadyMember => Get();
    public static string PaymentPending => Get();
    public static string PlanUnavailable => Get();
    public static string LanguageInvalid => Get();
    public static string MagicLinkEmailSubject => Get();
    public static string EmailGreeting(object value) => Format(value);
    public static string MagicLinkEmailAction => Get();
    public static string MagicLinkEmailTextAction(object value) => Format(value);
    public static string MagicLinkEmailNote => Get();
    public static string MagicLinkEmailCode(object value) => Format(value);
    public static string SignInCodeInvalid => Get();
    public static string ExternalSignInFailed => Get();
    public static string ExternalSignInLink => Get();
    public static string ExternalSignInEmail => Get();
    public static string ExternalSignInAccount => Get();
    public static string SignupEmailSubject => Get();
    public static string SignupEmailAction => Get();
    public static string SignupEmailTextAction(object value) => Format(value);
    public static string SignupEmailNote => Get();
    public static string WelcomeEmailSubject(object value) => Format(value);
    public static string WelcomeEmailConfirmed(object value) => Format(value);
    public static string WelcomeEmailCard(object value) => Format(value);
    public static string InviteEmailSubject => Get();
    public static string InviteEmailBody(object value) => Format(value);
    public static string PlanMonthly => Get();
    public static string PlanYearly => Get();
    public static string LegalNotice => Get();
    public static string CardTitle => Get();
    public static string CardPassenger => Get();
    public static string CardMemberNumber => Get();
    public static string CardValidUntil => Get();
    public static string CardPlan => Get();
    public static string CardShowAtPub => Get();
    public static string CardFileName => Get();
    public static string WalletLogo => Get();
    public static string WalletSubheader => Get();
    public static string WalletMemberNumberCode(object value) => Format(value);
    public static string WalletMemberNumber => Get();
    public static string WalletFee => Get();
    public static string WalletNotice => Get();
    public static string WalletMemberArea => Get();
    public static string WalletUpToDate => Get();
    public static string WalletEnded => Get();
    public static string WalletPending => Get();
    public static string CodeThreeLetters => Get();
    public static string PhotoNotFound => Get();
    public static string DocumentType => Get();
    public static string DocumentSize => Get();
    public static string DocumentTitle => Get();
    public static string FixtureOnlyMatch => Get();
    public static string FixtureNotFound => Get();
    public static string FixtureTaken => Get();
    public static string MatchNeedsOpponent => Get();
    public static string EventNeedsPlace => Get();
    public static string TakenOverCapacity => Get();
    public static string VenueNotInCity => Get();
    public static string FixtureReadOnly => Get();
    public static string PublicPhotoNeedsAlt => Get();
    public static string PublicPhotoNeedsConsent => Get();
    public static string WallOnlyPublic => Get();
    public static string EventNotFound => Get();
    public static string PhotoType => Get();
    public static string PhotoSize => Get();
    public static string PhotoUnreadable => Get();
    public static string PollClosesAfterOpening => Get();
    public static string PollOptionCount => Get();
    public static string PollEnglishOptionCount => Get();
    public static string PollHasVotes => Get();
    public static string CategoryNotFound => Get();
    public static string HttpsOnly => Get();
    public static string NeedOneAdmin => Get();
    public static string CannotDisableSelf => Get();
    public static string InvitableRole => Get();
    public static string AccountErased => Get();
    public static string UnknownRole => Get();

    private static string Get([CallerMemberName] string key = "") =>
        Resources.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Texto sem tradução: {key}.");

    private static string Format(object value, [CallerMemberName] string key = "") =>
        string.Format(CultureInfo.InvariantCulture, Get(key), value);
}
