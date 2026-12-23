import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/badges/badges_models.dart';
import 'package:gymhive/features/badges/badges_providers.dart';
import 'package:gymhive/features/badges/sections/badge_tile.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_ui/material_ui.dart';

/// Screen 23: the eight badges, earned or locked with progress.
class BadgesPage extends ConsumerWidget {
  const BadgesPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final repository = ref.watch(badgesRepositoryProvider);
    final appBar = AppTopBar(title: l10n.screenBadges);
    if (repository == null) {
      return Scaffold(appBar: appBar, body: const AppStateView.comingSoon());
    }

    return Scaffold(
      appBar: appBar,
      body: switch (ref.watch(myBadgesProvider)) {
        AsyncData(:final value) => RefreshIndicator(
          onRefresh: () => ref.refresh(myBadgesProvider.future),
          child: ListView(
            padding: EdgeInsetsDirectional.fromSTEB(
              AppSpacing.page,
              AppSpacing.sm,
              AppSpacing.page,
              AppSpacing.page + MediaQuery.paddingOf(context).bottom,
            ),
            children: [
              Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                spacing: AppSpacing.md,
                children: [
                  if (repository.usesSampleData)
                    AppBanner(message: l10n.sampleDataMessage),
                  _EarnedSummary(badges: value),
                  for (var i = 0; i < value.items.length; i += 2)
                    IntrinsicHeight(
                      child: Row(
                        crossAxisAlignment: CrossAxisAlignment.stretch,
                        spacing: AppSpacing.md,
                        children: [
                          for (final badge in value.items.skip(i).take(2))
                            Expanded(
                              child: BadgeTile(
                                badge: badge,
                                onTap: () => _showDetails(context, badge),
                              ),
                            ),
                          if (i + 1 >= value.items.length)
                            const Expanded(child: SizedBox()),
                        ],
                      ),
                    ),
                ],
              ),
            ],
          ),
        ),
        AsyncError() => AppStateView.error(
          onRetry: () => ref.invalidate(myBadgesProvider),
        ),
        _ => const AppStateView.loading(),
      },
    );
  }

  static Future<void> _showDetails(BuildContext context, GymBadge badge) {
    return showAppSheet<void>(
      context,
      title: badge.name,
      builder: (context) {
        final textTheme = Theme.of(context).textTheme;
        return Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          spacing: AppSpacing.md,
          children: [
            BadgeEmblem(badge: badge),
            Text(badge.description, style: textTheme.bodyMedium),
            if (!badge.isEarned)
              LinearProgressIndicator(
                backgroundColor: AppColors.surfaceElevated,
                value: badge.progress,
                borderRadius: AppRadii.sm,
              ),
            Text(badgeStatus(context, badge), style: textTheme.titleSmall),
          ],
        );
      },
    );
  }
}

class _EarnedSummary extends StatelessWidget {
  const _EarnedSummary({required this.badges});

  final MyBadges badges;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final numbers = NumberFormat.decimalPattern(
      Localizations.localeOf(context).languageCode,
    );
    final total = badges.items.length;
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: AppSpacing.sm,
        children: [
          Text(
            l10n.badgesEarned(
              numbers.format(badges.earnedCount),
              numbers.format(total),
            ),
            style: Theme.of(context).textTheme.headlineMedium?.tabular,
          ),
          LinearProgressIndicator(
            backgroundColor: AppColors.surfaceElevated,
            value: total == 0 ? 0 : badges.earnedCount / total,
            borderRadius: AppRadii.sm,
          ),
          Text(
            l10n.badgesHint,
            style: Theme.of(context).textTheme.bodySmall
                ?.copyWith(color: AppColors.onSurfaceVariant),
          ),
        ],
      ),
    );
  }
}
