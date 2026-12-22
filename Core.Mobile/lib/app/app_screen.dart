import 'package:gymhive/l10n/generated/app_localizations.dart';

/// The screens that have a route but no page yet, and the name each shows.
/// Delete a value when its feature page replaces the placeholder.
enum AppScreen {
  postDetail,
  challengeList,
  challengeDetail,
  gymShop,
  productDetail,
  reserveProduct,
  aiBookingRequests,
  aiBuddySuggestions,
  directChat,
  findPartners,
  memberProfile,
  trainTogether,
  partnerRequests,
  myPartnership,
  pointsHistory,
  badges,
  myReservations,
  membership,
  staffShortcuts,
  createContent,
  mediaUpload,
  reels,
  story,
  storyViewers;

  /// The screen's name in the language of [l10n].
  String title(AppLocalizations l10n) => switch (this) {
    AppScreen.postDetail => l10n.screenPostDetail,
    AppScreen.challengeList => l10n.screenChallengeList,
    AppScreen.challengeDetail => l10n.screenChallengeDetail,
    AppScreen.gymShop => l10n.screenGymShop,
    AppScreen.productDetail => l10n.screenProductDetail,
    AppScreen.reserveProduct => l10n.screenReserveProduct,
    AppScreen.aiBookingRequests => l10n.screenAiBookingRequests,
    AppScreen.aiBuddySuggestions => l10n.screenAiBuddySuggestions,
    AppScreen.directChat => l10n.screenDirectChat,
    AppScreen.findPartners => l10n.screenFindPartners,
    AppScreen.memberProfile => l10n.screenMemberProfile,
    AppScreen.trainTogether => l10n.screenTrainTogether,
    AppScreen.partnerRequests => l10n.screenPartnerRequests,
    AppScreen.myPartnership => l10n.screenMyPartnership,
    AppScreen.pointsHistory => l10n.screenPointsHistory,
    AppScreen.badges => l10n.screenBadges,
    AppScreen.myReservations => l10n.screenMyReservations,
    AppScreen.membership => l10n.screenMembership,
    AppScreen.staffShortcuts => l10n.screenStaffShortcuts,
    AppScreen.createContent => l10n.screenCreateContent,
    AppScreen.mediaUpload => l10n.screenMediaUpload,
    AppScreen.reels => l10n.screenReels,
    AppScreen.story => l10n.screenStory,
    AppScreen.storyViewers => l10n.screenStoryViewers,
  };
}
