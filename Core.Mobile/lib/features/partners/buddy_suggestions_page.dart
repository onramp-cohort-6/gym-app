import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/partners/buddy_suggestions_providers.dart';
import 'package:gymhive/features/partners/sections/buddy_card.dart';
import 'package:gymhive/infrastructure/api/buddy_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Members who might make good training partners, and why (design 48).
class BuddySuggestionsPage extends ConsumerWidget {
  const BuddySuggestionsPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final isOn = ref
        .watch(featureSwitchesProvider)
        .isEnabled(FeatureKeys.buddyMatching);
    return Scaffold(
      appBar: AppTopBar(
        title: l10n.screenAiBuddySuggestions,
        actions: [
          if (isOn)
            AppIconButton(
              icon: Symbols.tune,
              label: l10n.buddyPreferences,
              onPressed: () => context.push(AppRoutes.editProfile),
            ),
        ],
      ),
      body: SafeArea(
        top: false,
        child: isOn ? const _Suggestions() : const AppStateView.comingSoon(),
      ),
    );
  }
}

class _Suggestions extends ConsumerWidget {
  const _Suggestions();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final suggestions = ref.watch(buddySuggestionsProvider);
    final canAsk = ref
        .watch(featureSwitchesProvider)
        .isEnabled(FeatureKeys.trainTogether);
    void retry() => ref.invalidate(buddySuggestionsProvider);

    Future<void> dismiss(String id) async {
      final ok = await ref.read(buddySuggestionsProvider.notifier).dismiss(id);
      if (!ok && context.mounted) {
        showAppSnackBar(
          context,
          l10n.partnerRequestFailed,
          status: AppStatus.error,
        );
      }
    }

    switch (suggestions) {
      case AsyncData(:final value) when value.isEmpty:
        return AppStateView.empty(
          icon: Symbols.group,
          title: l10n.buddyEmptyTitle,
          message: l10n.buddyEmptyMessage,
        );
      case AsyncData(:final value):
        return ListView(
          padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
          children: [
            Text(
              l10n.buddyIntro,
              style: Theme.of(context).textTheme.bodySmall!
                  .copyWith(color: AppColors.onSurfaceVariant),
            ),
            const SizedBox(height: AppSpacing.lg),
            for (final s in value)
              Padding(
                key: ValueKey(s.id),
                padding: const EdgeInsetsDirectional.only(
                  bottom: AppSpacing.md,
                ),
                child: BuddyCard(
                  suggestion: s,
                  onDismiss: () => dismiss(s.id),
                  onViewProfile: () => context.push(AppRoutes.member(s.userId)),
                  onTrainTogether: canAsk
                      ? () => context.push(
                          AppRoutes.trainTogether(s.userId),
                          extra: s.displayName,
                        )
                      : null,
                ),
              ),
          ],
        );
      case AsyncError(:final error)
          when error is ApiException && error.isNotBuilt:
        return const AppStateView.comingSoon();
      case AsyncError(:final error)
          when error is ApiException && error.kind == ApiFailureKind.network:
        return AppStateView.offline(onRetry: retry);
      case AsyncError():
        return AppStateView.error(onRetry: retry);
      default:
        return ListView(
          padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
          children: const [
            AppSkeletonCard(),
            SizedBox(height: AppSpacing.md),
            AppSkeletonCard(),
          ],
        );
    }
  }
}
