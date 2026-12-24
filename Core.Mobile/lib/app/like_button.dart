import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/api_error_messages.dart';
import 'package:gymhive/app/likes_provider.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The heart and count of a post or comment (design 01 and 12). A tap flips
/// the like at once and a failure puts it back with a message.
///
/// [liked] and [count] are what the server last sent for the post or comment.
class LikeButton extends ConsumerWidget {
  const LikeButton({
    required this.kind,
    required this.id,
    required this.liked,
    required this.count,
    this.isSmall = false,
    super.key,
  });

  final LikeKind kind;
  final String id;
  final bool liked;
  final int count;

  /// The smaller size of a comment.
  final bool isSmall;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final language = Localizations.localeOf(context).languageCode;
    final shown = LikesNotifier.view(
      ref.watch(likesProvider),
      kind,
      id,
      liked: liked,
      count: count,
    );
    final color = shown.liked ? AppColors.accent : AppColors.onSurfaceVariant;
    final textStyle = isSmall
        ? Theme.of(context).textTheme.labelSmall!
        : Theme.of(context).textTheme.labelMedium!;

    Future<void> toggle() async {
      final failure = await ref
          .read(likesProvider.notifier)
          .toggle(kind, id, liked: liked, count: count);
      if (failure != null && context.mounted) {
        showAppSnackBar(
          context,
          apiErrorMessage(l10n, failure),
          status: AppStatus.error,
        );
      }
    }

    return Semantics(
      button: true,
      toggled: shown.liked,
      label: l10n.homeLikes(shown.count),
      onTapHint: shown.liked ? l10n.likeRemoveHint : l10n.likeAddHint,
      excludeSemantics: true,
      onTap: toggle,
      child: InkWell(
        onTap: toggle,
        borderRadius: AppRadii.md,
        child: ConstrainedBox(
          constraints: const BoxConstraints(
            minHeight: AppSizes.touchTarget,
            minWidth: AppSizes.touchTarget,
          ),
          child: Row(
            mainAxisSize: MainAxisSize.min,
            spacing: AppSpacing.xs,
            children: [
              Icon(
                Symbols.favorite,
                fill: shown.liked ? 1 : 0,
                size: isSmall ? AppSizes.icon * 0.8 : AppSizes.icon,
                color: color,
              ),
              Text(
                NumberFormat.compact(locale: language).format(shown.count),
                style: textStyle.tabular.copyWith(color: color),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
