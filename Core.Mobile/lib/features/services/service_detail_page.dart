import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/services/sections/session_tile.dart';
import 'package:gymhive/features/services/services_format.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/features/services/services_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// One service: what it is, the price, who leads it and its next sessions.
class ServiceDetailPage extends ConsumerWidget {
  const ServiceDetailPage({required this.serviceId, super.key});

  final String serviceId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final service = ref.watch(serviceProvider(serviceId));
    final sessions = ref.watch(sessionsProvider(serviceId));
    return Scaffold(
      appBar: AppTopBar(title: l10n.screenServiceDetail),
      body: SafeArea(
        top: false,
        child: switch (service) {
          AsyncData(:final value) => ListView(
            padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
            children: [
              AppStatusBadge(
                label: kindText(l10n, value.kind),
                status: AppStatus.accent,
              ),
              const SizedBox(height: AppSpacing.sm),
              Text(
                value.name,
                style: Theme.of(context).textTheme.headlineSmall,
              ),
              if (value.description != null) ...[
                const SizedBox(height: AppSpacing.sm),
                Text(value.description!),
              ],
              const SizedBox(height: AppSpacing.lg),
              _Facts(service: value),
              if (value.requiresApproval) ...[
                const SizedBox(height: AppSpacing.lg),
                AppBanner(
                  message:
                      '${l10n.serviceApprovalTitle}. ${l10n.serviceApprovalMessage}',
                ),
              ],
              const SizedBox(height: AppSpacing.lg),
              Text(
                l10n.serviceUpcoming,
                style: Theme.of(context).textTheme.titleMedium,
              ),
              switch (sessions) {
                AsyncData(:final value) when value.isEmpty => Padding(
                  padding: const EdgeInsetsDirectional.symmetric(
                    vertical: AppSpacing.lg,
                  ),
                  child: Text(l10n.serviceNoSessions),
                ),
                AsyncData(:final value) => Column(
                  children: [
                    for (final s in value.take(5)) SessionTile(session: s),
                  ],
                ),
                AsyncError() => AppStateView.error(
                  isCompact: true,
                  onRetry: () => ref.invalidate(sessionsProvider(serviceId)),
                ),
                _ => const AppSkeletonListTile(),
              },
              const SizedBox(height: AppSpacing.lg),
              AppButton(
                label: l10n.serviceBook,
                onPressed: () => context.push(AppRoutes.bookService(serviceId)),
              ),
            ],
          ),
          AsyncError() => AppStateView.error(
            onRetry: () => ref.invalidate(serviceProvider(serviceId)),
          ),
          _ => const Column(children: [AppSkeletonCard(), AppSkeletonCard()]),
        },
      ),
    );
  }
}

class _Facts extends StatelessWidget {
  const _Facts({required this.service});

  final Service service;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    Widget row(String label, String value) => Padding(
      padding: const EdgeInsetsDirectional.symmetric(vertical: AppSpacing.xs),
      child: Row(
        children: [
          Expanded(child: Text(label, style: textTheme.bodyMedium)),
          const SizedBox(width: AppSpacing.sm),
          Flexible(
            child: Text(
              value,
              style: textTheme.titleSmall,
              textAlign: TextAlign.end,
            ),
          ),
        ],
      ),
    );
    return AppCard(
      child: Column(
        children: [
          row(
            l10n.serviceDuration,
            l10n.serviceMinutes(service.durationMinutes),
          ),
          row(
            l10n.servicePrice,
            service.price == null
                ? priceText(context, service)
                : '${priceText(context, service)} · ${l10n.servicePayAtClub}',
          ),
          if (service.spaceName != null)
            row(l10n.serviceSpace, service.spaceName!),
          if (service.coaches.isNotEmpty)
            row(
              l10n.serviceCoaches,
              service.coaches.map((c) => c.name).join(', '),
            ),
        ],
      ),
    );
  }
}
