import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/app_screen.dart';
import 'package:gymhive/app/app_shell.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/placeholder_page.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/challenges/challenge_page.dart';
import 'package:gymhive/features/challenges/challenges_page.dart';
import 'package:gymhive/features/notifications/notifications_page.dart';
import 'package:gymhive/app/sheet_page.dart';
import 'package:gymhive/app/sign_in_return_provider.dart';
import 'package:gymhive/features/auth/forgot_password_page.dart';
import 'package:gymhive/features/auth/sign_in_page.dart';
import 'package:gymhive/features/auth/sign_up_page.dart';
import 'package:gymhive/features/auth/welcome_page.dart';
import 'package:gymhive/features/assistant/assistant_page.dart';
import 'package:gymhive/features/assistant/escalation_page.dart';
import 'package:gymhive/features/assistant/sources_page.dart';
import 'package:gymhive/features/coach/coach_bookings_page.dart';
import 'package:gymhive/features/badges/badges_page.dart';
import 'package:gymhive/features/coach/coach_page.dart';
import 'package:gymhive/features/coach/coach_plan_page.dart';
import 'package:gymhive/features/chats/chats_page.dart';
import 'package:gymhive/features/chats/direct_chat_page.dart';
import 'package:gymhive/features/chats/general_channel_page.dart';
import 'package:gymhive/features/check_in/check_in_models.dart';
import 'package:gymhive/features/check_in/check_in_page.dart';
import 'package:gymhive/features/check_in/check_in_result_page.dart';
import 'package:gymhive/features/create_post/create_post_page.dart';
import 'package:gymhive/features/create_post/media_upload_page.dart';
import 'package:gymhive/features/explore/explore_page.dart';
import 'package:gymhive/features/gym_directory/gym_directory_page.dart';
import 'package:gymhive/features/gym_directory/gym_profile_page.dart';
import 'package:gymhive/features/gym_directory/my_join_requests_page.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_page.dart';
import 'package:gymhive/features/home/home_page.dart';
import 'package:gymhive/features/invite/invite_page.dart';
import 'package:gymhive/features/join_gym/join_gym_page.dart';
import 'package:gymhive/features/join_gym/join_gym_pending_page.dart';
import 'package:gymhive/features/leaderboard/leaderboard_page.dart';
import 'package:gymhive/features/services/book_session_page.dart';
import 'package:gymhive/features/services/service_detail_page.dart';
import 'package:gymhive/features/services/my_bookings_page.dart';
import 'package:gymhive/features/services/services_page.dart';
import 'package:gymhive/features/leave_gym/leave_gym_page.dart';
import 'package:gymhive/features/report/report_page.dart';
import 'package:gymhive/features/settings/account_security_page.dart';
import 'package:gymhive/features/settings/settings_page.dart';
import 'package:gymhive/features/partners/buddy_suggestions_page.dart';
import 'package:gymhive/features/partners/member_profile_page.dart';
import 'package:gymhive/features/partners/my_partnership_page.dart';
import 'package:gymhive/features/partners/partner_requests_page.dart';
import 'package:gymhive/features/partners/partners_page.dart';
import 'package:gymhive/features/staff_shortcuts/staff_shortcuts_page.dart';
import 'package:gymhive/features/partners/train_together_sheet.dart';
import 'package:gymhive/features/post_detail/post_detail_page.dart';
import 'package:gymhive/features/reels/reels_page.dart';
import 'package:gymhive/features/profile/edit_profile_page.dart';
import 'package:gymhive/features/profile/privacy_page.dart';
import 'package:gymhive/features/points/points_history_page.dart';
import 'package:gymhive/features/points/points_page.dart';
import 'package:gymhive/features/profile/profile_page.dart';
import 'package:gymhive/features/shop/product_page.dart';
import 'package:gymhive/features/shop/reservations_page.dart';
import 'package:gymhive/features/shop/reserve_page.dart';
import 'package:gymhive/features/shop/shop_page.dart';
import 'package:gymhive/features/stories/story_viewers_sheet.dart';
import 'package:gymhive/features/stories/story_page.dart';
import 'package:gymhive/features/verify_email/verify_email_page.dart';
import 'package:gymhive/gallery/gallery_page.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Every path in the app. Use these instead of writing a path in a widget.
///
/// `xPattern` is the route pattern, with `:name` parameters. The method of the
/// same name builds a real path. Parameter names are the API ids.
///
/// Pages inside a tab are opened with `context.go`, so the tab keeps its stack.
/// Full-screen pages (outside the shell) are opened with `context.push`, so
/// back returns to where the member was.
abstract final class AppRoutes {
  // The five tabs.
  static const home = '/home';
  static const explore = '/explore';
  static const checkIn = '/check-in';
  static const chats = '/chats';
  static const profile = '/profile';

