import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/partners/partners_models.dart';
import 'package:gymhive/features/partners/partnership_providers.dart';
import 'package:gymhive/features/partners/sections/partnership_details.dart';
import 'package:gymhive/infrastructure/api/partners_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One partnership: who, since when, and ending it (design 33).
class MyPartnershipPage extends ConsumerWidget {
  const MyPartnershipPage({required this.partnershipId, super.key});

  final String partnershipId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final isOn = ref
        .watch(featureSwitchesProvider)
        .isEnabled(FeatureKeys.trainTogether);
    return Scaffold(
      appBar: AppTopBar(title: l10n.screenMyPartnership),
      body: SafeArea(
        top: false,
        child: isOn
            ? _Partnership(partnershipId: partnershipId)
            : const AppStateView.comingSoon(),
      ),
    );
  }
}

class _Partnership extends ConsumerWidget {
  const _Partnership({required this.partnershipId});

  final String partnershipId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final partnerships = ref.watch(partnershipsProvider);
    void retry() => ref.invalidate(partnershipsProvider);

    Future<void> end(PartnershipDto partnership) async {
      final confirmed = await showAppConfirmDialog(
        context,
        title: l10n.partnershipEndTitle,
        message: l10n.partnershipEndMessage(partnership.partner.displayName),
        confirmLabel: l10n.partnershipEndConfirm,
        cancelLabel: l10n.partnershipKeepActive,
        isDestructive: true,
      );
      if (!confirmed || !context.mounted) return;
      final result = await ref
          .read(partnershipsProvider.notifier)
          .end(partnership.id);
      if (!context.mounted) return;
      if (result == RequestActionResult.failed) {
        showAppSnackBar(
          context,
          l10n.partnerRequestFailed,
          status: AppStatus.error,
        );
      }
    }

    switch (partnerships) {
      case AsyncData(:final value):
        final partnership = value.items
            .where((p) => p.id == partnershipId)
            .firstOrNull;
        if (partnership == null) {
          return AppStateView.empty(
            icon: Symbols.group_off,
            title: l10n.partnershipNotFoundTitle,
            message: l10n.partnershipNotFoundMessage,
          );
        }
        return PartnershipDetails(
          partnership: partnership,
          myName: ref.watch(myNameProvider).value,
          isEnding: value.endingId == partnership.id,
          onOpenChat: () =>
              context.push(AppRoutes.directChat(partnership.conversationId)),
          onEnd: () => end(partnership),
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
          children: const [AppSkeletonCard()],
        );
    }
  }
}
