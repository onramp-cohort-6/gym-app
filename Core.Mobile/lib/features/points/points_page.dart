import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/points/points_models.dart';
import 'package:gymhive/features/points/points_providers.dart';
import 'package:gymhive/features/points/sections/points_sections.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Screen 21: points, level, this week and the streak.
class PointsPage extends ConsumerWidget {
  const PointsPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final repository = ref.watch(pointsRepositoryProvider);
    final appBar = AppTopBar(
      title: l10n.screenPointsLevel,
      actions: [
        AppIconButton(
          icon: Symbols.receipt_long,
          label: l10n.screenPointsHistory,
          onPressed: () => context.go(AppRoutes.pointsHistory),
        ),
      ],
    );
    if (repository == null) {
      return Scaffold(appBar: appBar, body: const AppStateView.comingSoon());
    }

    return Scaffold(
      appBar: appBar,
      body: switch (ref.watch(myPointsProvider)) {
        AsyncData(:final value) => RefreshIndicator(
          onRefresh: () async {
            // A failed request shows the page's error state, nothing is thrown.
            ref.invalidate(myPointsProvider);
            try {
              await ref.read(myPointsProvider.future);
            } on Object {
              return;
            }
          },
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
                  if (value.activeDoubleWindow case final window?)
                    AppBanner(
                      message: l10n.pointsDoubleWindow(
                        window.name,
                        window.multiplier,
                        _endsAt(context, window),
                      ),
                    ),
                  PointsSummaryCard(points: value),
                  LevelCard(points: value),
                  WeekCard(points: value, today: DateTime.now()),
                  StreakCard(points: value),
                  AppCard(
                    padding: EdgeInsetsDirectional.zero,
                    child: AppListTile(
                      leading: const Icon(
                        Symbols.military_tech,
                        color: AppColors.accent,
                      ),
                      title: l10n.screenBadges,
                      trailing: const Icon(Symbols.chevron_forward),
                      onTap: () => context.go(AppRoutes.badges),
                    ),
                  ),
                ],
              ),
            ],
          ),
        ),
        AsyncError() => AppStateView.error(
          onRetry: () => ref.invalidate(myPointsProvider),
        ),
        _ => const AppStateView.loading(),
      },
    );
  }

  static String _endsAt(BuildContext context, DoublePointsWindow window) {
    final format = DateFormat.MMMEd(
      Localizations.localeOf(context).languageCode,
    ).add_jm()..useNativeDigits = false;
    return format.format(window.endsAt.toLocal());
  }
}
