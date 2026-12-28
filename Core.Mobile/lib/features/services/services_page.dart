import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/services/sections/service_card.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/features/services/services_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The club's services, filtered by kind.
class ServicesPage extends ConsumerStatefulWidget {
  const ServicesPage({super.key});

  @override
  ConsumerState<ServicesPage> createState() => _ServicesPageState();
}

class _ServicesPageState extends ConsumerState<ServicesPage> {
  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final kind = ref.watch(serviceKindFilterProvider);
    final services = ref.watch(servicesProvider(kind));
    return Scaffold(
      appBar: AppTopBar(
        title: l10n.screenServices,
        actions: [
          AppIconButton(
            icon: Symbols.event_note,
            label: l10n.screenMyBookings,
            onPressed: () => context.push(AppRoutes.bookings),
          ),
        ],
      ),
      body: SafeArea(
        top: false,
        child: Column(
          children: [
            Padding(
              padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
              child: Wrap(
                spacing: AppSpacing.sm,
                children: [
                  AppFilterChip(
                    label: l10n.filterAll,
                    isSelected: kind == null,
                    onSelected: (_) => ref
                        .read(serviceKindFilterProvider.notifier)
                        .select(null),
                  ),
                  AppFilterChip(
                    label: l10n.serviceKindClass,
                    isSelected: kind == ServiceKind.groupClass,
                    onSelected: (_) => ref
                        .read(serviceKindFilterProvider.notifier)
                        .select(ServiceKind.groupClass),
                  ),
                  AppFilterChip(
                    label: l10n.serviceKindPersonal,
                    isSelected: kind == ServiceKind.personal,
                    onSelected: (_) => ref
                        .read(serviceKindFilterProvider.notifier)
                        .select(ServiceKind.personal),
                  ),
                ],
              ),
            ),
            Expanded(
              child: switch (services) {
                AsyncData(:final value) => _list(context, value, kind),
                AsyncError() => AppStateView.error(
                  onRetry: () => ref.invalidate(servicesProvider(kind)),
                ),
                _ => ListView(
                  children: const [AppSkeletonCard(), AppSkeletonCard()],
                ),
              },
            ),
          ],
        ),
      ),
    );
  }

  Widget _list(BuildContext context, ServicePage page, ServiceKind? kind) {
    final l10n = AppLocalizations.of(context);
    final items = page.items;
    if (items.isEmpty) {
      return AppStateView.empty(
        icon: Symbols.fitness_center,
        title: l10n.servicesEmptyTitle,
        message: l10n.servicesEmptyMessage,
      );
    }
    return ListView.separated(
      padding: const EdgeInsetsDirectional.fromSTEB(
        AppSpacing.lg,
        0,
        AppSpacing.lg,
        AppSpacing.lg,
      ),
      itemCount: items.length + (page.nextCursor == null ? 0 : 1),
      separatorBuilder: (_, _) => const SizedBox(height: AppSpacing.md),
      itemBuilder: (context, i) => i == items.length
          ? AppButton(
              label: l10n.servicesShowMore,
              variant: AppButtonVariant.secondary,
              onPressed: ref.read(servicesProvider(kind).notifier).loadMore,
            )
          : ServiceCard(
              service: items[i],
              onTap: () => context.push(AppRoutes.service(items[i].id)),
            ),
    );
  }
}
