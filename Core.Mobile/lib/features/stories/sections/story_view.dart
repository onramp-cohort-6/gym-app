import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One story: progress, author, picture, caption and [footer].
class StoryView extends StatelessWidget {
  const StoryView({
    required this.author,
    required this.story,
    required this.index,
    required this.count,
    required this.progress,
    required this.onClose,
    required this.onPrevious,
    required this.onNext,
    required this.onHold,
    required this.onReady,
    this.onReport,
    this.footer,
    this.isReplying = false,
    super.key,
  });

  final MemberRef author;
  final StoryDto story;
  final int index;
  final int count;
  final Animation<double> progress;
  final VoidCallback onClose;
  final VoidCallback onPrevious;
  final VoidCallback onNext;
  final ValueChanged<bool> onHold;

  /// The picture is shown, or it failed to load.
  final VoidCallback onReady;

  /// Null on the member's own story.
  final VoidCallback? onReport;
  final Widget? footer;

  /// The keyboard is up: the times and caption make room for [footer].
  final bool isReplying;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final avatar = author.avatarUrl;
    final caption = story.caption ?? '';
    final url = story.mediaUrl;

    void ready() => WidgetsBinding.instance.addPostFrameCallback((_) {
      onReady();
    });

    return Column(
      children: [
        Padding(
          padding: const EdgeInsetsDirectional.fromSTEB(
            AppSpacing.page,
            AppSpacing.sm,
            AppSpacing.page,
            0,
          ),
          child: Semantics(
            label: l10n.storyProgress(index + 1, count),
            excludeSemantics: true,
            child: Row(
              spacing: AppSpacing.xs,
              children: [
                for (var i = 0; i < count; i++)
                  Expanded(
                    child: AnimatedBuilder(
                      animation: progress,
                      builder: (context, _) => LinearProgressIndicator(
                        value: i < index
                            ? 1
                            : i == index
                            ? progress.value
                            : 0,
                        color: AppColors.onSurface,
                        backgroundColor: AppColors.outline,
                        borderRadius: AppRadii.sm,
                      ),
                    ),
                  ),
              ],
            ),
          ),
        ),
        Padding(
          padding: const EdgeInsetsDirectional.only(
            start: AppSpacing.page,
            end: AppSpacing.xs,
            top: AppSpacing.sm,
            bottom: AppSpacing.sm,
          ),
          child: Row(
            spacing: AppSpacing.md,
            children: [
              AppAvatar(
                name: author.displayName,
                image: avatar == null ? null : NetworkImage(avatar),
              ),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(author.displayName, style: textTheme.titleMedium),
                    if (!isReplying)
                      Text(
                        _times(context, l10n),
                        style: textTheme.bodySmall!.tabular.copyWith(
                          color: AppColors.onSurfaceVariant,
                        ),
                      ),
                  ],
                ),
              ),
              if (onReport != null)
                AppIconButton(
                  icon: Symbols.flag,
                  label: l10n.storyReport,
                  onPressed: onReport,
                ),
              AppIconButton(
                icon: Symbols.close,
                label: l10n.storyClose,
                onPressed: onClose,
              ),
            ],
          ),
        ),
        Expanded(
          child: Stack(
            fit: StackFit.expand,
            children: [
              if (url != null)
                Image.network(
                  url,
                  key: ValueKey(story.id),
                  fit: BoxFit.contain,
                  semanticLabel: l10n.storyImageLabel(author.displayName),
                  frameBuilder: (context, child, frame, synchronous) {
                    if (frame == null) {
                      return const Center(child: AppStateView.loading());
                    }
                    ready();
                    return child;
                  },
                  errorBuilder: (context, error, stack) {
                    ready();
                    return Center(
                      child: Text(
                        l10n.storyImageFailed,
                        style: textTheme.bodyMedium,
                      ),
                    );
                  },
                ),
              // The start side goes back, the rest goes on.
              GestureDetector(
                onLongPressStart: (_) => onHold(true),
                onLongPressEnd: (_) => onHold(false),
                onLongPressCancel: () => onHold(false),
                child: Row(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Expanded(child: _TapZone(l10n.storyPrevious, onPrevious)),
                    Expanded(flex: 2, child: _TapZone(l10n.storyNext, onNext)),
                  ],
                ),
              ),
            ],
          ),
        ),
        if (!isReplying && caption.isNotEmpty)
          ConstrainedBox(
            constraints: BoxConstraints(
              maxHeight: MediaQuery.sizeOf(context).height / 5,
            ),
            child: SingleChildScrollView(
              padding: const EdgeInsetsDirectional.symmetric(
                horizontal: AppSpacing.page,
                vertical: AppSpacing.sm,
              ),
              child: Text(caption, style: textTheme.bodyLarge),
            ),
          ),
        if (footer != null)
          Padding(
            padding: const EdgeInsetsDirectional.all(AppSpacing.page),
            child: footer,
          ),
      ],
    );
  }

  /// When it was posted and how long it stays, in the app language.
  String _times(BuildContext context, AppLocalizations l10n) {
    final language = Localizations.localeOf(context).languageCode;
    final posted = story.createdAtUtc.toLocal();
    final time =
        (DateUtils.isSameDay(posted, DateTime.now())
                ? DateFormat.jm(language)
                : DateFormat.MMMd(language).add_jm())
            .format(posted);
    final left = story.expiresAtUtc.difference(DateTime.now().toUtc());
    final expires = left.inMinutes >= 60
        ? l10n.storyExpiresHours(left.inHours)
        : l10n.storyExpiresMinutes(left.inMinutes.clamp(1, 59));
    return '$time · $expires';
  }
}

class _TapZone extends StatelessWidget {
  const _TapZone(this.label, this.onTap);

  final String label;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => Semantics(
    button: true,
    label: label,
    child: GestureDetector(behavior: HitTestBehavior.opaque, onTap: onTap),
  );
}
