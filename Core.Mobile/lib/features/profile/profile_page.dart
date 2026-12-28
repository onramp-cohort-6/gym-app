import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/staff_shortcuts_provider.dart';
import 'package:gymhive/features/profile/profile_providers.dart';
import 'package:gymhive/features/profile/sections/profile_header.dart';
import 'package:gymhive/features/profile/sections/streak_card.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The Profile tab: who the member is in this gym, their streak, and the
/// shortcuts to the account screens.
class ProfilePage extends ConsumerWidget {
  const ProfilePage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final profile = ref.watch(myProfileProvider);
    // Hidden until the API says this member has something staff can see.
    final isStaff =
        ref
            .watch(staffShortcutsProvider(ref.watch(activeGymIdProvider)))
            .value !=
        null;
    final hasShop = ref
        .watch(featureSwitchesProvider)
        .isEnabled(FeatureKeys.shop);
    return Scaffold(
      appBar: AppTopBar(title: l10n.navProfile),
      body: SafeArea(
        top: false,
        child: switch (profile) {
          AsyncData(:final value) => ListView(
            padding: const EdgeInsetsDirectional.symmetric(
              vertical: AppSpacing.lg,
            ),
            children: [
              ProfileHeader(
                profile: value,
                onEdit: () => context.push(AppRoutes.editProfile),
              ),
              if ((value.currentStreakWeeks, value.bestStreakWeeks) case (
                final current?,
                final best?,
              ))
                Padding(
                  padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
                  child: StreakCard(current: current, best: best),
                ),
              _Shortcut(
                icon: Symbols.history,
                title: l10n.screenPointsHistory,
                route: AppRoutes.pointsHistory,
              ),
              _Shortcut(
                icon: Symbols.event_available,
                title: l10n.screenMyBookings,
                route: AppRoutes.bookings,
              ),
              if (hasShop)
                _Shortcut(
                  icon: Symbols.shopping_bag,
                  title: l10n.screenMyReservations,
                  route: AppRoutes.reservations,
                ),
              _Shortcut(
                icon: Symbols.lock,
                title: l10n.screenPrivacy,
                route: AppRoutes.privacy,
              ),
              _Shortcut(
                icon: Symbols.settings,
                title: l10n.screenSettings,
                route: AppRoutes.settings,
              ),
              _Shortcut(
                icon: Symbols.group_add,
                title: l10n.profileInvite,
                route: AppRoutes.invite,
              ),
              _Shortcut(
                icon: Symbols.apartment,
                title: l10n.screenMembership,
                route: AppRoutes.membership,
              ),
              if (isStaff)
                _Shortcut(
                  icon: Symbols.badge,
                  title: l10n.screenStaffShortcuts,
                  route: AppRoutes.staff,
                ),
            ],
          ),
          AsyncError() => AppStateView.error(
            onRetry: () => ref.invalidate(myProfileProvider),
          ),
          _ => const Column(
            children: [
              AppSkeletonCard(),
              AppSkeletonListTile(),
              AppSkeletonListTile(),
            ],
          ),
        },
      ),
    );
  }
}

class _Shortcut extends StatelessWidget {
  const _Shortcut({
    required this.icon,
    required this.title,
    required this.route,
  });

  final IconData icon;
  final String title;
  final String route;

  @override
  Widget build(BuildContext context) => AppListTile(
    title: title,
    leading: Icon(icon, color: AppColors.onSurfaceVariant),
    trailing: const Icon(Symbols.chevron_right),
    onTap: () => context.push(route),
  );
}