  // Home tab.
  static const postPattern = '/home/posts/:postId';
  static String post(String postId) => _fill(postPattern, {'postId': postId});
  static const notifications = '/home/notifications';

  // Explore tab.
  static const challenges = '/explore/challenges';
  static const challengePattern = '/explore/challenges/:challengeId';
  static String challenge(String challengeId) =>
      _fill(challengePattern, {'challengeId': challengeId});
  static const leaderboard = '/explore/leaderboard';
  static const services = '/explore/services';
  static const servicePattern = '/explore/services/:serviceId';
  static String service(String serviceId) =>
      _fill(servicePattern, {'serviceId': serviceId});
  static const bookServicePattern = '/explore/services/:serviceId/book';
  static String bookService(String serviceId) =>
      _fill(bookServicePattern, {'serviceId': serviceId});
  static const shop = '/explore/shop';
  static const shopItemPattern = '/explore/shop/:shopItemId';
  static String shopItem(String shopItemId) =>
      _fill(shopItemPattern, {'shopItemId': shopItemId});
  static const reserveShopItemPattern = '/explore/shop/:shopItemId/reserve';

  /// [quantity] is a query parameter.
  static String reserveShopItem(String shopItemId, {int? quantity}) => Uri(
    path: _fill(reserveShopItemPattern, {'shopItemId': shopItemId}),
    queryParameters: quantity == null ? null : {'quantity': '$quantity'},
  ).toString();

  /// The list of assistant chats, and the way to start a new one.
  static const assistant = '/explore/assistant';
  static const assistantChatPattern = '/explore/assistant/:conversationId';
  static String assistantChat(String conversationId) =>
      _fill(assistantChatPattern, {'conversationId': conversationId});
  static const assistantSourcesPattern =
      '/explore/assistant/:conversationId/sources';

  /// Source excerpts of one answer. [messageId] is the query parameter.
  static String assistantSources(String conversationId, {String? messageId}) =>
      Uri(
        path: _fill(assistantSourcesPattern, {
          'conversationId': conversationId,
        }),
        queryParameters: messageId == null ? null : {'messageId': messageId},
      ).toString();
  static const assistantEscalationPattern =
      '/explore/assistant/:conversationId/escalation';

  /// Ask staff about one question. [messageId] (query parameter) is the
  /// member's question, the one the tapped answer replies to (the contract's
  /// `messageId`).
  static String assistantEscalation(
    String conversationId, {
    required String messageId,
  }) => Uri(
    path: _fill(assistantEscalationPattern, {'conversationId': conversationId}),
    queryParameters: {'messageId': messageId},
  ).toString();
  static const coach = '/explore/coach';
  static const coachPlanPattern = '/explore/coach/plans/:coachPlanId';
  static String coachPlan(String coachPlanId) =>
      _fill(coachPlanPattern, {'coachPlanId': coachPlanId});
  static const coachBookings = '/explore/coach/bookings';
  static String coachBookingsFor(String coachPlanId) => Uri(
    path: coachBookings,
    queryParameters: {'coachPlanId': coachPlanId},
  ).toString();
  static const buddies = '/explore/buddies';

