import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/app_shell.dart';
import 'package:gymhive/features/chats/chats_page.dart';
import 'package:gymhive/features/check_in/check_in_page.dart';
import 'package:gymhive/features/explore/explore_page.dart';
import 'package:gymhive/features/home/home_page.dart';
import 'package:gymhive/features/profile/profile_page.dart';
import 'package:gymhive/gallery/gallery_page.dart';

/// Every path in the app. Use these instead of writing a path in a widget.
abstract final class AppRoutes {
  static const home = '/home';
  static const explore = '/explore';
  static const checkIn = '/check-in';
  static const chats = '/chats';
  static const profile = '/profile';

  /// Debug builds only.
  static const gallery = '/kit';
}

final routerProvider = Provider<GoRouter>((ref) {
  final router = GoRouter(
    initialLocation: AppRoutes.home,
    routes: [
      if (kDebugMode)
        GoRoute(
          path: AppRoutes.gallery,
          builder: (context, state) => const GalleryPage(),
        ),
      // The five tabs. Each branch keeps its own page stack.
      // The order must match the destinations in AppShell.
      // Full-screen pages (sign-in, viewers) go next to this route, not in it.
      StatefulShellRoute.indexedStack(
        builder: (context, state, shell) => AppShell(shell: shell),
        branches: [
          StatefulShellBranch(
            routes: [
              GoRoute(
                path: AppRoutes.home,
                builder: (context, state) => const HomePage(),
              ),
            ],
          ),
          StatefulShellBranch(
            routes: [
              GoRoute(
                path: AppRoutes.explore,
                builder: (context, state) => const ExplorePage(),
              ),
            ],
          ),
          StatefulShellBranch(
            routes: [
              GoRoute(
                path: AppRoutes.checkIn,
                builder: (context, state) => const CheckInPage(),
              ),
            ],
          ),
          StatefulShellBranch(
            routes: [
              GoRoute(
                path: AppRoutes.chats,
                builder: (context, state) => const ChatsPage(),
              ),
            ],
          ),
          StatefulShellBranch(
            routes: [
              GoRoute(
                path: AppRoutes.profile,
                builder: (context, state) => const ProfilePage(),
              ),
            ],
          ),
        ],
      ),
    ],
  );
  ref.onDispose(router.dispose);
  return router;
});
