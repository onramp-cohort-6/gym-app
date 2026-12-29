import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/api_error_messages.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/gym_directory/gym_directory_models.dart';
import 'package:gymhive/features/gym_directory/gym_directory_providers.dart';
import 'package:gymhive/features/gym_directory/sections/directory_filters_bar.dart';
import 'package:gymhive/features/gym_directory/sections/directory_gym_card.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The public gym directory: search and browse, with or without an account.
class GymDirectoryPage extends ConsumerWidget {
  const GymDirectoryPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final repository = ref.watch(gymDirectoryRepositoryProvider);
    final language = Localizations.localeOf(context).languageCode;
    final options = ref.watch(directoryOptionsProvider);
    final names = options.value ?? DirectoryOptions.empty;
    final filters = ref.watch(directoryFiltersProvider);
    final notifier = ref.read(directoryFiltersProvider.notifier);

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenBrowseGyms),
      body: RefreshIndicator(
        onRefresh: () {
          ref.invalidate(directoryOptionsProvider);
          return ref.refresh(directoryProvider.future);
        },
        // The header is one box, so its fields keep their text while the
        // rows below are built as they scroll into view.
        child: CustomScrollView(
          physics: const AlwaysScrollableScrollPhysics(),
          slivers: [
            SliverPadding(
              padding: const EdgeInsetsDirectional.fromSTEB(
                AppSpacing.page,
                AppSpacing.sm,
                AppSpacing.page,
                AppSpacing.md,
              ),
              sliver: SliverToBoxAdapter(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  spacing: AppSpacing.md,
                  children: [
                    if (repository.usesSampleData)
                      AppBanner(message: l10n.sampleDataMessage),
                    DirectoryFiltersBar(
                      filters: filters,
                      cities: names.cities,
                      onSearch: notifier.search,
                      onCity: notifier.toggleCity,
                      onAllCities: notifier.allCities,
                      onArea: notifier.area,
                    ),
                    if (options.hasError)
                      AppStateView.error(
                        message: l10n.directoryCitiesFailed,
                        onRetry: () => ref.invalidate(directoryOptionsProvider),
                        isCompact: true,
                      ),
                  ],
                ),
              ),
            ),
            SliverPadding(
              padding: EdgeInsetsDirectional.fromSTEB(
                AppSpacing.page,
                0,
                AppSpacing.page,
                AppSpacing.page + MediaQuery.paddingOf(context).bottom,
              ),
              sliver: switch (ref.watch(directoryProvider)) {
                AsyncData(:final value) when value.items.isEmpty =>
                  SliverToBoxAdapter(
                    child: AppStateView.empty(
                      icon: Symbols.search_off,
                      title: filters.isEmpty
                          ? l10n.directoryEmpty
                          : l10n.directoryNoMatches,
                      actionLabel: filters.isEmpty
                          ? null
                          : l10n.directoryClearFilters,
                      onAction: filters.isEmpty ? null : notifier.clear,
                    ),
                  ),
                AsyncData(:final value) => SliverList.separated(
                  itemCount: value.items.length + (value.hasMore ? 1 : 0),
                  separatorBuilder: (context, index) =>
                      const SizedBox(height: AppSpacing.md),
                  itemBuilder: (context, index) {
                    if (index == value.items.length) {
                      return AppButton(
                        label: l10n.directoryLoadMore,
                        variant: AppButtonVariant.secondary,
                        isLoading: value.isLoadingMore,
                        onPressed: () => _loadMore(context, ref),
                      );
                    }
                    final gym = value.items[index];
                    return DirectoryGymCard(
                      key: ValueKey(gym.gymId),
                      gym: gym,
                      cityName: names.cityName(gym.city, language),
                      onTap: () =>
                          context.push(AppRoutes.directoryGym(gym.gymId)),
                    );
                  },
                ),
                AsyncError(:final error) => SliverToBoxAdapter(
                  child: AppStateView.error(
                    message: apiErrorMessage(l10n, error),
                    onRetry: () => ref.invalidate(directoryProvider),
                  ),
                ),
                _ => const SliverToBoxAdapter(
                  child: Column(
                    children: [AppSkeletonListTile(), AppSkeletonListTile()],
                  ),
                ),
              },
            ),
          ],
        ),
      ),
    );
  }

  Future<void> _loadMore(BuildContext context, WidgetRef ref) async {
    final l10n = AppLocalizations.of(context);
    final error = await ref.read(directoryProvider.notifier).loadMore();
    if (error == null || !context.mounted) return;
    showAppSnackBar(
      context,
      isTooManyRequests(error)
          ? apiErrorMessage(l10n, error)
          : l10n.directoryLoadMoreFailed,
      status: AppStatus.error,
    );
  }
}
