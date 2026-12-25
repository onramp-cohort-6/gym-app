import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The post at the top of its page: author, time, picture, text and counts.
class PostBody extends StatelessWidget {
  const PostBody({required this.post, super.key});

  final PostDto post;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final language = Localizations.localeOf(context).languageCode;
    final imageUrl = post.type == PostType.reel
        ? post.thumbnailUrl
        : post.mediaUrl;
    final avatar = post.author.avatarUrl;
    final caption = post.caption ?? '';
    final width = post.mediaWidth;
    final height = post.mediaHeight;
    final shape = (width == null || height == null || width <= 0 || height <= 0)
        ? 1.0
        : (width / height).clamp(3 / 4, 1.91);
    final time = post.createdAtUtc.toLocal();

    return AppCard(
      padding: EdgeInsetsDirectional.zero,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Padding(
            padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
            child: Row(
              spacing: AppSpacing.md,
              children: [
                AppAvatar(
                  name: post.author.displayName,
                  image: avatar == null ? null : NetworkImage(avatar),
                ),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        post.author.displayName,
                        style: textTheme.titleMedium,
                      ),
                      Text(
                        DateFormat.yMMMd(language).add_jm().format(time),
                        style: textTheme.bodySmall!.tabular.copyWith(
                          color: AppColors.onSurfaceVariant,
                        ),
                      ),
                    ],
                  ),
                ),
              ],
            ),
          ),
          if (imageUrl != null)
            AspectRatio(
              aspectRatio: shape,
              child: Stack(
                fit: StackFit.expand,
                children: [
                  const ColoredBox(color: AppColors.surfaceElevated),
                  LayoutBuilder(
                    builder: (context, constraints) => Image.network(
                      imageUrl,
                      fit: BoxFit.cover,
                      cacheWidth:
                          (constraints.maxWidth *
                                  MediaQuery.devicePixelRatioOf(context))
                              .ceil(),
                      excludeFromSemantics: true,
                      errorBuilder: (context, error, stackTrace) =>
                          const SizedBox.shrink(),
                    ),
                  ),
                ],
              ),
            ),
          Padding(
            padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              spacing: AppSpacing.md,
              children: [
                if (caption.isNotEmpty)
                  Text(caption, style: textTheme.bodyLarge),
                // Counts only. Liking a post belongs to #102.
                Row(
                  spacing: AppSpacing.lg,
                  children: [
                    _Count(
                      icon: Symbols.favorite,
                      text: NumberFormat.compact(locale: language)
                          .format(post.likeCount),
                      label: l10n.homeLikes(post.likeCount),
                    ),
                    _Count(
                      icon: Symbols.chat_bubble,
                      text: NumberFormat.compact(locale: language)
                          .format(post.commentCount),
                      label: l10n.homeComments(post.commentCount),
                    ),
                  ],
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _Count extends StatelessWidget {
  const _Count({required this.icon, required this.text, required this.label});

  final IconData icon;
  final String text;
  final String label;

  @override
  Widget build(BuildContext context) => Semantics(
    label: label,
    excludeSemantics: true,
    child: Row(
      mainAxisSize: MainAxisSize.min,
      spacing: AppSpacing.xs,
      children: [
        Icon(icon, size: AppSizes.icon, color: AppColors.onSurfaceVariant),
        Text(
          text,
          style: Theme.of(context).textTheme.labelMedium!.tabular
              .copyWith(color: AppColors.onSurfaceVariant),
        ),
      ],
    ),
  );
}
