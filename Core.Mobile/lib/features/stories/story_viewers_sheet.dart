import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/api_error_messages.dart';
import 'package:gymhive/features/stories/stories_providers.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Who saw the member's own story.
class StoryViewersSheet extends ConsumerWidget {
  const StoryViewersSheet({required this.storyId, super.key});

  final String storyId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final state = ref.watch(storyViewersProvider(storyId));
    final data = state.value;

    final Widget content;
    if (data != null && data.viewers.isNotEmpty) {
      final hasMore = data.nextCursor != null;
      content = ListView.builder(
        itemCount: data.viewers.length + (hasMore ? 1 : 0),
        itemBuilder: (context, index) {
          if (index < data.viewers.length) return _Viewer(data.viewers[index]);
          return Padding(
            padding: const EdgeInsetsDirectional.all(AppSpacing.page),
            child: AppButton(
              label: data.loadMoreFailed
                  ? l10n.tryAgain
                  : l10n.storyViewersMore,
              variant: AppButtonVariant.secondary,
              isLoading: data.isLoadingMore,
              onPressed: ref
                  .read(storyViewersProvider(storyId).notifier)
                  .loadMore,
            ),
          );
        },
      );
    } else {
      content = Center(
        child: SingleChildScrollView(
          child: data != null
              ? AppStateView.empty(
                  icon: Symbols.visibility,
                  title: l10n.storyViewersEmptyTitle,
                  message: l10n.storyViewersEmptyMessage,
                )
              : state.hasError && !state.isLoading
              ? AppStateView.error(
                  message: apiErrorMessage(l10n, state.error!),
                  onRetry: () => ref.invalidate(storyViewersProvider(storyId)),
                )
              : const AppStateView.loading(),
        ),
      );
    }

    return SafeArea(
      top: false,
      child: SizedBox(
        height: MediaQuery.sizeOf(context).height * 0.6,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Padding(
              padding: const EdgeInsetsDirectional.only(
                start: AppSpacing.page,
                end: AppSpacing.xs,
                top: AppSpacing.sm,
              ),
              child: Row(
                children: [
                  Expanded(
                    child: Semantics(
                      header: true,
                      child: Text(
                        l10n.storyViewersTitle,
                        style: textTheme.titleLarge,
                      ),
                    ),
                  ),
                  AppIconButton(
                    icon: Symbols.close,
                    label: l10n.storyClose,
                    onPressed: context.pop,
                  ),
                ],
              ),
            ),
            Expanded(child: content),
          ],
        ),
      ),
    );
  }
}

class _Viewer extends StatelessWidget {
  const _Viewer(this.viewer);

  final StoryViewerDto viewer;

  @override
  Widget build(BuildContext context) {
    final language = Localizations.localeOf(context).languageCode;
    final member = viewer.member;
    final avatar = member.avatarUrl;
    return AppListTile(
      leading: AppAvatar(
        name: member.displayName,
        image: avatar == null ? null : NetworkImage(avatar),
      ),
      title: member.displayName,
      subtitle: DateFormat.jm(language).format(viewer.viewedAtUtc.toLocal()),
    );
  }
}
