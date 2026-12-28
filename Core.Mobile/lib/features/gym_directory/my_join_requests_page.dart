import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/api_error_messages.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/gym_directory/join_requests_providers.dart';
import 'package:gymhive/features/gym_directory/join_requests_repository.dart';
import 'package:gymhive/features/gym_directory/sections/join_request_card.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The member's waiting requests, from the directory and from a code, each
/// with a way to cancel it.
class MyJoinRequestsPage extends ConsumerWidget {
  const MyJoinRequestsPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final repository = ref.watch(joinRequestRepositoryProvider);
    return Scaffold(
      appBar: AppTopBar(title: l10n.screenJoinRequests),
      body: SafeArea(
        top: false,
        child: repository == null
            ? const AppStateView.comingSoon()
            : _Requests(showSampleBanner: repository.usesSampleData),
      ),
    );
  }
}

class _Requests extends ConsumerWidget {
  const _Requests({required this.showSampleBanner});

  final bool showSampleBanner;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final cancelling = ref.watch(cancellingRequestsProvider);

    Future<void> cancel(JoinRequest request) async {
      final confirmed = await showAppConfirmDialog(
        context,
        title: l10n.joinRequestsCancelTitle,
        message: l10n.joinRequestsCancelMessage(request.gymName),
        confirmLabel: l10n.joinRequestsCancel,
        cancelLabel: l10n.joinRequestsKeep,
        isDestructive: true,
      );
      if (!confirmed || !context.mounted) return;
      final failure = await ref
          .read(cancellingRequestsProvider.notifier)
          .cancel(request.id);
      if (!context.mounted) return;
      showAppSnackBar(
        context,
        failure == null
            ? l10n.joinRequestsCancelled
            : apiErrorMessage(l10n, failure),
        status: failure == null ? AppStatus.success : AppStatus.error,
      );
    }

    return switch (ref.watch(myJoinRequestsProvider)) {
      AsyncData(:final value) when value.isEmpty => AppStateView.empty(
        icon: Symbols.hourglass_empty,
        title: l10n.joinRequestsEmpty,
        actionLabel: l10n.screenBrowseGyms,
        onAction: () => context.push(AppRoutes.directory),
      ),
      AsyncData(:final value) => ListView(
        padding: const EdgeInsetsDirectional.all(AppSpacing.page),
        children: [
          if (showSampleBanner) ...[
            AppBanner(message: l10n.sampleDataMessage),
            const SizedBox(height: AppSpacing.md),
          ],
          for (final request in value) ...[
            JoinRequestCard(
              request: request,
              isCancelling: cancelling.contains(request.id),
              onCancel: () => cancel(request),
            ),
            const SizedBox(height: AppSpacing.md),
          ],
        ],
      ),
      AsyncError(:final error) => AppStateView.error(
        message: apiErrorMessage(l10n, error),
        onRetry: () => ref.invalidate(myJoinRequestsProvider),
      ),
      _ => const Column(children: [AppSkeletonCard(), AppSkeletonCard()]),
    };
  }
}