  // Check-in tab.
  // The result of a scan is passed through `extra` (`context.go(path, extra:
  // result)`), never in the path or query, so it never appears in a link. A
  // request without it (a deep link, a restored session) redirects to
  // [checkIn] instead of showing an empty result.
  static const checkInSuccess = '/check-in/success';
  static const checkInRefused = '/check-in/refused';

  // Chats tab.
  static const generalChannel = '/chats/general';
  static const directChatPattern = '/chats/direct/:conversationId';
  static String directChat(String conversationId) =>
      _fill(directChatPattern, {'conversationId': conversationId});
  static const partners = '/chats/partners';
  static const partnerRequests = '/chats/partner-requests';
  static const partnershipPattern = '/chats/partnerships/:partnershipId';
  static String partnership(String partnershipId) =>
      _fill(partnershipPattern, {'partnershipId': partnershipId});

  // Profile tab.
  static const points = '/profile/points';
  static const pointsHistory = '/profile/points/history';
  static const badges = '/profile/badges';
  static const bookings = '/profile/bookings';
  static const bookingPattern = '/profile/bookings/:bookingId';
  static String booking(String bookingId) =>
      _fill(bookingPattern, {'bookingId': bookingId});
  static const reservations = '/profile/reservations';
  static const editProfile = '/profile/edit';
  static const settings = '/profile/settings';
  static const privacy = '/profile/settings/privacy';
  static const security = '/profile/settings/security';
  static const leaveGym = '/profile/settings/leave-gym';
  static const membership = '/profile/membership';

  /// The member's own invite code.
  static const invite = '/profile/invite';

  /// Staff shortcuts. Only staff are shown the entry point.
  static const staff = '/profile/staff';

  // Full-screen pages, outside the shell. Open them with `context.push`.
  static const welcome = '/welcome';
  static const signIn = '/sign-in';
  static const signUp = '/sign-up';
  static const forgotPassword = '/forgot-password';

  /// The public gym directory. It needs no account (see [sessionRedirect]).
  static const directory = '/directory';
  static const directoryGymPattern = '/directory/:gymId';
  static String directoryGym(String gymId) =>
      _fill(directoryGymPattern, {'gymId': gymId});

  /// The member's waiting join requests. Needs an account, not a gym.
  static const joinRequests = '/join-requests';
  static const verifyEmail = '/verify-email';

  /// The notifications without the tabs, for a member who has no gym: that is
  /// how they read what staff decided about a join request.
  static const notices = '/notices';
  static const joinGym = '/join-gym';
  static const joinGymPending = '/join-gym/pending';
  static const gymSwitcher = '/gym-switcher';
  static const createContent = '/create';
  static const mediaUpload = '/create/upload';
  static const reelPattern = '/reels/:postId';
  static String reel(String postId) => _fill(reelPattern, {'postId': postId});
  static const reelCommentsPattern = '/reels/:postId/comments';

  /// The post detail page over the reels viewer. [post] is inside the tab
  /// shell, which cannot be pushed over a full-screen page.
  static String reelComments(String postId) =>
      _fill(reelCommentsPattern, {'postId': postId});
  static const storyPattern = '/stories/:postId';
  static String story(String postId) => _fill(storyPattern, {'postId': postId});
  static const storyViewersPattern = '/stories/:postId/viewers';
  static String storyViewers(String postId) =>
      _fill(storyViewersPattern, {'postId': postId});
  static const memberPattern = '/members/:userId';
  static String member(String userId) =>
      _fill(memberPattern, {'userId': userId});
  static const trainTogetherPattern = '/members/:userId/train-together';
  static String trainTogether(String userId) =>
      _fill(trainTogetherPattern, {'userId': userId});

  /// [type] is the kind of content (post, comment or message) and [targetId]
  /// its id. Both are query parameters.
  static const report = '/report';
  static String reportContent({
    required String type,
    required String targetId,
  }) => Uri(
    path: report,
    queryParameters: {'type': type, 'targetId': targetId},
  ).toString();

