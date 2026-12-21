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
  ServiceKind? _kind;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final services = ref.watch(servicesProvider);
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
                    isSelected: _kind == null,
                    onSelected: (_) => setState(() => _kind = null),
                  ),
                  AppFilterChip(
                    label: l10n.serviceKindClass,
                    isSelected: _kind == ServiceKind.groupClass,
                    onSelected: (_) =>
                        setState(() => _kind = ServiceKind.groupClass),
                  ),
                  AppFilterChip(
                    label: l10n.serviceKindPersonal,
                    isSelected: _kind == ServiceKind.personal,
                    onSelected: (_) =>
                        setState(() => _kind = ServiceKind.personal),
                  ),
                ],
              ),
            ),
            Expanded(
              child: switch (services) {
                AsyncData(:final value) => _list(context, [
                  for (final s in value)
                    if (_kind == null || s.kind == _kind) s,
                ]),
                AsyncError() => AppStateView.error(
                  onRetry: () => ref.invalidate(servicesProvider),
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

  Widget _list(BuildContext context, List<Service> items) {
    final l10n = AppLocalizations.of(context);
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
      itemCount: items.length,
      separatorBuilder: (_, _) => const SizedBox(height: AppSpacing.md),
      itemBuilder: (context, i) => ServiceCard(
        service: items[i],
        onTap: () => context.push(AppRoutes.service(items[i].id)),
      ),
    );
  }
}
