import 'package:gymhive/app/like_button.dart';
import 'package:gymhive/app/likes_provider.dart';
import 'package:gymhive/features/home/sections/post_image.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One post or reel of the feed: author, time, picture, text and counts.
class PostCard extends StatelessWidget {
  const PostCard({required this.post, required this.onTap, super.key});

  final PostDto post;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final language = Localizations.localeOf(context).languageCode;
    final isReel = post.type == PostType.reel;
    final imageUrl = isReel ? post.thumbnailUrl : post.mediaUrl;
    final avatar = post.author.avatarUrl;
    final caption = post.caption ?? '';
    String count(int value) =>
        NumberFormat.compact(locale: language).format(value);

    return AppCard(
      padding: EdgeInsetsDirectional.zero,
      onTap: onTap,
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
                        _time(language, post.createdAtUtc.toLocal()),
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
          if (isReel || imageUrl != null)
            PostImage(
              url: imageUrl,
              width: post.mediaWidth,
              height: post.mediaHeight,
              isReel: isReel,
            ),
          Padding(
            padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              spacing: AppSpacing.md,
              children: [
                if (caption.isNotEmpty)
                  Text(caption, style: textTheme.bodyMedium),
                Row(
                  spacing: AppSpacing.lg,
                  children: [
                    LikeButton(
                      kind: LikeKind.post,
                      id: post.id,
                      liked: post.likedByMe,
                      count: post.likeCount,
                    ),
                    _Count(
                      icon: Symbols.chat_bubble,
                      text: count(post.commentCount),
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

  /// Time today, otherwise the date, in the app language with Western digits.
  String _time(String language, DateTime time) =>
      (DateUtils.isSameDay(time, DateTime.now())
              ? DateFormat.jm(language)
              : DateFormat.MMMd(language))
          .format(time);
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