  /// Pages every signed-in member may open, with or without a gym.
  static const _accountPaths = {joinRequests, verifyEmail, notices};

  /// Debug builds only.
  static const gallery = '/kit';

  /// Pages the member reaches before the app opens.
  static const _authPaths = {welcome, signIn, signUp, forgotPassword};

  static String _fill(String pattern, Map<String, String> params) {
    var path = pattern;
    params.forEach((name, value) {
      path = path.replaceFirst(':$name', Uri.encodeComponent(value));
    });
    return path;
  }
}

/// Links from outside the app: `gymhive://app/<path>`. Each one redirects to the
/// real page, so the back stack is the tab's own.
abstract final class AppDeepLinks {
  static const scheme = 'gymhive';
  static const host = 'app';
  static const bookingPattern = '/bookings/:bookingId';
  static const postPattern = '/posts/:postId';
}

/// Where the session sends [path], or null to stay.
///
/// Pure so it can be tested without a router.
/// TODO: after sign-in, return to the page the member first asked for.
@visibleForTesting
String? sessionRedirect(SessionState session, String path) {
  if (path == AppRoutes.gallery) return null;
  // The gym directory is public: open to anyone, with or without a gym.
  if (path == AppRoutes.directory ||
      path.startsWith('${AppRoutes.directory}/')) {
    return null;
  }
  final isAuthPath = AppRoutes._authPaths.contains(path);

  if (!session.signedIn) return isAuthPath ? null : AppRoutes.welcome;
  if (AppRoutes._accountPaths.contains(path)) return null;

  switch (session.membershipStatus) {
    case MembershipStatus.none:
      return path == AppRoutes.joinGym ? null : AppRoutes.joinGym;
    case MembershipStatus.pending:
      return path == AppRoutes.joinGymPending ? null : AppRoutes.joinGymPending;
    case MembershipStatus.active:
      // A member may open /join-gym to join a second gym.
      if (isAuthPath || path == AppRoutes.joinGymPending) return AppRoutes.home;
      return null;
  }
}

/// Sends a page that needs a [T] in `extra` back to [AppRoutes.checkIn].
String? _requireCheckInResult<T>(BuildContext context, GoRouterState state) =>
    state.extra is T ? null : AppRoutes.checkIn;

/// A route for a screen whose page is not built yet.
/// [idParam] is a path parameter shown on the page, to prove it arrived.
GoRoute _placeholder(
  String parent,
  String fullPath,
  AppScreen screen, {
  String? idParam,
  List<RouteBase> routes = const [],
}) {
  assert(fullPath.startsWith('$parent/'));
  return GoRoute(
    path: parent.isEmpty ? fullPath : fullPath.substring(parent.length + 1),
    routes: routes,
    builder: (context, state) => PlaceholderPage(
      title: screen.title(AppLocalizations.of(context)),
      detail: idParam == null
          ? null
          : (state.pathParameters[idParam] ??
                state.uri.queryParameters[idParam]),
    ),
  );
}

