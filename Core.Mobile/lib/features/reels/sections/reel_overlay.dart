import 'package:gymhive/app/like_button.dart';
import 'package:gymhive/app/likes_provider.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Back and report on top; author, caption, like and comments at the bottom.
class ReelOverlay extends StatelessWidget {
  const ReelOverlay({
    required this.reel,
    required this.canReport,
    required this.onClose,
    required this.onReport,
    required this.onComments,
    super.key,
  });

  final PostDto reel;
  final bool canReport;
  final VoidCallback onClose;
  final VoidCallback onReport;
  final VoidCallback onComments;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final language = Localizations.localeOf(context).languageCode;
    final avatar = reel.author.avatarUrl;
    final caption = reel.caption ?? '';

    return SafeArea(
      child: Padding(
        padding: const EdgeInsetsDirectional.all(AppSpacing.page),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Row(
              children: [
                AppIconButton(
                  icon: Symbols.arrow_back,
                  label: MaterialLocalizations.of(context).backButtonTooltip,
                  isFilled: true,
                  onPressed: onClose,
                ),
                const Spacer(),
                if (canReport)
                  AppIconButton(
                    icon: Symbols.flag,
                    label: l10n.reelsReport,
                    isFilled: true,
                    onPressed: onReport,
                  ),
              ],
            ),
            const Spacer(),
            Container(
              padding: const EdgeInsetsDirectional.all(AppSpacing.md),
              // Keeps the text readable over any video.
              decoration: BoxDecoration(
                color: AppColors.background.withValues(alpha: 0.8),
                borderRadius: AppRadii.lg,
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                spacing: AppSpacing.sm,
                children: [
                  Row(
                    spacing: AppSpacing.md,
                    children: [
                      AppAvatar(
                        name: reel.author.displayName,
                        image: avatar == null ? null : NetworkImage(avatar),
                      ),
                      Expanded(
                        child: Text(
                          reel.author.displayName,
                          style: textTheme.titleMedium,
                        ),
                      ),
                    ],
                  ),
                  if (caption.isNotEmpty)
                    // A long caption scrolls instead of being cut off.
                    ConstrainedBox(
                      constraints: BoxConstraints(
                        maxHeight: MediaQuery.sizeOf(context).height / 5,
                      ),
                      child: SingleChildScrollView(
                        child: Text(caption, style: textTheme.bodyMedium),
                      ),
                    ),
                  Row(
                    spacing: AppSpacing.lg,
                    children: [
                      LikeButton(
                        kind: LikeKind.post,
                        id: reel.id,
                        liked: reel.likedByMe,
                        count: reel.likeCount,
                      ),
                      Semantics(
                        label: l10n.homeComments(reel.commentCount),
                        button: true,
                        onTap: onComments,
                        excludeSemantics: true,
                        child: AppButton(
                          label: NumberFormat.compact(locale: language)
                              .format(reel.commentCount),
                          icon: Symbols.chat_bubble,
                          variant: AppButtonVariant.link,
                          expand: false,
                          onPressed: onComments,
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}
