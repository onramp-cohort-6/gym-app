import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/partners/partner_requests_providers.dart';
import 'package:gymhive/features/partners/partners_models.dart';
import 'package:gymhive/features/partners/sections/request_card.dart';
import 'package:gymhive/infrastructure/api/partners_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The requests to train together, received and sent (design 32).
class PartnerRequestsPage extends ConsumerStatefulWidget {
  const PartnerRequestsPage({super.key});

  @override
  ConsumerState<PartnerRequestsPage> createState() =>
      _PartnerRequestsPageState();
}

class _PartnerRequestsPageState extends ConsumerState<PartnerRequestsPage> {
  var _tab = 0;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final isOn = ref
        .watch(featureSwitchesProvider)
        .isEnabled(FeatureKeys.trainTogether);
    return Scaffold(
      appBar: AppTopBar(title: l10n.screenPartnerRequests),
      body: SafeArea(
        top: false,
        child: !isOn
            ? const AppStateView.comingSoon()
            : Column(
                children: [
                  Padding(
                    padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
                    child: AppTabs(
                      labels: [
                        l10n.partnerRequestsIncoming,
                        l10n.partnerRequestsOutgoing,
                      ],
                      selectedIndex: _tab,
                      onSelected: (tab) => setState(() => _tab = tab),
                    ),
                  ),
                  Expanded(
                    child: _RequestList(
                      direction: _tab == 0
                          ? PartnerRequestDirection.incoming
                          : PartnerRequestDirection.outgoing,
                    ),
                  ),
                ],
              ),
      ),
    );
  }
}

class _RequestList extends ConsumerWidget {
  const _RequestList({required this.direction});

  final PartnerRequestDirection direction;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final provider = partnerRequestsProvider(direction);
    final requests = ref.watch(provider);
    final isIncoming = direction == PartnerRequestDirection.incoming;
    void retry() => ref.invalidate(provider);

    Future<void> run(
      Future<RequestActionResult> Function() action, {
      String? doneMessage,
    }) async {
      final result = await action();
      if (!context.mounted) return;
      final (message, status) = switch (result) {
        RequestActionResult.done => (doneMessage, AppStatus.success),
        RequestActionResult.gone => (
          l10n.partnerRequestGone,
          AppStatus.neutral,
        ),
        RequestActionResult.failed => (
          l10n.partnerRequestFailed,
          AppStatus.error,
        ),
        RequestActionResult.ignored => (null, AppStatus.neutral),
      };
      if (message != null) {
        showAppSnackBar(context, message, status: status);
      }
    }

    Future<void> accept(PartnerRequestDto request) async {
      String? partnershipId;
      await run(() async {
        final (result, id) = await ref
            .read(provider.notifier)
            .accept(request.id);
        partnershipId = id;
        return result;
      }, doneMessage: l10n.partnerRequestAcceptedMessage(request.displayName));
      // The design takes the member to the partnership they just made.
      final id = partnershipId;
      if (id != null && context.mounted) {
        await context.push(AppRoutes.partnership(id));
      }
    }

    Future<void> decline(PartnerRequestDto request) async {
      final confirmed = await showAppConfirmDialog(
        context,
        title: l10n.partnerRequestDeclineTitle,
        message: l10n.partnerRequestDeclineMessage(request.displayName),
        confirmLabel: l10n.partnerRequestDeclineConfirm,
        isDestructive: true,
      );
      if (!confirmed || !context.mounted) return;
      await run(() => ref.read(provider.notifier).decline(request.id));
    }

    Future<void> loadMore() async {
      final loaded = await ref.read(provider.notifier).loadMore();
      if (!loaded && context.mounted) {
        showAppSnackBar(
          context,
          l10n.partnerRequestsLoadMoreFailed,
          status: AppStatus.error,
        );
      }
    }

    // The states scroll too: with large text or a short screen they are taller
    // than the space under the tabs.
    Widget scrolls(Widget child) => SingleChildScrollView(child: child);

    return switch (requests) {
      AsyncData(:final value) when value.items.isEmpty => scrolls(
        AppStateView.empty(
          icon: isIncoming ? Symbols.inbox : Symbols.send,
          title: isIncoming
              ? l10n.partnerRequestsNoIncomingTitle
              : l10n.partnerRequestsNoOutgoingTitle,
          message: isIncoming
              ? l10n.partnerRequestsNoIncoming
              : l10n.partnerRequestsNoOutgoing,
        ),
      ),
      AsyncData(:final value) => ListView(
        padding: const EdgeInsetsDirectional.symmetric(
          horizontal: AppSpacing.lg,
        ),
        children: [
          for (final request in value.items)
            Padding(
              key: ValueKey(request.id),
              padding: const EdgeInsetsDirectional.only(bottom: AppSpacing.md),
              child: RequestCard(
                request: request,
                isIncoming: isIncoming,
                isBusy: value.busyIds.contains(request.id),
                onAccept: () => accept(request),
                onDecline: () => decline(request),
                onCancel: () =>
                    run(() => ref.read(provider.notifier).cancel(request.id)),
              ),
            ),
          if (value.nextCursor != null)
            AppButton(
              label: l10n.partnersLoadMore,
              variant: AppButtonVariant.secondary,
              isLoading: value.isLoadingMore,
              onPressed: loadMore,
            ),
        ],
      ),
      AsyncError(:final error) when error is ApiException && error.isNotBuilt =>
        scrolls(const AppStateView.comingSoon()),
      AsyncError(:final error)
          when error is ApiException && error.kind == ApiFailureKind.network =>
        scrolls(AppStateView.offline(onRetry: retry)),
      AsyncError() => scrolls(AppStateView.error(onRetry: retry)),
      _ => ListView(
        padding: const EdgeInsetsDirectional.symmetric(
          horizontal: AppSpacing.lg,
        ),
        children: const [
          AppSkeletonCard(),
          SizedBox(height: AppSpacing.md),
          AppSkeletonCard(),
        ],
      ),
    };
  }
}