final routerProvider = Provider<GoRouter>((ref) {
  // Tells the router to run the redirect again when the session changes.
  final sessionChanged = ValueNotifier<int>(0);
  late final GoRouter router;
  ref.listen(sessionProvider, (previous, next) {
    // Signed in from a page open to everyone: go back to it, over the page the
    // new session starts on, so back still works.
    final back = ref.read(signInReturnProvider);
    final target = back.path;
    if (target != null && next.signedIn && !(previous?.signedIn ?? false)) {
      back.path = null;
      router.go(AppRoutes.home);
      unawaited(router.push<void>(target));
      return;
    }
    sessionChanged.value++;
  });

  router = GoRouter(
    initialLocation: AppRoutes.home,
    refreshListenable: sessionChanged,
    redirect: (context, state) =>
        sessionRedirect(ref.read(sessionProvider), state.uri.path),
    routes: [
      if (kDebugMode)
        GoRoute(
          path: AppRoutes.gallery,
          builder: (context, state) => const GalleryPage(),
        ),

      // Links from outside the app (see AppDeepLinks).
      GoRoute(
        path: AppDeepLinks.bookingPattern,
        redirect: (context, state) =>
            AppRoutes.booking(state.pathParameters['bookingId']!),
      ),
      GoRoute(
        path: AppDeepLinks.postPattern,
        redirect: (context, state) =>
            AppRoutes.post(state.pathParameters['postId']!),
      ),

      // The five tabs. Each branch keeps its own page stack.
      // The order must match the destinations in AppShell.
      // Pages that belong to a tab go in its branch.
      StatefulShellRoute.indexedStack(
        builder: (context, state, shell) => AppShell(shell: shell),
        branches: [
          StatefulShellBranch(
            routes: [
              GoRoute(
                path: AppRoutes.home,
                builder: (context, state) => const HomePage(),
                routes: [
                  GoRoute(
                    path: AppRoutes.postPattern.substring(
                      AppRoutes.home.length + 1,
                    ),
                    builder: (context, state) =>
                        PostDetailPage(postId: state.pathParameters['postId']!),
                  ),
                  GoRoute(
                    path: AppRoutes.notifications.substring(
                      AppRoutes.home.length + 1,
                    ),
                    builder: (context, state) => const NotificationsPage(),
                  ),
                ],
              ),
            ],
          ),
          StatefulShellBranch(
            routes: [
              GoRoute(
                path: AppRoutes.explore,
                builder: (context, state) => const ExplorePage(),
                routes: [
                  GoRoute(
                    path: AppRoutes.challenges.substring(
                      AppRoutes.explore.length + 1,
                    ),
                    builder: (context, state) => const ChallengesPage(),
                  ),
                  GoRoute(
                    path: AppRoutes.challengePattern.substring(
                      AppRoutes.explore.length + 1,
                    ),
                    builder: (context, state) => ChallengePage(
                      challengeId: state.pathParameters['challengeId']!,
                    ),
                  ),
                  GoRoute(
                    path: AppRoutes.leaderboard.substring(
                      AppRoutes.explore.length + 1,
                    ),
                    builder: (context, state) => const LeaderboardPage(),
                  ),
                  GoRoute(
                    path: AppRoutes.services.substring(
                      AppRoutes.explore.length + 1,
                    ),
                    builder: (context, state) => const ServicesPage(),
                  ),
                  GoRoute(
                    path: AppRoutes.servicePattern.substring(
                      AppRoutes.explore.length + 1,
                    ),
                    builder: (context, state) => ServiceDetailPage(
                      serviceId: state.pathParameters['serviceId']!,
                    ),
                  ),
                  GoRoute(
                    path: AppRoutes.bookServicePattern.substring(
                      AppRoutes.explore.length + 1,
                    ),
                    builder: (context, state) => BookSessionPage(
                      serviceId: state.pathParameters['serviceId']!,
                    ),
                  ),
                  // Nested, so back goes from reserving to the product and then
                  // to the shop. The redirect covers the nested pages too.
                  GoRoute(
                    path: 'shop',
                    redirect: (context, state) =>
                        ref
                            .read(featureSwitchesProvider)
                            .isEnabled(FeatureKeys.shop)
                        ? null
                        : AppRoutes.explore,
                    builder: (context, state) => const ShopPage(),
                    routes: [
                      GoRoute(
                        path: ':shopItemId',
                        builder: (context, state) => ProductPage(
                          itemId: state.pathParameters['shopItemId']!,
                        ),
                        routes: [
                          GoRoute(
                            path: 'reserve',
                            builder: (context, state) => ReservePage(
                              itemId: state.pathParameters['shopItemId']!,
                              quantity:
                                  int.tryParse(
                                    state.uri.queryParameters['quantity'] ?? '',
                                  ) ??
                                  1,
                            ),
                          ),
                        ],
                      ),
                    ],
                  ),
                  GoRoute(
                    path: AppRoutes.assistant.substring(
                      AppRoutes.explore.length + 1,
                    ),
                    builder: (context, state) => const AssistantPage(),
                  ),
                  GoRoute(
                    path: AppRoutes.assistantChatPattern.substring(
                      AppRoutes.explore.length + 1,
                    ),
                    builder: (context, state) => AssistantPage(
                      conversationId: state.pathParameters['conversationId'],
                    ),
                  ),
                  GoRoute(
                    path: AppRoutes.assistantSourcesPattern.substring(
                      AppRoutes.explore.length + 1,
                    ),
                    builder: (context, state) => SourcesPage(
                      conversationId: state.pathParameters['conversationId']!,
                      messageId: state.uri.queryParameters['messageId'],
                    ),
                  ),
                  GoRoute(
                    path: AppRoutes.assistantEscalationPattern.substring(
                      AppRoutes.explore.length + 1,
                    ),
                    builder: (context, state) => EscalationPage(
                      conversationId: state.pathParameters['conversationId']!,
                      messageId: state.uri.queryParameters['messageId'] ?? '',
                    ),
                  ),
                  GoRoute(
                    path: AppRoutes.coach.substring(
                      AppRoutes.explore.length + 1,
                    ),
                    builder: (context, state) => const CoachPage(),
                  ),
                  GoRoute(
                    path: AppRoutes.coachPlanPattern.substring(
                      AppRoutes.explore.length + 1,
                    ),
                    builder: (context, state) => CoachPlanPage(
                      coachPlanId: state.pathParameters['coachPlanId']!,
                    ),
                  ),
                  GoRoute(
                    path: AppRoutes.coachBookings.substring(
                      AppRoutes.explore.length + 1,
                    ),
                    builder: (context, state) => CoachBookingsPage(
                      coachPlanId:
                          state.uri.queryParameters['coachPlanId'] ?? '',
                    ),
                  ),
                  GoRoute(
                    path: AppRoutes.buddies.substring(
                      AppRoutes.explore.length + 1,
                    ),
                    builder: (context, state) => const BuddySuggestionsPage(),
                  ),
                ],
              ),
            ],
          ),
          StatefulShellBranch(
            routes: [
              GoRoute(
                path: AppRoutes.checkIn,
                builder: (context, state) => const CheckInPage(),
                routes: [
                  GoRoute(
                    path: 'success',
                    redirect: _requireCheckInResult<CheckInAccepted>,
                    builder: (context, state) => CheckInResultPage(
                      outcome: state.extra! as CheckInAccepted,
                    ),
                  ),
                  GoRoute(
                    path: 'refused',
                    redirect: _requireCheckInResult<CheckInRefused>,
                    builder: (context, state) => CheckInResultPage(
                      outcome: state.extra! as CheckInRefused,
                    ),
                  ),
                ],
              ),
            ],
          ),
          StatefulShellBranch(
            routes: [
              GoRoute(
                path: AppRoutes.chats,
                builder: (context, state) => const ChatsPage(),
                routes: [
                  GoRoute(
                    path: AppRoutes.generalChannel.substring(
                      AppRoutes.chats.length + 1,
                    ),
                    builder: (context, state) => const GeneralChannelPage(),
                  ),
                  GoRoute(
                    path: AppRoutes.directChatPattern.substring(
                      AppRoutes.chats.length + 1,
                    ),
                    builder: (context, state) => DirectChatPage(
                      conversationId: state.pathParameters['conversationId']!,
                    ),
                  ),
                  GoRoute(
                    path: AppRoutes.partners.substring(
                      AppRoutes.chats.length + 1,
                    ),
                    builder: (context, state) => const PartnersPage(),
                  ),
                  GoRoute(
                    path: AppRoutes.partnerRequests.substring(
                      AppRoutes.chats.length + 1,
                    ),
                    builder: (context, state) => const PartnerRequestsPage(),
                  ),
                  GoRoute(
                    path: AppRoutes.partnershipPattern.substring(
                      AppRoutes.chats.length + 1,
                    ),
                    builder: (context, state) => MyPartnershipPage(
                      partnershipId: state.pathParameters['partnershipId']!,
                    ),
                  ),
                ],
              ),
            ],
          ),
          StatefulShellBranch(
            routes: [
              GoRoute(
                path: AppRoutes.profile,
                builder: (context, state) => const ProfilePage(),
                routes: [
                  GoRoute(
                    path: 'points',
                    builder: (context, state) => const PointsPage(),
                    routes: [
                      GoRoute(
                        path: 'history',
                        builder: (context, state) => const PointsHistoryPage(),
                      ),
                    ],
                  ),
                  GoRoute(
                    path: 'badges',
                    builder: (context, state) => const BadgesPage(),
                  ),
                  GoRoute(
                    path: AppRoutes.bookings.substring(
                      AppRoutes.profile.length + 1,
                    ),
                    builder: (context, state) => const MyBookingsPage(),
                    routes: [
                      // No booking detail screen exists yet: a link to one
                      // booking opens My bookings.
                      GoRoute(
                        path: AppRoutes.bookingPattern.substring(
                          AppRoutes.bookings.length + 1,
                        ),
                        builder: (context, state) => const MyBookingsPage(),
                      ),
                    ],
                  ),
                  GoRoute(
                    path: 'reservations',
                    builder: (context, state) => const ReservationsPage(),
                  ),
                  GoRoute(
                    path: AppRoutes.editProfile.substring(
                      AppRoutes.profile.length + 1,
                    ),
                    builder: (context, state) => const EditProfilePage(),
                  ),
                  GoRoute(
                    path: AppRoutes.settings.substring(
                      AppRoutes.profile.length + 1,
                    ),
                    builder: (context, state) => const SettingsPage(),
                    routes: [
                      GoRoute(
                        path: AppRoutes.privacy.substring(
                          AppRoutes.settings.length + 1,
                        ),
                        builder: (context, state) => const PrivacyPage(),
                      ),
                      GoRoute(
                        path: AppRoutes.security.substring(
                          AppRoutes.settings.length + 1,
                        ),
                        builder: (context, state) =>
                            const AccountSecurityPage(),
                      ),
                      GoRoute(
                        path: AppRoutes.leaveGym.substring(
                          AppRoutes.settings.length + 1,
                        ),
                        builder: (context, state) => const LeaveGymPage(),
                      ),
                    ],
                  ),
                  _placeholder(
                    AppRoutes.profile,
                    AppRoutes.membership,
                    AppScreen.membership,
                  ),
                  GoRoute(
                    path: AppRoutes.invite.substring(
                      AppRoutes.profile.length + 1,
                    ),
                    builder: (context, state) => const InvitePage(),
                  ),
                  GoRoute(
                    path: AppRoutes.staff.substring(
                      AppRoutes.profile.length + 1,
                    ),
                    builder: (context, state) => const StaffShortcutsPage(),
                  ),
                ],
              ),
            ],
          ),
        ],
      ),

      // Full-screen pages: no bottom bar, opened with `push`.
      GoRoute(
        path: AppRoutes.welcome,
        builder: (context, state) => const WelcomePage(),
      ),
      GoRoute(
        path: AppRoutes.signIn,
        builder: (context, state) => const SignInPage(),
      ),
      GoRoute(
        path: AppRoutes.signUp,
        builder: (context, state) => const SignUpPage(),
      ),
      GoRoute(
        path: AppRoutes.forgotPassword,
        builder: (context, state) => const ForgotPasswordPage(),
      ),
      GoRoute(
        path: AppRoutes.directory,
        builder: (context, state) => const GymDirectoryPage(),
      ),
      GoRoute(
        path: AppRoutes.directoryGymPattern,
        builder: (context, state) =>
            GymProfilePage(gymId: state.pathParameters['gymId']!),
      ),
      GoRoute(
        path: AppRoutes.joinRequests,
        builder: (context, state) => const MyJoinRequestsPage(),
      ),
      GoRoute(
        path: AppRoutes.notices,
        builder: (context, state) => const NotificationsPage(),
      ),
      GoRoute(
        path: AppRoutes.verifyEmail,
        builder: (context, state) => const VerifyEmailPage(),
      ),
      GoRoute(
        path: AppRoutes.joinGym,
        builder: (context, state) => const JoinGymPage(),
      ),
      // A sibling, not a child: back must not return to the join page.
      GoRoute(
        path: AppRoutes.joinGymPending,
        builder: (context, state) => const JoinGymPendingPage(),
      ),
      GoRoute(
        path: AppRoutes.gymSwitcher,
        builder: (context, state) => const GymSwitcherPage(),
      ),
      GoRoute(
        path: AppRoutes.createContent,
        // Covers the nested page too.
        redirect: (context, state) =>
            ref.read(featureSwitchesProvider).isEnabled(FeatureKeys.social)
            ? null
            : AppRoutes.home,
        builder: (context, state) => const CreatePostPage(),
        routes: [
          GoRoute(
            path: AppRoutes.mediaUpload.substring(
              AppRoutes.createContent.length + 1,
            ),
            // Only the form opens it, with the caption to send.
            redirect: (context, state) =>
                state.extra is String ? null : AppRoutes.createContent,
            builder: (context, state) =>
                MediaUploadPage(caption: state.extra! as String),
          ),
        ],
      ),
      GoRoute(
        path: AppRoutes.reelPattern,
        // Covers the nested page too.
        redirect: (context, state) =>
            ref.read(featureSwitchesProvider).isEnabled(FeatureKeys.social)
            ? null
            : AppRoutes.home,
        builder: (context, state) =>
            ReelsPage(postId: state.pathParameters['postId']!),
        routes: [
          GoRoute(
            path: 'comments',
            builder: (context, state) =>
                PostDetailPage(postId: state.pathParameters['postId']!),
          ),
        ],
      ),
      GoRoute(
        path: AppRoutes.storyPattern,
        redirect: (context, state) =>
            ref.read(featureSwitchesProvider).isEnabled(FeatureKeys.social)
            ? null
            : AppRoutes.home,
        builder: (context, state) =>
            StoryPage(storyId: state.pathParameters['postId']!),
        routes: [
          GoRoute(
            path: AppRoutes.storyViewersPattern.substring(
              AppRoutes.storyPattern.length + 1,
            ),
            pageBuilder: (context, state) => SheetPage<void>(
              key: state.pageKey,
              child: StoryViewersSheet(
                storyId: state.pathParameters['postId']!,
              ),
            ),
          ),
        ],
      ),
      GoRoute(
        path: AppRoutes.report,
        builder: (context, state) => ReportPage(
          type: state.uri.queryParameters['type'],
          targetId: state.uri.queryParameters['targetId'] ?? '',
        ),
      ),
      GoRoute(
        path: AppRoutes.memberPattern,
        builder: (context, state) =>
            MemberProfilePage(userId: state.pathParameters['userId']!),
      ),
      // Not nested under the member page: the sheet opens over whichever page
      // pushed it. `extra` is the member's name, when the caller knows it.
      GoRoute(
        path: AppRoutes.trainTogetherPattern,
        pageBuilder: (context, state) => SheetPage(
          key: state.pageKey,
          child: TrainTogetherSheet(
            userId: state.pathParameters['userId']!,
            memberName: state.extra as String?,
          ),
        ),
      ),
    ],
  );
  ref.onDispose(() {
    router.dispose();
    sessionChanged.dispose();
  });
  return router;
});
